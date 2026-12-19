using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Parameterized ADO.NET repository for Module 2 Donor Registration & Management.
/// Enforces mutual exclusion so a recipient cannot be registered as a donor.
/// </summary>
public sealed class DonorRepository
{
    private readonly DbConnectionFactory _db;

    public DonorRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<DonorRecord>> SearchDonorsAsync(
        string? keyword = null,
        string statusFilter = "All",
        uint? hospitalId = null,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT d.Donor_ID, d.Patient_ID, d.Hospital_ID, d.Donor_Status,
                   d.Brain_Stem_Death_Cert_Ref, d.Brain_Stem_Death_Certified_At,
                   p.Patient_Name, p.Date_of_Birth, p.Gender, p.Contact,
                   h.Hospital_Name, h.City AS Hospital_City,
                   COALESCE((
                     SELECT CONCAT(b.ABO_Group, b.Rh_Factor)
                     FROM blood_group_test b
                     WHERE b.Patient_ID = p.Patient_ID
                     ORDER BY b.Tested_At DESC, b.Blood_Test_ID DESC
                     LIMIT 1
                   ), 'Not Tested') AS Latest_Blood_Group,
                   (SELECT COUNT(*) FROM organ_inventory oi WHERE oi.Donor_ID = d.Donor_ID) AS Organ_Count
            FROM donor d
            JOIN patient p ON p.Patient_ID = d.Patient_ID
            JOIN hospital h ON h.Hospital_ID = d.Hospital_ID
            WHERE (@kw = '' OR p.Patient_Name LIKE @kwLike OR COALESCE(d.Brain_Stem_Death_Cert_Ref, '') LIKE @kwLike OR CAST(d.Donor_ID AS CHAR) = @kw)
              AND (@status = 'All' OR d.Donor_Status = @status)
              AND (@hospId = 0 OR d.Hospital_ID = @hospId)
            ORDER BY d.Donor_ID DESC;
            """;

        var list = new List<DonorRecord>();
        var trimmed = (keyword ?? string.Empty).Trim();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", trimmed);
            cmd.Parameters.AddWithValue("@kwLike", $"%{trimmed}%");
            cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter);
            cmd.Parameters.AddWithValue("@hospId", hospitalId ?? 0);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapDonor(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "searching donors");
        }
    }

    public async Task<uint> RegisterExistingPatientAsDonorAsync(DonorRecord donor, CancellationToken ct = default)
    {
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await EnsureNotRecipientAsync(conn, donor.PatientId, ct);

            const string sql = """
                INSERT INTO donor (Patient_ID, Hospital_ID, Donor_Status, Brain_Stem_Death_Cert_Ref, Brain_Stem_Death_Certified_At)
                VALUES (@patientId, @hospitalId, @status, @certRef, @certAt);
                SELECT LAST_INSERT_ID();
                """;
            await using var cmd = new MySqlCommand(sql, conn);
            BindDonorParameters(cmd, donor);
            var id = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToUInt32(id);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "registering donor");
        }
    }

    public async Task<uint> RegisterNewPatientAndDonorAsync(PatientRecord patient, DonorRecord donor, CancellationToken ct = default)
    {
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            const string insertPatientSql = """
                INSERT INTO patient (Patient_Name, Date_of_Birth, Gender, Contact)
                VALUES (@name, @dob, @gender, @contact);
                SELECT LAST_INSERT_ID();
                """;
            uint patientId;
            await using (var pCmd = new MySqlCommand(insertPatientSql, conn, tx))
            {
                PatientRepository.BindPatientParameters(pCmd, patient);
                patientId = Convert.ToUInt32(await pCmd.ExecuteScalarAsync(ct));
            }

            donor.PatientId = patientId;
            const string insertDonorSql = """
                INSERT INTO donor (Patient_ID, Hospital_ID, Donor_Status, Brain_Stem_Death_Cert_Ref, Brain_Stem_Death_Certified_At)
                VALUES (@patientId, @hospitalId, @status, @certRef, @certAt);
                SELECT LAST_INSERT_ID();
                """;
            uint donorId;
            await using (var dCmd = new MySqlCommand(insertDonorSql, conn, tx))
            {
                BindDonorParameters(dCmd, donor);
                donorId = Convert.ToUInt32(await dCmd.ExecuteScalarAsync(ct));
            }

            await tx.CommitAsync(ct);
            return donorId;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "registering new patient and donor");
        }
    }

    public async Task UpdateDonorAsync(DonorRecord donor, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE donor
            SET Hospital_ID = @hospitalId,
                Donor_Status = @status,
                Brain_Stem_Death_Cert_Ref = @certRef,
                Brain_Stem_Death_Certified_At = @certAt
            WHERE Donor_ID = @donorId;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@donorId", donor.DonorId);
            BindDonorParameters(cmd, donor);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating donor");
        }
    }

    public async Task DeleteDonorAsync(uint donorId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM donor WHERE Donor_ID = @donorId;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@donorId", donorId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting donor");
        }
    }

    private static async Task EnsureNotRecipientAsync(MySqlConnection conn, uint patientId, CancellationToken ct)
    {
        const string checkSql = "SELECT COUNT(*) FROM recipient WHERE Patient_ID = @patientId;";
        await using var cmd = new MySqlCommand(checkSql, conn);
        cmd.Parameters.AddWithValue("@patientId", patientId);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        if (count > 0)
        {
            throw new DatabaseOperationException("This patient is already registered as a Recipient and cannot also be registered as a Donor.");
        }
    }

    private static void BindDonorParameters(MySqlCommand cmd, DonorRecord donor)
    {
        cmd.Parameters.AddWithValue("@patientId", donor.PatientId);
        cmd.Parameters.AddWithValue("@hospitalId", donor.HospitalId);
        cmd.Parameters.AddWithValue("@status", donor.DonorStatus.Trim());
        cmd.Parameters.AddWithValue("@certRef", string.IsNullOrWhiteSpace(donor.BrainStemDeathCertRef) ? DBNull.Value : donor.BrainStemDeathCertRef.Trim());
        cmd.Parameters.AddWithValue("@certAt", donor.BrainStemDeathCertifiedAt.HasValue ? donor.BrainStemDeathCertifiedAt.Value : DBNull.Value);
    }

    private static DonorRecord MapDonor(MySqlDataReader reader) => new()
    {
        DonorId = reader.GetUInt32("Donor_ID"),
        PatientId = reader.GetUInt32("Patient_ID"),
        HospitalId = reader.GetUInt32("Hospital_ID"),
        DonorStatus = reader.GetString("Donor_Status"),
        BrainStemDeathCertRef = reader.GetNullableString("Brain_Stem_Death_Cert_Ref"),
        BrainStemDeathCertifiedAt = reader.GetNullableDateTime("Brain_Stem_Death_Certified_At"),
        PatientName = reader.GetString("Patient_Name"),
        DateOfBirth = reader.GetNullableDateTime("Date_of_Birth"),
        Gender = reader.GetNullableString("Gender"),
        Contact = reader.GetNullableString("Contact"),
        HospitalName = reader.GetString("Hospital_Name"),
        HospitalCity = reader.GetString("Hospital_City"),
        LatestBloodGroup = reader.GetString("Latest_Blood_Group"),
        OrganCount = reader.GetInt32("Organ_Count")
    };
}
