using MySqlConnector;

namespace ODMCS.App.Data;

/// <summary>
/// Represents a user-friendly database constraint or connectivity error.
/// </summary>
public sealed class DatabaseOperationException : Exception
{
    public DatabaseOperationException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}

/// <summary>
/// Centralized MySQL connection factory and ADO.NET exception translator shared across modules.
/// </summary>
public sealed class DbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(string? connectionString = null)
    {
        _connectionString = string.IsNullOrWhiteSpace(connectionString)
            ? DbConfig.GetConnectionString()
            : connectionString;
    }

    /// <summary>
    /// Creates and opens a new MySQL connection asynchronously.
    /// </summary>
    public async Task<MySqlConnection> OpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new MySqlConnection(_connectionString);
        try
        {
            await conn.OpenAsync(ct);
            return conn;
        }
        catch (MySqlException ex)
        {
            await conn.DisposeAsync();
            throw TranslateException(ex, "connecting to MySQL database organ_donation_v2");
        }
    }

    /// <summary>
    /// Verifies that the database server is reachable and returns server version metadata.
    /// </summary>
    public async Task<(bool Ok, string Message)> TestConnectionAsync(CancellationToken ct = default)
    {
        try
        {
            await using var conn = await OpenConnectionAsync(ct);
            await using var cmd = new MySqlCommand("SELECT DATABASE(), VERSION();", conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                var db = reader.IsDBNull(0) ? "unknown" : reader.GetString(0);
                var ver = reader.IsDBNull(1) ? "unknown" : reader.GetString(1);
                return (true, $"Connected to {db} (MySQL {ver})");
            }
            return (true, "Connected to MySQL.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Translates low-level MySQL error codes into clear clinical/domain validation messages.
    /// </summary>
    public static DatabaseOperationException TranslateException(MySqlException ex, string context = "saving data")
    {
        return ex.Number switch
        {
            1062 => new DatabaseOperationException(
                "A duplicate value violates a unique constraint (for example, duplicate Patient ID, Certificate Ref, or HLA Locus/Position).",
                ex),
            1451 => new DatabaseOperationException(
                "This record cannot be deleted because linked clinical records (tests, organs, vitals, or transplants) depend on it.",
                ex),
            1452 => new DatabaseOperationException(
                "The selected referenced record (Patient, Hospital, or HLA Test) does not exist.",
                ex),
            3819 => new DatabaseOperationException(
                "A database rule check failed (for example, Reported Time earlier than Sample Collection Time, Allele Position not 1 or 2, or negative Antibody value).",
                ex),
            1045 => new DatabaseOperationException(
                "MySQL authentication failed. Verify the username and password in appsettings.json.",
                ex),
            1049 => new DatabaseOperationException(
                "Database 'organ_donation_v2' was not found on the MySQL server.",
                ex),
            0 or 1042 => new DatabaseOperationException(
                $"Unable to reach the MySQL server while {context}. Ensure MySQL80 service is running.",
                ex),
            _ => new DatabaseOperationException($"Database error ({ex.Number}) while {context}: {ex.Message}", ex)
        };
    }
}
