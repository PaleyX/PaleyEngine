namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a reference to a saved Library in the Designer.
///
/// The node stores the Library's GUID, not its query logic.
/// The engine resolves the reference when executing a query.
/// </summary>
public sealed class LibraryNode : LeafNode
{
    /// <summary>
    /// Display name of the referenced Library.
    /// </summary>
    public override string Name { get; set; } = "";

    /// <summary>
    /// Identifier of the saved Library in StorageManager.
    /// This is distinct from the node's own Id.
    /// </summary>
    public Guid LibraryId { get; set; }

    public const int Width = 120;
    public const int Height = 50;
}