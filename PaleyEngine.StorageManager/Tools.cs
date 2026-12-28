using Microsoft.Data.Sqlite;

namespace PaleyEngine.StorageManager;

internal static class Tools
{
    internal static string CreateConnectionString(string databaseDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseDirectory);

        var databasePath = Path.Combine(
            databaseDirectory,
            "libraries.db");

        return new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false
        }.ToString();
    }
}