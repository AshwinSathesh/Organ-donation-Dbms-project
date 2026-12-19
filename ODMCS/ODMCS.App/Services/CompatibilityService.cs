using System.Text.RegularExpressions;
using MySqlConnector;
using ODMCS.App.Data;
using ODMCS.App.Models;

namespace ODMCS.App.Services;

/// <summary>
/// Evaluates donor-recipient medical compatibility using ABO/Rh blood group rules,
/// HLA allele matching, and Donor-Specific Antibody (DSA) MFI screening.
/// </summary>
public sealed class CompatibilityService
{
    private readonly DbConnectionFactory _db;

    public CompatibilityService(DbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<List<OrganSummary>> GetDonorOrgansAsync(uint donorId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Organ_ID, Donor_ID, Organ_Type, Organ_Status, Collection_Date, Expiry_Date
            FROM organ_inventory
            WHERE Donor_ID = @donorId
            ORDER BY Organ_ID DESC;
            """;

        var list = new List<OrganSummary>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@donorId", donorId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new OrganSummary
                {
                    OrganId = reader.GetUInt32("Organ_ID"),
                    DonorId = reader.GetUInt32("Donor_ID"),
                    OrganType = reader.GetString("Organ_Type"),
                    OrganStatus = reader.GetString("Organ_Status"),
                    CollectionDate = reader.GetNullableDateTime("Collection_Date"),
                    ExpiryDate = reader.GetNullableDateTime("Expiry_Date")
                });
            }
            return list;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "loading donor organs");
        }
    }

    public async Task<CompatibilityReport> EvaluateCompatibilityAsync(
        DonorRecord donor,
        RecipientRecord recipient,
        CancellationToken ct = default)
    {
        var donorBg = await GetLatestBloodGroupAsync(donor.PatientId, ct);
        var recipBg = await GetLatestBloodGroupAsync(recipient.PatientId, ct);
        var donorAlleles = await GetLatestTypingAllelesAsync(donor.PatientId, ct);
        var recipAlleles = await GetLatestTypingAllelesAsync(recipient.PatientId, ct);
        var recipAntibodies = await GetLatestAntibodiesAsync(recipient.PatientId, ct);

        return BuildReport(donor, recipient, donorBg, recipBg, donorAlleles, recipAlleles, recipAntibodies);
    }

    public async Task<List<RecipientScreeningRow>> ScreenAllRecipientsForDonorAsync(
        DonorRecord donor,
        IEnumerable<RecipientRecord> recipients,
        string? organFilter = null,
        CancellationToken ct = default)
    {
        var donorBg = await GetLatestBloodGroupAsync(donor.PatientId, ct);
        var donorAlleles = await GetLatestTypingAllelesAsync(donor.PatientId, ct);

        var rows = new List<RecipientScreeningRow>();
        foreach (var recipient in recipients)
        {
            if (!string.IsNullOrWhiteSpace(organFilter) &&
                !string.Equals(organFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(recipient.RequiredOrgan, organFilter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var recipBg = await GetLatestBloodGroupAsync(recipient.PatientId, ct);
            var recipAlleles = await GetLatestTypingAllelesAsync(recipient.PatientId, ct);
            var recipAntibodies = await GetLatestAntibodiesAsync(recipient.PatientId, ct);

            var report = BuildReport(donor, recipient, donorBg, recipBg, donorAlleles, recipAlleles, recipAntibodies);

            rows.Add(new RecipientScreeningRow
            {
                RecipientId = recipient.RecipientId,
                PatientId = recipient.PatientId,
                RecipientName = recipient.PatientName,
                HospitalName = recipient.HospitalName,
                RequiredOrgan = recipient.RequiredOrgan,
                WaitingListStatus = recipient.WaitingListStatus,
                BloodType = report.RecipientBloodType,
                AboCompatible = report.IsAboCompatible,
                HlaMatchSummary = report.SharedTypedPositions > 0
                    ? $"{report.MatchedAlleleCount}/{report.SharedTypedPositions} alleles"
                    : "Untyped",
                DsaRisk = report.DsaWarnings.Count > 0 ? $"{report.DsaWarnings.Count} DSA flag(s)" : "Clear",
                MatchScore = report.MatchScore,
                OverallVerdict = report.OverallVerdict
            });
        }

        return rows
            .OrderByDescending(r => r.AboCompatible)
            .ThenByDescending(r => r.MatchScore)
            .ThenBy(r => r.RecipientName)
            .ToList();
    }

    private async Task<(string Abo, string Rh)?> GetLatestBloodGroupAsync(uint patientId, CancellationToken ct)
    {
        const string sql = """
            SELECT ABO_Group, Rh_Factor
            FROM blood_group_test
            WHERE Patient_ID = @patientId
            ORDER BY Tested_At DESC, Blood_Test_ID DESC
            LIMIT 1;
            """;

        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@patientId", patientId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return (reader.GetString("ABO_Group"), reader.GetString("Rh_Factor"));
            }
            return null;
        }
        catch (MySqlException ex)
        {
            throw DbConnectionFactory.TranslateException(ex, "reading latest blood group");
        }
    }

    private async Task<List<HlaTypingResultRecord>> GetLatestTypingAllelesAsync(uint patientId, CancellationToken ct)
    {
        const string sql = """
            SELECT tr.Typing_Result_ID, tr.HLA_Test_ID, tr.HLA_Locus, tr.Allele_Position, tr.Reported_Allele
            FROM hla_typing_result tr
            WHERE tr.HLA_Test_ID = (
                SELECT ht.HLA_Test_ID
                FROM hla_test ht
                JOIN hla_typing_result tr2 ON tr2.HLA_Test_ID = ht.HLA_Test_ID
                WHERE ht.Patient_ID = @patientId
                ORDER BY COALESCE(ht.Reported_At, ht.Sample_Collected_At) DESC, ht.HLA_Test_ID DESC
                LIMIT 1
            )
            ORDER BY tr.HLA_Locus ASC, tr.Allele_Position ASC;
            """;

        var list = new List<HlaTypingResultRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@patientId", patientId);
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
            throw DbConnectionFactory.TranslateException(ex, "reading patient HLA typing alleles");
        }
    }

    private async Task<List<HlaAntibodyResultRecord>> GetLatestAntibodiesAsync(uint patientId, CancellationToken ct)
    {
        const string sql = """
            SELECT ar.Antibody_Result_ID, ar.HLA_Test_ID, ar.Target_Antigen, ar.Measurement_Name, ar.Measured_Value
            FROM hla_antibody_result ar
            WHERE ar.HLA_Test_ID = (
                SELECT ht.HLA_Test_ID
                FROM hla_test ht
                JOIN hla_antibody_result ar2 ON ar2.HLA_Test_ID = ht.HLA_Test_ID
                WHERE ht.Patient_ID = @patientId
                ORDER BY COALESCE(ht.Reported_At, ht.Sample_Collected_At) DESC, ht.HLA_Test_ID DESC
                LIMIT 1
            )
            ORDER BY ar.Measured_Value DESC;
            """;

        var list = new List<HlaAntibodyResultRecord>();
        try
        {
            await using var conn = await _db.OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@patientId", patientId);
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
            throw DbConnectionFactory.TranslateException(ex, "reading recipient HLA antibody results");
        }
    }

    private static CompatibilityReport BuildReport(
        DonorRecord donor,
        RecipientRecord recipient,
        (string Abo, string Rh)? donorBg,
        (string Abo, string Rh)? recipBg,
        List<HlaTypingResultRecord> donorAlleles,
        List<HlaTypingResultRecord> recipAlleles,
        List<HlaAntibodyResultRecord> recipAntibodies)
    {
        var donorBloodType = donorBg.HasValue ? $"{donorBg.Value.Abo}{donorBg.Value.Rh}" : "Not Tested";
        var recipBloodType = recipBg.HasValue ? $"{recipBg.Value.Abo}{recipBg.Value.Rh}" : "Not Tested";

        bool hasBothBlood = donorBg.HasValue && recipBg.HasValue;
        bool aboOk = hasBothBlood && IsAboCompatibleRule(donorBg!.Value.Abo, recipBg!.Value.Abo);
        string aboEval = !hasBothBlood
            ? "Incomplete: Blood group test missing for donor or recipient."
            : aboOk
                ? $"ABO Compatible ({donorBg!.Value.Abo} donor -> {recipBg!.Value.Abo} recipient)"
                : $"ABO Incompatible ({donorBg!.Value.Abo} donor cannot donate to {recipBg!.Value.Abo} recipient)";

        string rhEval = !hasBothBlood
            ? "Rh evaluation pending blood group results."
            : (donorBg!.Value.Rh == "+" && recipBg!.Value.Rh == "-")
                ? "Rh Caution: Rh+ donor to Rh- recipient (clinical review advised)."
                : $"Rh Acceptable ({donorBg.Value.Rh} -> {recipBg!.Value.Rh})";

        // Compare HLA alleles per locus using set matching so allele order (pos 1 vs 2) does not penalize a valid match.
        int sharedPositions = 0;
        int matchedCount = 0;
        var mismatchedAntigens = new List<string>();

        var loci = donorAlleles.Select(a => a.HlaLocus)
            .Intersect(recipAlleles.Select(a => a.HlaLocus), StringComparer.OrdinalIgnoreCase)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var locus in loci)
        {
            var dSet = donorAlleles.Where(a => a.HlaLocus.Equals(locus, StringComparison.OrdinalIgnoreCase))
                                   .Select(a => a.ReportedAllele)
                                   .ToList();
            var rPool = recipAlleles.Where(a => a.HlaLocus.Equals(locus, StringComparison.OrdinalIgnoreCase))
                                    .Select(a => a.ReportedAllele)
                                    .ToList();

            sharedPositions += Math.Min(dSet.Count, rPool.Count);
            foreach (var dAllele in dSet)
            {
                var idx = rPool.FindIndex(r => r.Equals(dAllele, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    matchedCount++;
                    rPool.RemoveAt(idx);
                }
                else
                {
                    mismatchedAntigens.Add(dAllele);
                }
            }
        }

        // Check Donor-Specific Antibodies (DSA): match recipient antibody targets against donor alleles.
        var dsaWarnings = new List<string>();
        decimal maxDsaMfi = 0m;
        foreach (var dAllele in donorAlleles)
        {
            foreach (var ab in recipAntibodies)
            {
                if (DoesAntigenMatchAllele(ab.TargetAntigen, dAllele.ReportedAllele))
                {
                    if (ab.MeasuredValue > maxDsaMfi)
                    {
                        maxDsaMfi = ab.MeasuredValue;
                    }
                    string tier = ab.MeasuredValue >= 1000m ? "HIGH MFI" : ab.MeasuredValue >= 500m ? "MODERATE MFI" : "LOW MFI";
                    dsaWarnings.Add($"{ab.TargetAntigen} vs donor {dAllele.ReportedAllele}: {ab.MeasuredValue:N0} {ab.MeasurementName} ({tier})");
                }
            }
        }

        // Compute deterministic screening score (0 - 100) for ranking candidates
        int score = 0;
        string verdict;
        string risk;

        if (!hasBothBlood)
        {
            verdict = "PENDING — Missing Blood Group Test";
            risk = "Pending";
        }
        else if (!aboOk)
        {
            verdict = "INCOMPATIBLE — ABO Blood Group Mismatch";
            risk = "Incompatible";
        }
        else
        {
            score = 50; // Base score for ABO compatibility
            if (donorBg!.Value.Rh == recipBg!.Value.Rh || donorBg.Value.Rh == "-")
            {
                score += 10;
            }
            if (sharedPositions > 0)
            {
                score += (int)Math.Round(30.0 * matchedCount / sharedPositions);
            }
            if (maxDsaMfi >= 1000m)
            {
                score = Math.Max(15, score - 35);
                verdict = "CAUTION — ABO Compatible, High DSA Risk";
                risk = "High";
            }
            else if (maxDsaMfi >= 500m)
            {
                score = Math.Max(30, score - 15);
                verdict = "COMPATIBLE — Moderate DSA Review Needed";
                risk = "Moderate";
            }
            else
            {
                score += 10;
                verdict = sharedPositions == 0
                    ? "COMPATIBLE (ABO) — HLA Typing Pending"
                    : "COMPATIBLE — Strong Candidate";
                risk = "Low";
            }
        }

        string notes = $"Academic assessment summary: {aboEval}. {rhEval}. " +
                       (sharedPositions > 0 ? $"HLA match: {matchedCount}/{sharedPositions} shared alleles. " : "HLA typing incomplete. ") +
                       (dsaWarnings.Count > 0 ? $"DSA alerts: {string.Join("; ", dsaWarnings)}." : "No donor-specific antibody flags detected.");

        return new CompatibilityReport
        {
            Donor = donor,
            Recipient = recipient,
            DonorBloodType = donorBloodType,
            RecipientBloodType = recipBloodType,
            IsAboCompatible = aboOk,
            AboEvaluation = aboEval,
            RhEvaluation = rhEval,
            DonorAlleles = donorAlleles,
            RecipientAlleles = recipAlleles,
            RecipientAntibodies = recipAntibodies,
            SharedTypedPositions = sharedPositions,
            MatchedAlleleCount = matchedCount,
            MismatchedDonorAntigens = mismatchedAntigens,
            DsaWarnings = dsaWarnings,
            OverallVerdict = verdict,
            RiskLevel = risk,
            MatchScore = Math.Clamp(score, 0, 100),
            SummaryNotes = notes
        };
    }

    public static bool IsAboCompatibleRule(string donorAbo, string recipientAbo) =>
        (donorAbo.ToUpperInvariant(), recipientAbo.ToUpperInvariant()) switch
        {
            ("O", _) => true,
            ("A", "A") or ("A", "AB") => true,
            ("B", "B") or ("B", "AB") => true,
            ("AB", "AB") => true,
            _ => false
        };

    private static bool DoesAntigenMatchAllele(string targetAntigen, string reportedAllele)
    {
        // Convert e.g. "HLA-A2" -> ("A", "2") and "A*02:01" -> ("A", "2")
        var agMatch = Regex.Match(targetAntigen.Trim(), @"^(?:HLA-)?([A-Za-z0-9]+?)(\d+)$", RegexOptions.IgnoreCase);
        var alMatch = Regex.Match(reportedAllele.Trim(), @"^([A-Za-z0-9]+)\*(\d+)", RegexOptions.IgnoreCase);
        if (agMatch.Success && alMatch.Success)
        {
            var agLocus = agMatch.Groups[1].Value.ToUpperInvariant();
            var alLocus = alMatch.Groups[1].Value.ToUpperInvariant();
            if (!alLocus.StartsWith(agLocus, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (int.TryParse(agMatch.Groups[2].Value, out int agGroup) &&
                int.TryParse(alMatch.Groups[2].Value, out int alGroup))
            {
                return agGroup == alGroup;
            }
        }

        return reportedAllele.Contains(targetAntigen.Replace("HLA-", "", StringComparison.OrdinalIgnoreCase), StringComparison.OrdinalIgnoreCase);
    }
}
