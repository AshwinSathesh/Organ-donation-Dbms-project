using System.Text.Json;

namespace ODMCS.App.Data;

/// <summary>
/// Loads database configuration from appsettings.json or environment override.
/// </summary>
public static class DbConfig
{
    private const string EnvOverrideKey = "ODMCS_CONNECTION_STRING";
    private const string DefaultConnectionString =
        "Server=localhost;Port=3306;Database=organ_donation_v2;Uid=root;Pwd=Malak@2341;AllowUserVariables=True;";

    /// <summary>
    /// Gets the active MySQL connection string for organ_donation_v2.
    /// </summary>
    public static string GetConnectionString()
    {
        var envValue = Environment.GetEnvironmentVariable(EnvOverrideKey);
        if (!string.IsNullOrWhiteSpace(envValue))
        {
            return envValue;
        }

        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            return DefaultConnectionString;
        }

        try
        {
            using var stream = File.OpenRead(configPath);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var csSection) &&
                csSection.TryGetProperty("OdmcsDb", out var connElem))
            {
                var value = connElem.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        catch
        {
            // Fall back to default local development string if JSON is malformed.
        }

        return DefaultConnectionString;
    }
}
