namespace PaleyEngine.Blazor.Models.Menus;

/// <summary>
/// Identifies the Designer leaf that was right-clicked
/// and the screen position at which to display its menu.
/// </summary>
public sealed record LeafContextMenuRequest(
    Guid LeafId,
    double ClientX,
    double ClientY);