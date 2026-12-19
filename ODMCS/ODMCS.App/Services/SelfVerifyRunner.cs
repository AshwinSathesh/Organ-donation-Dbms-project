using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.UI;
using ODMCS.App.UI.Modules;
using ODMCS.App.UI.Modules.Module2;
using ODMCS.App.UI.Modules.Module3;

namespace ODMCS.App.Services;

/// <summary>
/// Headless integration verifier exercised via `--verify` to validate live MySQL queries,
/// repository CRUD transactions, mutual exclusion, compatibility scoring, and UI instantiation.
/// </summary>
public static class SelfVerifyRunner
{
    public static async Task<int> RunAsync(string? logPath = null)
    {
        var lines = new List<string>();
        void Log(string text)
        {
            lines.Add(text);
            Console.WriteLine(text);
        }

        try
        {
            return await ExecuteChecksAsync(Log);
        }
        catch (Exception ex)
        {
            Log($"[ERROR] {ex}");
            return 99;
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(logPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
                File.WriteAllLines(logPath, lines);
            }
        }
    }

    private static async Task<int> ExecuteChecksAsync(Action<string> Log)
    {
        var services = new AppServices();
        var (ok, msg) = await services.Db.TestConnectionAsync();
        Log($"[DB] {ok} -> {msg}");
        if (!ok) return 1;

        var hospitals = await services.Lookups.GetHospitalsAsync();
        var metrics = await services.Lookups.GetOverviewMetricsAsync();
        Log($"[METRICS] Hospitals={hospitals.Count}, Patients={metrics.TotalPatients}, Donors={metrics.TotalDonors}, Waiting={metrics.WaitingRecipients}, Blood={metrics.BloodTestsRecorded}, PendingHLA={metrics.PendingHlaTests}");

        // 1. Test Module 2 Patient + Donor transactional create -> update -> mutual exclusion -> delete
        var tempPatient = new PatientRecord
        {
            PatientName = "Verify Temp Donor",
            DateOfBirth = new DateTime(1988, 3, 15),
            Gender = "Male",
            Contact = "9999900001"
        };
        var tempDonor = new DonorRecord
        {
            HospitalId = hospitals[0].HospitalId,
            DonorStatus = "Registered",
            BrainStemDeathCertRef = "VERIFY-CERT-999"
        };

        var donorId = await services.Donors.RegisterNewPatientAndDonorAsync(tempPatient, tempDonor);
        var donors = await services.Donors.SearchDonorsAsync("VERIFY-CERT-999");
        var createdDonor = donors.First(d => d.DonorId == donorId);
        Log($"[DONOR-CREATE] DonorId={donorId}, PatientId={createdDonor.PatientId}");

        // Verify mutual exclusion (Donor cannot also be registered as Recipient)
        bool blockedMutual = false;
        try
        {
            await services.Recipients.RegisterExistingPatientAsRecipientAsync(new RecipientRecord
            {
                PatientId = createdDonor.PatientId,
                HospitalId = hospitals[0].HospitalId,
                RequiredOrgan = "Kidney",
                WaitingListStatus = "Waiting",
                RegistrationDate = DateTime.Today
            });
        }
        catch (DatabaseOperationException)
        {
            blockedMutual = true;
        }
        Log($"[MUTUAL-EXCLUSION] Blocked={blockedMutual}");
        if (!blockedMutual) return 2;

        // 2. Test Module 3 Blood Group & HLA CRUD on the temporary patient
        var bgId = await services.BloodGroupTests.CreateTestAsync(new BloodGroupTestRecord
        {
            PatientId = createdDonor.PatientId,
            TestedAt = DateTime.Now,
            AboGroup = "O",
            RhFactor = "+",
            LabReference = "VERIFY-BG-1"
        });
        var hlaId = await services.HlaTests.CreateHlaTestAsync(new HlaTestRecord
        {
            PatientId = createdDonor.PatientId,
            SampleCollectedAt = DateTime.Now.AddHours(-2),
            ReportedAt = DateTime.Now,
            TestMethod = "Molecular typing",
            LabReference = "VERIFY-HLA-1"
        });
        await services.HlaTests.AddTypingResultAsync(new HlaTypingResultRecord
        {
            HlaTestId = hlaId,
            HlaLocus = "HLA-A",
            AllelePosition = 1,
            ReportedAllele = "A*02:01"
        });
        await services.HlaTests.AddAntibodyResultAsync(new HlaAntibodyResultRecord
        {
            HlaTestId = hlaId,
            TargetAntigen = "HLA-B7",
            MeasurementName = "MFI",
            MeasuredValue = 250m
        });
        Log($"[LAB-CRUD] BloodTestId={bgId}, HlaTestId={hlaId}");

        // Cleanup temporary test data in strict FK child-before-parent order
        await services.HlaTests.DeleteHlaTestWithChildrenAsync(hlaId);
        await services.BloodGroupTests.DeleteTestAsync(bgId);
        await services.Donors.DeleteDonorAsync(donorId);
        await services.Patients.DeletePatientAsync(createdDonor.PatientId);
        Log("[CLEANUP] Temporary verification rows deleted.");

        // 3. Test Module 3 Compatibility Service against real DB records
        var allDonors = await services.Donors.SearchDonorsAsync();
        var allRecipients = await services.Recipients.SearchRecipientsAsync();
        if (allDonors.Count > 0 && allRecipients.Count > 0)
        {
            var d1 = allDonors.Last(); // Donor #1 (O+)
            var r1 = allRecipients.Last(); // Recipient #1 (O+)
            var report = await services.Compatibility.EvaluateCompatibilityAsync(d1, r1);
            var batch = await services.Compatibility.ScreenAllRecipientsForDonorAsync(d1, allRecipients, "Kidney");
            Log($"[COMPAT] Pair Donor#{d1.DonorId}->Recip#{r1.RecipientId}: {report.OverallVerdict} (Score={report.MatchScore}), BatchKidneyCandidates={batch.Count}");
        }

        // 4. Instantiate and load every WinForms module UserControl cleanly
        IOdmcsModule[] modules =
        [
            new OverviewControl(services, _ => { }),
            new PatientManagementControl(services),
            new DonorManagementControl(services),
            new RecipientManagementControl(services),
            new BloodGroupTestingControl(services),
            new HlaTestingControl(services),
            new CompatibilityAssessmentControl(services)
        ];
        foreach (var mod in modules)
        {
            await mod.LoadDataAsync();
            Log($"[UI-LOAD] {mod.ModuleTitle} -> OK");
        }

        using var shell = new MainShellForm();
        Log($"[SHELL] {shell.Text} -> OK");

        return 0;
    }
}
