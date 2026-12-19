using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Repositories;

/// <summary>
/// Provides shared read-only lookups for hospitals, unassigned patients, and overview metrics.
/// </summary>
public sealed class HospitalLookupRepository
{
    private readonly DbConnectionFactory _db;

    public HospitalLookupRepository(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<HospitalOption>> GetHospitalsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT Hospital_ID, Hospital_Name, City, Hospital_Tier
            FROM hospital
            ORDER BY Hospital_Name ASC;
            """;

        var list = new List<HospitalOption>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new HospitalOption
                {
                    HospitalId = reader.GetUInt32("Hospital_ID"),
                    HospitalName = reader.GetString("Hospital_Name"),
                    City = reader.GetString("City"),
                    HospitalTier = reader.GetNullableString("Hospital_Tier")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading hospitals");
        }
    }

    public async Task<List<PatientOption>> GetPatientOptionsAsync(bool onlyUnassigned = false, CancellationToken ct = default)
    {
        var filter = onlyUnassigned ? "WHERE d.Donor_ID IS NULL AND r.Recipient_ID IS NULL" : string.Empty;
        var sql = $"""
            SELECT p.Patient_ID, p.Patient_Name,
                   CASE
                     WHEN d.Donor_ID IS NOT NULL THEN 'Donor'
                     WHEN r.Recipient_ID IS NOT NULL THEN 'Recipient'
                     ELSE 'Unassigned'
                   END AS RoleBadge
            FROM patient p
            LEFT JOIN donor d ON d.Patient_ID = p.Patient_ID
            LEFT JOIN recipient r ON r.Patient_ID = p.Patient_ID
            {filter}
            ORDER BY p.Patient_Name ASC;
            """;

        var list = new List<PatientOption>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new PatientOption
                {
                    PatientId = reader.GetUInt32("Patient_ID"),
                    PatientName = reader.GetString("Patient_Name"),
                    RoleBadge = reader.GetString("RoleBadge")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading patient lookup options");
        }
    }

    public async Task<Module23Metrics> GetOverviewMetricsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT
              (SELECT COUNT(*) FROM patient) AS TotalPatients,
              (SELECT COUNT(*) FROM donor) AS TotalDonors,
              (SELECT COUNT(*) FROM recipient WHERE Waiting_List_Status = 'Waiting') AS WaitingRecipients,
              (SELECT COUNT(*) FROM blood_group_test) AS BloodTestsRecorded,
              (SELECT COUNT(*) FROM hla_test WHERE Reported_At IS NULL) AS PendingHlaTests,
              (SELECT COUNT(*) FROM hla_test WHERE Reported_At IS NOT NULL) AS CompletedHlaTests;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return new Module23Metrics
                {
                    TotalPatients = reader.GetInt32("TotalPatients"),
                    TotalDonors = reader.GetInt32("TotalDonors"),
                    WaitingRecipients = reader.GetInt32("WaitingRecipients"),
                    BloodTestsRecorded = reader.GetInt32("BloodTestsRecorded"),
                    PendingHlaTests = reader.GetInt32("PendingHlaTests"),
                    CompletedHlaTests = reader.GetInt32("CompletedHlaTests")
                };
            }
            return new Module23Metrics();
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading overview metrics");
        }
    }
}
