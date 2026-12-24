namespace PaleyEngine.Schemas;

/// <summary>
/// Represents an error encountered while processing
/// or validating XML against a PaleyEngine schema.
/// </summary>
public sealed class SchemasException : Exception
{
    public SchemasException(string message)
        : base(message)
    {
    }

    public SchemasException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}