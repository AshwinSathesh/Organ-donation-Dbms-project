using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Parameterized ADO.NET repository for Module 2 Patient Registry & Medical Records search.
/// </summary>
public sealed class PatientRepository
{
    private readonly DbConnectionFactory _db;

    public PatientRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<PatientRecord>> SearchPatientsAsync(
        string? keyword = null,
        string classificationFilter = "All",
        string genderFilter = "All",
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT p.Patient_ID, p.Patient_Name, p.Date_of_Birth, p.Gender, p.Contact,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS Classification,
                   COALESCE(dh.Hospital_Name, rh.Hospital_Name, '—') AS Hospital_Name,
                   COALESCE((
                     SELECT CONCAT(b.ABO_Group, b.Rh_Factor)
                     FROM blood_group_test b
                     WHERE b.Patient_ID = p.Patient_ID
                     ORDER BY b.Tested_At DESC, b.Blood_Test_ID DESC
                     LIMIT 1
                   ), 'Not Tested') AS Latest_Blood_Group,
                   (SELECT COUNT(*) FROM hla_test ht WHERE ht.Patient_ID = p.Patient_ID) AS Hla_Test_Count,
                   (SELECT COUNT(*) FROM hla_test ht WHERE ht.Patient_ID = p.Patient_ID AND ht.Reported_At IS NULL) AS Pending_Hla_Count,
                   (SELECT COUNT(*) FROM donor_vital_log vl WHERE vl.Patient_ID = p.Patient_ID) AS Vital_Log_Count
            FROM patient p
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN hospital dh ON dh.Hospital_ID = d.Hospital_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            LEFT JOIN hospital rh ON rh.Hospital_ID = r.Hospital_ID
            WHERE (@kw = '' OR p.Patient_Name LIKE @kwLike OR COALESCE(p.Contact, '') LIKE @kwLike OR CAST(p.Patient_ID AS CHAR) = @kw)
              AND (@gender = 'All' OR COALESCE(p.Gender, '') = @gender)
              AND (
                @cls = 'All'
                OR (@cls = 'Donor' AND d.Donor_ID IS NOT NULL)
                OR (@cls = 'Recipient' AND r.Recipient_ID IS NOT NULL)
                OR (@cls = 'Unassigned' AND d.Donor_ID IS NULL AND r.Recipient_ID IS NULL)
              )
            ORDER BY p.Patient_ID DESC;
            """;

        var list = new List<PatientRecord>();
        var trimmed = (keyword ?? string.Empty).Trim();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", trimmed);
            cmd.Parameters.AddWithValue("@kwLike", $"%{trimmed}%");
            cmd.Parameters.AddWithValue("@gender", string.IsNullOrWhiteSpace(genderFilter) ? "All" : genderFilter);
            cmd.Parameters.AddWithValue("@cls", string.IsNullOrWhiteSpace(classificationFilter) ? "All" : classificationFilter);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new PatientRecord
                {
                    PatientId = reader.GetUInt32("Patient_ID"),
                    PatientName = reader.GetString("Patient_Name"),
                    DateOfBirth = reader.GetNullableDateTime("Date_of_Birth"),
                    Gender = reader.GetNullableString("Gender"),
                    Contact = reader.GetNullableString("Contact"),
                    Classification = reader.GetString("Classification"),
                    HospitalName = reader.GetString("Hospital_Name"),
                    LatestBloodGroup = reader.GetString("Latest_Blood_Group"),
                    HlaTestCount = reader.GetInt32("Hla_Test_Count"),
                    PendingHlaCount = reader.GetInt32("Pending_Hla_Count"),
                    VitalLogCount = reader.GetInt32("Vital_Log_Count")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "searching patients");
        }
    }

    public async Task<uint> CreatePatientAsync(PatientRecord patient, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO patient (Patient_Name, Date_of_Birth, Gender, Contact)
            VALUES (@name, @dob, @gender, @contact);
            SELECT LAST_INSERT_ID();
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            BindPatientParameters(cmd, patient);
            var id = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToUInt32(id);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "creating patient");
        }
    }

    public async Task UpdatePatientAsync(PatientRecord patient, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE patient
            SET Patient_Name = @name,
                Date_of_Birth = @dob,
                Gender = @gender,
                Contact = @contact
            WHERE Patient_ID = @id;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", patient.PatientId);
            BindPatientParameters(cmd, patient);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating patient");
        }
    }

    public async Task DeletePatientAsync(uint patientId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM patient WHERE Patient_ID = @id;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", patientId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting patient");
        }
    }

    internal static void BindPatientParameters(MySqlCommand cmd, PatientRecord patient)
    {
        cmd.Parameters.AddWithValue("@name", patient.PatientName.Trim());
        cmd.Parameters.AddWithValue("@dob", patient.DateOfBirth.HasValue ? patient.DateOfBirth.Value.Date : DBNull.Value);
        cmd.Parameters.AddWithValue("@gender", string.IsNullOrWhiteSpace(patient.Gender) ? DBNull.Value : patient.Gender.Trim());
        cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(patient.Contact) ? DBNull.Value : patient.Contact.Trim());
    }
}
