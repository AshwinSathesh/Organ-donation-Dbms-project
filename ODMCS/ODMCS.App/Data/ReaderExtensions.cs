using MySqlConnector;

namespace ODMCS.App.Data;

/// <summary>
/// Safe nullable field readers for MySqlDataReader to keep repository mapping concise.
/// </summary>
public static class ReaderExtensions
{
    public static string? GetNullableString(this MySqlDataReader reader, string column)
    {
        var ord = reader.GetOrdinal(column);
        return reader.IsDBNull(ord) ? null : reader.GetString(ord);
    }

    public static DateTime? GetNullableDateTime(this MySqlDataReader reader, string column)
    {
        var ord = reader.GetOrdinal(column);
        return reader.IsDBNull(ord) ? null : reader.GetDateTime(ord);
    }

    public static string GetStringOrDefault(this MySqlDataReader reader, string column, string fallback = "")
    {
        var ord = reader.GetOrdinal(column);
        return reader.IsDBNull(ord) ? fallback : reader.GetString(ord);
    }
}
