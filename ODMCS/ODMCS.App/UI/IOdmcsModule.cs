namespace ODMCS.App.UI;

/// <summary>
/// Common contract for every ODMCS module screen so teammates' modules plug into MainShellForm uniformly.
/// </summary>
public interface IOdmcsModule
{
    string ModuleTitle { get; }
    string ModuleSubtitle { get; }
    Task LoadDataAsync();
}
