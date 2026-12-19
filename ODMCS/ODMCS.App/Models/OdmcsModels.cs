namespace ODMCS.App.Models;

/// <summary>
/// Lightweight hospital reference item for dropdown bindings.
/// </summary>
public sealed class HospitalOption
{
    public uint HospitalId { get; init; }
    public string HospitalName { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string? HospitalTier { get; init; }

    public string DisplayLabel => $"{HospitalName} ({City})";
    public override string ToString() => DisplayLabel;
}

/// <summary>
/// Lightweight patient option for dropdowns in Donor, Recipient, and Lab Test screens.
/// </summary>
public sealed class PatientOption
{
    public uint PatientId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string RoleBadge { get; init; } = "Unassigned";

    public string DisplayLabel => $"#{PatientId} - {PatientName} [{RoleBadge}]";
    public override string ToString() => DisplayLabel;
}

/// <summary>
/// Core patient record mapped to the patient table with joined classification summaries.
/// </summary>
public sealed class PatientRecord
{
    public uint PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Contact { get; set; }

    // Derived read-only summary columns from joined tables
    public string Classification { get; set; } = "Unassigned";
    public string HospitalName { get; set; } = "—";
    public string LatestBloodGroup { get; set; } = "Not Tested";
    public int HlaTestCount { get; set; }
    public int PendingHlaCount { get; set; }
    public int VitalLogCount { get; set; }

    public int? AgeYears => DateOfBirth.HasValue
        ? (int)Math.Floor((DateTime.Today - DateOfBirth.Value.Date).TotalDays / 365.2425)
        : null;
}

/// <summary>
/// Detailed medical profile displayed in the Patient Medical Record drawer.
/// </summary>
public sealed class PatientMedicalProfile
{
    public PatientRecord Patient { get; init; } = new();
    public DonorRecord? Donor { get; init; }
    public RecipientRecord? Recipient { get; init; }
    public List<BloodGroupTestRecord> BloodGroupTests { get; init; } = [];
    public List<HlaTestRecord> HlaTests { get; init; } = [];
}

/// <summary>
/// Donor record mapped to donor + joined patient, hospital, and blood group data.
/// </summary>
public sealed class DonorRecord
{
    public uint DonorId { get; set; }
    public uint PatientId { get; set; }
    public uint HospitalId { get; set; }
    public string DonorStatus { get; set; } = "Registered";
    public string? BrainStemDeathCertRef { get; set; }
    public DateTime? BrainStemDeathCertifiedAt { get; set; }

    // Joined display fields
    public string PatientName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Contact { get; set; }
    public string HospitalName { get; set; } = string.Empty;
    public string HospitalCity { get; set; } = string.Empty;
    public string LatestBloodGroup { get; set; } = "Not Tested";
    public int OrganCount { get; set; }
}

/// <summary>
/// Recipient record mapped to recipient + joined patient, hospital, and test summaries.
/// </summary>
public sealed class RecipientRecord
{
    public uint RecipientId { get; set; }
    public uint PatientId { get; set; }
    public uint HospitalId { get; set; }
    public string RequiredOrgan { get; set; } = "Kidney";
    public string WaitingListStatus { get; set; } = "Waiting";
    public DateTime RegistrationDate { get; set; } = DateTime.Today;

    // Joined display fields
    public string PatientName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Contact { get; set; }
    public string HospitalName { get; set; } = string.Empty;
    public string HospitalCity { get; set; } = string.Empty;
    public string LatestBloodGroup { get; set; } = "Not Tested";
    public int PendingHlaCount { get; set; }
}

/// <summary>
/// Blood group test record mapped to blood_group_test.
/// </summary>
public sealed class BloodGroupTestRecord
{
    public ulong BloodTestId { get; set; }
    public uint PatientId { get; set; }
    public DateTime TestedAt { get; set; } = DateTime.Now;
    public string AboGroup { get; set; } = "O";
    public string RhFactor { get; set; } = "+";
    public string? LabReference { get; set; }

