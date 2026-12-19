using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Parameterized ADO.NET repository for Module 3 Blood Group Testing (blood_group_test).
/// </summary>
public sealed class BloodGroupTestRepository
{
    private readonly DbConnectionFactory _db;

    public BloodGroupTestRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<BloodGroupTestRecord>> SearchTestsAsync(
        string? keyword = null,
        string aboFilter = "All",
        string rhFilter = "All",
        string roleFilter = "All",
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT b.Blood_Test_ID, b.Patient_ID, b.Tested_At, b.ABO_Group, b.Rh_Factor, b.Lab_Reference,
                   p.Patient_Name,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS Patient_Role
            FROM blood_group_test b
            JOIN patient p ON p.Patient_ID = b.Patient_ID
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            WHERE (@kw = '' OR p.Patient_Name LIKE @kwLike OR COALESCE(b.Lab_Reference, '') LIKE @kwLike OR CAST(b.Blood_Test_ID AS CHAR) = @kw)
              AND (@abo = 'All' OR b.ABO_Group = @abo)
              AND (@rh = 'All' OR b.Rh_Factor = @rh)
              AND (
                @role = 'All'
                OR (@role = 'Donor' AND d.Donor_ID IS NOT NULL)
                OR (@role = 'Recipient' AND r.Recipient_ID IS NOT NULL)
              )
            ORDER BY b.Tested_At DESC, b.Blood_Test_ID DESC;
            """;

        var list = new List<BloodGroupTestRecord>();
        var trimmed = (keyword ?? string.Empty).Trim();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", trimmed);
            cmd.Parameters.AddWithValue("@kwLike", $"%{trimmed}%");
            cmd.Parameters.AddWithValue("@abo", string.IsNullOrWhiteSpace(aboFilter) ? "All" : aboFilter);
            cmd.Parameters.AddWithValue("@rh", string.IsNullOrWhiteSpace(rhFilter) ? "All" : rhFilter);
            cmd.Parameters.AddWithValue("@role", string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapRow(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "searching blood group tests");
        }
    }

    public async Task<List<BloodGroupTestRecord>> GetTestsByPatientAsync(uint patientId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT b.Blood_Test_ID, b.Patient_ID, b.Tested_At, b.ABO_Group, b.Rh_Factor, b.Lab_Reference,
                   p.Patient_Name,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS Patient_Role
            FROM blood_group_test b
            JOIN patient p ON p.Patient_ID = b.Patient_ID
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            WHERE b.Patient_ID = @patientId
            ORDER BY b.Tested_At DESC, b.Blood_Test_ID DESC;
            """;

        var list = new List<BloodGroupTestRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@patientId", patientId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapRow(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading patient blood group tests");
        }
    }

    public async Task<ulong> CreateTestAsync(BloodGroupTestRecord test, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO blood_group_test (Patient_ID, Tested_At, ABO_Group, Rh_Factor, Lab_Reference)
            VALUES (@patientId, @testedAt, @abo, @rh, @labRef);
            SELECT LAST_INSERT_ID();
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            BindParameters(cmd, test);
            var id = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToUInt64(id);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "recording blood group test");
        }
    }

    public async Task UpdateTestAsync(BloodGroupTestRecord test, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE blood_group_test
            SET Patient_ID = @patientId,
                Tested_At = @testedAt,
                ABO_Group = @abo,
                Rh_Factor = @rh,
                Lab_Reference = @labRef
            WHERE Blood_Test_ID = @id;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", test.BloodTestId);
            BindParameters(cmd, test);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating blood group test");
        }
    }

    public async Task DeleteTestAsync(ulong bloodTestId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM blood_group_test WHERE Blood_Test_ID = @id;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", bloodTestId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting blood group test");
        }
    }

    private static void BindParameters(MySqlCommand cmd, BloodGroupTestRecord test)
    {
        cmd.Parameters.AddWithValue("@patientId", test.PatientId);
        cmd.Parameters.AddWithValue("@testedAt", test.TestedAt);
        cmd.Parameters.AddWithValue("@abo", test.AboGroup);
        cmd.Parameters.AddWithValue("@rh", test.RhFactor);
        cmd.Parameters.AddWithValue("@labRef", string.IsNullOrWhiteSpace(test.LabReference) ? DBNull.Value : test.LabReference.Trim());
    }

    private static BloodGroupTestRecord MapRow(MySqlDataReader reader) => new()
    {
        BloodTestId = reader.GetUInt64("Blood_Test_ID"),
        PatientId = reader.GetUInt32("Patient_ID"),
        TestedAt = reader.GetDateTime("Tested_At"),
        AboGroup = reader.GetString("ABO_Group"),
        RhFactor = reader.GetString("Rh_Factor"),
        LabReference = reader.GetNullableString("Lab_Reference"),
        PatientName = reader.GetString("Patient_Name"),
        PatientRole = reader.GetString("Patient_Role")
    };
}
