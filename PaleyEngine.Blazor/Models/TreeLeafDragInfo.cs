namespace PaleyEngine.Blazor.Models;

/// <summary>
/// Describes an item being dragged from the Explorer.
///
/// The ExplorerItem union identifies the item being dragged,
/// while the coordinates describe its current pointer position.
/// </summary>
public sealed record TreeLeafDragInfo(
    ExplorerItem Item,
    double ClientX,
    double ClientY,
    double OffsetX,
    double OffsetY);