    // Joined display fields
    public string PatientName { get; set; } = string.Empty;
    public string PatientRole { get; set; } = "Unassigned";
    public string BloodType => $"{AboGroup}{RhFactor}";
}

/// <summary>
/// HLA examination header record mapped to hla_test.
/// </summary>
public sealed class HlaTestRecord
{
    public ulong HlaTestId { get; set; }
    public uint PatientId { get; set; }
    public DateTime SampleCollectedAt { get; set; } = DateTime.Now;
    public DateTime? ReportedAt { get; set; }
    public string? LabReference { get; set; }
    public string? TestMethod { get; set; }

    // Joined display fields
    public string PatientName { get; set; } = string.Empty;
    public string PatientRole { get; set; } = "Unassigned";
    public int TypingAlleleCount { get; set; }
    public int AntibodyCount { get; set; }
    public string Status => ReportedAt.HasValue ? "Reported" : "Pending";
}

/// <summary>
/// Individual HLA typing allele result mapped to hla_typing_result.
/// </summary>
public sealed class HlaTypingResultRecord
{
    public ulong TypingResultId { get; set; }
    public ulong HlaTestId { get; set; }
    public string HlaLocus { get; set; } = "HLA-A";
    public byte AllelePosition { get; set; } = 1;
    public string ReportedAllele { get; set; } = string.Empty;
}

/// <summary>
/// Individual HLA antibody result mapped to hla_antibody_result.
/// </summary>
public sealed class HlaAntibodyResultRecord
{
    public ulong AntibodyResultId { get; set; }
    public ulong HlaTestId { get; set; }
    public string TargetAntigen { get; set; } = string.Empty;
    public string MeasurementName { get; set; } = "MFI";
    public decimal MeasuredValue { get; set; }
}

/// <summary>
/// Organ summary used for compatibility screening context.
/// </summary>
public sealed class OrganSummary
{
    public uint OrganId { get; set; }
    public uint DonorId { get; set; }
    public string OrganType { get; set; } = string.Empty;
    public string OrganStatus { get; set; } = string.Empty;
    public DateTime? CollectionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

/// <summary>
/// Detailed compatibility evaluation between one donor and one recipient.
/// </summary>
public sealed class CompatibilityReport
{
    public DonorRecord Donor { get; init; } = new();
    public RecipientRecord Recipient { get; init; } = new();
    public string DonorBloodType { get; init; } = "Not Tested";
    public string RecipientBloodType { get; init; } = "Not Tested";
    public bool IsAboCompatible { get; init; }
    public string AboEvaluation { get; init; } = string.Empty;
    public string RhEvaluation { get; init; } = string.Empty;

    public List<HlaTypingResultRecord> DonorAlleles { get; init; } = [];
    public List<HlaTypingResultRecord> RecipientAlleles { get; init; } = [];
    public List<HlaAntibodyResultRecord> RecipientAntibodies { get; init; } = [];

    public int SharedTypedPositions { get; init; }
    public int MatchedAlleleCount { get; init; }
    public List<string> MismatchedDonorAntigens { get; init; } = [];
    public List<string> DsaWarnings { get; init; } = [];

    public string OverallVerdict { get; init; } = string.Empty;
    public string RiskLevel { get; init; } = "Pending";
    public int MatchScore { get; init; }
    public string SummaryNotes { get; init; } = string.Empty;
}

/// <summary>
/// Row model for batch screening all waiting recipients against a selected donor.
/// </summary>
public sealed class RecipientScreeningRow
{
    public uint RecipientId { get; init; }
    public uint PatientId { get; init; }
    public string RecipientName { get; init; } = string.Empty;
    public string HospitalName { get; init; } = string.Empty;
    public string RequiredOrgan { get; init; } = string.Empty;
    public string WaitingListStatus { get; init; } = string.Empty;
    public string BloodType { get; init; } = string.Empty;
    public bool AboCompatible { get; init; }
    public string HlaMatchSummary { get; init; } = string.Empty;
    public string DsaRisk { get; init; } = string.Empty;
    public int MatchScore { get; init; }
    public string OverallVerdict { get; init; } = string.Empty;
}

/// <summary>
/// Quick summary metrics shown on the header/overview for Modules 2 and 3.
/// </summary>
public sealed class Module23Metrics
{
    public int TotalPatients { get; init; }
    public int TotalDonors { get; init; }
    public int WaitingRecipients { get; init; }
    public int BloodTestsRecorded { get; init; }
    public int PendingHlaTests { get; init; }
    public int CompletedHlaTests { get; init; }
}
