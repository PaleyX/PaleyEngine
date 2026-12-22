namespace PaleyEngine.StorageManager;

/// <summary>
/// Represents an error encountered while managing
/// persistent storage.
/// </summary>
public sealed class StorageManagerException : Exception
{
    public StorageManagerException(string message)
        : base(message)
    {
    }

    public StorageManagerException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}