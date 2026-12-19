using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Parameterized ADO.NET repository for Module 2 Recipient Registration & Waiting List Management.
/// Enforces mutual exclusion so a donor cannot be registered as a recipient.
/// </summary>
public sealed class RecipientRepository
{
    private readonly DbConnectionFactory _db;

    public RecipientRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<RecipientRecord>> SearchRecipientsAsync(
        string? keyword = null,
        string statusFilter = "All",
        string organFilter = "All",
        uint? hospitalId = null,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT r.Recipient_ID, r.Patient_ID, r.Hospital_ID, r.Required_Organ,
                   r.Waiting_List_Status, r.Registration_Date,
                   p.Patient_Name, p.Date_of_Birth, p.Gender, p.Contact,
                   h.Hospital_Name, h.City AS Hospital_City,
                   COALESCE((
                     SELECT CONCAT(b.ABO_Group, b.Rh_Factor)
                     FROM blood_group_test b
                     WHERE b.Patient_ID = p.Patient_ID
                     ORDER BY b.Tested_At DESC, b.Blood_Test_ID DESC
                     LIMIT 1
                   ), 'Not Tested') AS Latest_Blood_Group,
                   (SELECT COUNT(*) FROM hla_test ht WHERE ht.Patient_ID = p.Patient_ID AND ht.Reported_At IS NULL) AS Pending_HLA_Count
            FROM recipient r
            JOIN patient p ON p.Patient_ID = r.Patient_ID
            JOIN hospital h ON h.Hospital_ID = r.Hospital_ID
            WHERE (@kw = '' OR p.Patient_Name LIKE @kwLike OR COALESCE(p.Contact, '') LIKE @kwLike OR CAST(r.Recipient_ID AS CHAR) = @kw)
              AND (@status = 'All' OR r.Waiting_List_Status = @status)
              AND (@organ = 'All' OR r.Required_Organ = @organ)
              AND (@hospId = 0 OR r.Hospital_ID = @hospId)
            ORDER BY r.Recipient_ID DESC;
            """;

        var list = new List<RecipientRecord>();
        var trimmed = (keyword ?? string.Empty).Trim();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", trimmed);
            cmd.Parameters.AddWithValue("@kwLike", $"%{trimmed}%");
            cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter);
            cmd.Parameters.AddWithValue("@organ", string.IsNullOrWhiteSpace(organFilter) ? "All" : organFilter);
            cmd.Parameters.AddWithValue("@hospId", hospitalId ?? 0);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapRecipient(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "searching recipients");
        }
    }

    public async Task<uint> RegisterExistingPatientAsRecipientAsync(RecipientRecord recipient, CancellationToken ct = default)
    {
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await EnsureNotDonorAsync(conn, recipient.PatientId, ct);

            const string sql = """
                INSERT INTO recipient (Patient_ID, Hospital_ID, Required_Organ, Waiting_List_Status, Registration_Date)
                VALUES (@patientId, @hospitalId, @organ, @status, @regDate);
                SELECT LAST_INSERT_ID();
                """;
            await using var cmd = new MySqlCommand(sql, conn);
            BindRecipientParameters(cmd, recipient);
            var id = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToUInt32(id);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "registering recipient");
        }
    }

    public async Task<uint> RegisterNewPatientAndRecipientAsync(PatientRecord patient, RecipientRecord recipient, CancellationToken ct = default)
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

            recipient.PatientId = patientId;
            const string insertRecipientSql = """
                INSERT INTO recipient (Patient_ID, Hospital_ID, Required_Organ, Waiting_List_Status, Registration_Date)
                VALUES (@patientId, @hospitalId, @organ, @status, @regDate);
                SELECT LAST_INSERT_ID();
                """;
            uint recipientId;
            await using (var rCmd = new MySqlCommand(insertRecipientSql, conn, tx))
            {
                BindRecipientParameters(rCmd, recipient);
                recipientId = Convert.ToUInt32(await rCmd.ExecuteScalarAsync(ct));
            }

            await tx.CommitAsync(ct);
            return recipientId;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "registering new patient and recipient");
        }
    }

    public async Task UpdateRecipientAsync(RecipientRecord recipient, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE recipient
            SET Hospital_ID = @hospitalId,
                Required_Organ = @organ,
                Waiting_List_Status = @status,
                Registration_Date = @regDate
            WHERE Recipient_ID = @recipientId;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@recipientId", recipient.RecipientId);
            BindRecipientParameters(cmd, recipient);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating recipient");
        }
    }

    public async Task DeleteRecipientAsync(uint recipientId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM recipient WHERE Recipient_ID = @recipientId;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@recipientId", recipientId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting recipient");
        }
    }

    private static async Task EnsureNotDonorAsync(MySqlConnection conn, uint patientId, CancellationToken ct)
    {
        const string checkSql = "SELECT COUNT(*) FROM donor WHERE Patient_ID = @patientId;";
        await using var cmd = new MySqlCommand(checkSql, conn);
        cmd.Parameters.AddWithValue("@patientId", patientId);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        if (count > 0)
        {
            throw new DatabaseOperationException("This patient is already registered as a Donor and cannot also be registered as a Recipient.");
        }
    }

    private static void BindRecipientParameters(MySqlCommand cmd, RecipientRecord recipient)
    {
        cmd.Parameters.AddWithValue("@patientId", recipient.PatientId);
        cmd.Parameters.AddWithValue("@hospitalId", recipient.HospitalId);
        cmd.Parameters.AddWithValue("@organ", recipient.RequiredOrgan.Trim());
        cmd.Parameters.AddWithValue("@status", recipient.WaitingListStatus.Trim());
        cmd.Parameters.AddWithValue("@regDate", recipient.RegistrationDate.Date);
    }

    private static RecipientRecord MapRecipient(MySqlDataReader reader) => new()
    {
        RecipientId = reader.GetUInt32("Recipient_ID"),
        PatientId = reader.GetUInt32("Patient_ID"),
        HospitalId = reader.GetUInt32("Hospital_ID"),
        RequiredOrgan = reader.GetString("Required_Organ"),
        WaitingListStatus = reader.GetString("Waiting_List_Status"),
        RegistrationDate = reader.GetDateTime("Registration_Date"),
        PatientName = reader.GetString("Patient_Name"),
        DateOfBirth = reader.GetNullableDateTime("Date_of_Birth"),
        Gender = reader.GetNullableString("Gender"),
        Contact = reader.GetNullableString("Contact"),
        HospitalName = reader.GetString("Hospital_Name"),
        HospitalCity = reader.GetString("Hospital_City"),
        LatestBloodGroup = reader.GetString("Latest_Blood_Group"),
        PendingHlaCount = reader.GetInt32("Pending_HLA_Count")
    };
}
