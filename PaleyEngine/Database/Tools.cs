using System.Collections.Concurrent;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.Schema;

namespace PaleyEngine.Database;

/// <summary>
/// Shared database utilities, including cached XML schema
/// validation and database file handling.
/// </summary>
internal static class Tools
{
    /// <summary>
    /// Returns the full path of an existing database file.
    /// </summary>
    internal static string GetPath(string directory, string filename)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(filename);

        var path = Path.Combine(directory, filename);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"File not found: {path}");
        }

        return path;
    }
}