using ODMCS.App.Data;
using ODMCS.App.Repositories;
using ODMCS.App.Services;

namespace ODMCS.App.Services;

/// <summary>
/// Shared dependency container passed to all module UserControls.
/// Group members implementing Modules 1, 4, 5, 6, 7, and 8 can register their repositories here.
/// </summary>
public sealed class AppServices
{
    public DbConnectionFactory Db { get; }
    public HospitalLookupRepository Lookups { get; }
    public PatientRepository Patients { get; }
    public DonorRepository Donors { get; }
    public RecipientRepository Recipients { get; }
    public BloodGroupTestRepository BloodGroupTests { get; }
    public HlaTestRepository HlaTests { get; }
    public CompatibilityService Compatibility { get; }

    public AppServices()
    {
        Db = new DbConnectionFactory();
        Lookups = new HospitalLookupRepository(Db);
        Patients = new PatientRepository(Db);
        Donors = new DonorRepository(Db);
        Recipients = new RecipientRepository(Db);
        BloodGroupTests = new BloodGroupTestRepository(Db);
        HlaTests = new HlaTestRepository(Db);
        Compatibility = new CompatibilityService(Db);
    }
}
