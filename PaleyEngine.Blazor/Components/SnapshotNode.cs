namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Represents a reference to a saved Snapshot in the Designer.
///
/// The node stores the Snapshot's GUID, not its Count XML
/// or compressed bitmap.
///
/// The engine resolves the saved selection when executing
/// the query.
/// </summary>
public sealed class SnapshotNode : LeafNode
{
    /// <summary>
    /// Display name of the referenced Snapshot.
    /// </summary>
    public override string Name { get; set; } = "";

    /// <summary>
    /// Identifier of the saved Snapshot in StorageManager.
    /// This is distinct from the node's own Id.
    /// </summary>
    public Guid SnapshotId { get; set; }

    public const int Width = 120;
    public const int Height = 50;
}