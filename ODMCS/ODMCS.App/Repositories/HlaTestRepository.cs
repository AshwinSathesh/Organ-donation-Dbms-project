using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Parameterized ADO.NET repository for Module 3 HLA Testing (hla_test, hla_typing_result, hla_antibody_result).
/// </summary>
public sealed class HlaTestRepository
{
    private readonly DbConnectionFactory _db;

    public HlaTestRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<HlaTestRecord>> SearchHlaTestsAsync(
        string? keyword = null,
        string statusFilter = "All",
        string roleFilter = "All",
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT ht.HLA_Test_ID, ht.Patient_ID, ht.Sample_Collected_At, ht.Reported_At,
                   ht.Lab_Reference, ht.Test_Method,
                   p.Patient_Name,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS Patient_Role,
                   (SELECT COUNT(*) FROM hla_typing_result tr WHERE tr.HLA_Test_ID = ht.HLA_Test_ID) AS Typing_Count,
                   (SELECT COUNT(*) FROM hla_antibody_result ar WHERE ar.HLA_Test_ID = ht.HLA_Test_ID) AS Antibody_Count
            FROM hla_test ht
            JOIN patient p ON p.Patient_ID = ht.Patient_ID
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            WHERE (@kw = '' OR p.Patient_Name LIKE @kwLike OR COALESCE(ht.Lab_Reference, '') LIKE @kwLike OR COALESCE(ht.Test_Method, '') LIKE @kwLike OR CAST(ht.HLA_Test_ID AS CHAR) = @kw)
              AND (
                @status = 'All'
                OR (@status = 'Pending' AND ht.Reported_At IS NULL)
                OR (@status = 'Reported' AND ht.Reported_At IS NOT NULL)
              )
              AND (
                @role = 'All'
                OR (@role = 'Donor' AND d.Donor_ID IS NOT NULL)
                OR (@role = 'Recipient' AND r.Recipient_ID IS NOT NULL)
              )
            ORDER BY ht.Sample_Collected_At DESC, ht.HLA_Test_ID DESC;
            """;

        var list = new List<HlaTestRecord>();
        var trimmed = (keyword ?? string.Empty).Trim();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", trimmed);
            cmd.Parameters.AddWithValue("@kwLike", $"%{trimmed}%");
            cmd.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter);
            cmd.Parameters.AddWithValue("@role", string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapHlaTest(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "searching HLA tests");
        }
    }

    public async Task<List<HlaTestRecord>> GetHlaTestsByPatientAsync(uint patientId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT ht.HLA_Test_ID, ht.Patient_ID, ht.Sample_Collected_At, ht.Reported_At,
                   ht.Lab_Reference, ht.Test_Method,
                   p.Patient_Name,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS Patient_Role,
                   (SELECT COUNT(*) FROM hla_typing_result tr WHERE tr.HLA_Test_ID = ht.HLA_Test_ID) AS Typing_Count,
                   (SELECT COUNT(*) FROM hla_antibody_result ar WHERE ar.HLA_Test_ID = ht.HLA_Test_ID) AS Antibody_Count
            FROM hla_test ht
            JOIN patient p ON p.Patient_ID = ht.Patient_ID
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            WHERE ht.Patient_ID = @patientId
            ORDER BY ht.Sample_Collected_At DESC, ht.HLA_Test_ID DESC;
            """;

        var list = new List<HlaTestRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@patientId", patientId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(MapHlaTest(reader));
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading patient HLA tests");
        }
    }

    public async Task<ulong> CreateHlaTestAsync(HlaTestRecord test, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO hla_test (Patient_ID, Sample_Collected_At, Reported_At, Lab_Reference, Test_Method)
            VALUES (@patientId, @collectedAt, @reportedAt, @labRef, @method);
            SELECT LAST_INSERT_ID();
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            BindHlaTestParameters(cmd, test);
            return Convert.ToUInt64(await cmd.ExecuteScalarAsync(ct));
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "creating HLA test");
        }
    }

    public async Task UpdateHlaTestAsync(HlaTestRecord test, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE hla_test
            SET Patient_ID = @patientId,
                Sample_Collected_At = @collectedAt,
                Reported_At = @reportedAt,
                Lab_Reference = @labRef,
                Test_Method = @method
            WHERE HLA_Test_ID = @id;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", test.HlaTestId);
            BindHlaTestParameters(cmd, test);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating HLA test");
        }
    }

    public async Task DeleteHlaTestWithChildrenAsync(ulong hlaTestId, CancellationToken ct = default)
    {
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            const string delTyping = "DELETE FROM hla_typing_result WHERE HLA_Test_ID = @id;";
            await using (var cmd1 = new MySqlCommand(delTyping, conn, tx))
            {
                cmd1.Parameters.AddWithValue("@id", hlaTestId);
                await cmd1.ExecuteNonQueryAsync(ct);
            }

            const string delAntibody = "DELETE FROM hla_antibody_result WHERE HLA_Test_ID = @id;";
            await using (var cmd2 = new MySqlCommand(delAntibody, conn, tx))
            {
                cmd2.Parameters.AddWithValue("@id", hlaTestId);
                await cmd2.ExecuteNonQueryAsync(ct);
            }

            const string delTest = "DELETE FROM hla_test WHERE HLA_Test_ID = @id;";
            await using (var cmd3 = new MySqlCommand(delTest, conn, tx))
            {
                cmd3.Parameters.AddWithValue("@id", hlaTestId);
                await cmd3.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting HLA test");
        }
    }

    public async Task<List<HlaTypingResultRecord>> GetTypingResultsAsync(ulong hlaTestId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Typing_Result_ID, HLA_Test_ID, HLA_Locus, Allele_Position, Reported_Allele
            FROM hla_typing_result
            WHERE HLA_Test_ID = @testId
            ORDER BY HLA_Locus ASC, Allele_Position ASC;
            """;

        var list = new List<HlaTypingResultRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@testId", hlaTestId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new HlaTypingResultRecord
                {
                    TypingResultId = reader.GetUInt64("Typing_Result_ID"),
                    HlaTestId = reader.GetUInt64("HLA_Test_ID"),
                    HlaLocus = reader.GetString("HLA_Locus"),
                    AllelePosition = reader.GetByte("Allele_Position"),
                    ReportedAllele = reader.GetString("Reported_Allele")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading HLA typing results");
        }
    }

    public async Task<ulong> AddTypingResultAsync(HlaTypingResultRecord row, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO hla_typing_result (HLA_Test_ID, HLA_Locus, Allele_Position, Reported_Allele)
            VALUES (@testId, @locus, @pos, @allele);
            SELECT LAST_INSERT_ID();
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@testId", row.HlaTestId);
            cmd.Parameters.AddWithValue("@locus", row.HlaLocus.Trim());
            cmd.Parameters.AddWithValue("@pos", row.AllelePosition);
            cmd.Parameters.AddWithValue("@allele", row.ReportedAllele.Trim());
            return Convert.ToUInt64(await cmd.ExecuteScalarAsync(ct));
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "adding HLA typing result");
        }
    }

    public async Task UpdateTypingResultAsync(HlaTypingResultRecord row, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE hla_typing_result
            SET HLA_Locus = @locus,
                Allele_Position = @pos,
                Reported_Allele = @allele
            WHERE Typing_Result_ID = @id;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", row.TypingResultId);
            cmd.Parameters.AddWithValue("@locus", row.HlaLocus.Trim());
            cmd.Parameters.AddWithValue("@pos", row.AllelePosition);
            cmd.Parameters.AddWithValue("@allele", row.ReportedAllele.Trim());
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating HLA typing result");
        }
    }

    public async Task DeleteTypingResultAsync(ulong typingResultId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM hla_typing_result WHERE Typing_Result_ID = @id;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", typingResultId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting HLA typing result");
        }
    }

    public async Task<List<HlaAntibodyResultRecord>> GetAntibodyResultsAsync(ulong hlaTestId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Antibody_Result_ID, HLA_Test_ID, Target_Antigen, Measurement_Name, Measured_Value
            FROM hla_antibody_result
            WHERE HLA_Test_ID = @testId
            ORDER BY Measured_Value DESC, Target_Antigen ASC;
            """;

        var list = new List<HlaAntibodyResultRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@testId", hlaTestId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new HlaAntibodyResultRecord
                {
                    AntibodyResultId = reader.GetUInt64("Antibody_Result_ID"),
                    HlaTestId = reader.GetUInt64("HLA_Test_ID"),
                    TargetAntigen = reader.GetString("Target_Antigen"),
                    MeasurementName = reader.GetString("Measurement_Name"),
                    MeasuredValue = reader.GetDecimal("Measured_Value")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading HLA antibody results");
        }
    }

    public async Task<ulong> AddAntibodyResultAsync(HlaAntibodyResultRecord row, CancellationToken ct = default)
    {
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);

            const string dupSql = """
                SELECT COUNT(*) FROM hla_antibody_result
                WHERE HLA_Test_ID = @testId AND Target_Antigen = @antigen AND Measurement_Name = @mName;
                """;
            await using (var dupCmd = new MySqlCommand(dupSql, conn))
            {
                dupCmd.Parameters.AddWithValue("@testId", row.HlaTestId);
                dupCmd.Parameters.AddWithValue("@antigen", row.TargetAntigen.Trim());
                dupCmd.Parameters.AddWithValue("@mName", row.MeasurementName.Trim());
                if (Convert.ToInt32(await dupCmd.ExecuteScalarAsync(ct)) > 0)
                {
                    throw new DatabaseOperationException($"An antibody measurement for '{row.TargetAntigen}' ({row.MeasurementName}) already exists on this HLA test.");
                }
            }

            const string sql = """
                INSERT INTO hla_antibody_result (HLA_Test_ID, Target_Antigen, Measurement_Name, Measured_Value)
                VALUES (@testId, @antigen, @mName, @val);
                SELECT LAST_INSERT_ID();
                """;
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@testId", row.HlaTestId);
            cmd.Parameters.AddWithValue("@antigen", row.TargetAntigen.Trim());
            cmd.Parameters.AddWithValue("@mName", row.MeasurementName.Trim());
            cmd.Parameters.AddWithValue("@val", row.MeasuredValue);
            return Convert.ToUInt64(await cmd.ExecuteScalarAsync(ct));
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "adding HLA antibody result");
        }
    }

    public async Task UpdateAntibodyResultAsync(HlaAntibodyResultRecord row, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE hla_antibody_result
            SET Target_Antigen = @antigen,
                Measurement_Name = @mName,
                Measured_Value = @val
            WHERE Antibody_Result_ID = @id;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", row.AntibodyResultId);
            cmd.Parameters.AddWithValue("@antigen", row.TargetAntigen.Trim());
            cmd.Parameters.AddWithValue("@mName", row.MeasurementName.Trim());
            cmd.Parameters.AddWithValue("@val", row.MeasuredValue);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "updating HLA antibody result");
        }
    }

    public async Task DeleteAntibodyResultAsync(ulong antibodyResultId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM hla_antibody_result WHERE Antibody_Result_ID = @id;";
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", antibodyResultId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "deleting HLA antibody result");
        }
    }

    private static void BindHlaTestParameters(MySqlCommand cmd, HlaTestRecord test)
    {
        cmd.Parameters.AddWithValue("@patientId", test.PatientId);
        cmd.Parameters.AddWithValue("@collectedAt", test.SampleCollectedAt);
        cmd.Parameters.AddWithValue("@reportedAt", test.ReportedAt.HasValue ? test.ReportedAt.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@labRef", string.IsNullOrWhiteSpace(test.LabReference) ? DBNull.Value : test.LabReference.Trim());
        cmd.Parameters.AddWithValue("@method", string.IsNullOrWhiteSpace(test.TestMethod) ? DBNull.Value : test.TestMethod.Trim());
    }

    private static HlaTestRecord MapHlaTest(MySqlDataReader reader) => new()
    {
        HlaTestId = reader.GetUInt64("HLA_Test_ID"),
        PatientId = reader.GetUInt32("Patient_ID"),
        SampleCollectedAt = reader.GetDateTime("Sample_Collected_At"),
        ReportedAt = reader.GetNullableDateTime("Reported_At"),
        LabReference = reader.GetNullableString("Lab_Reference"),
        TestMethod = reader.GetNullableString("Test_Method"),
        PatientName = reader.GetString("Patient_Name"),
        PatientRole = reader.GetString("Patient_Role"),
        TypingAlleleCount = reader.GetInt32("Typing_Count"),
        AntibodyCount = reader.GetInt32("Antibody_Count")
    };
}
