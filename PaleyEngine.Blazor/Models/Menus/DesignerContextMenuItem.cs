namespace PaleyEngine.Blazor.Models.Menus;

/// <summary>
/// Represents a command displayed in a Designer context menu.
/// </summary>
public sealed record DesignerContextMenuItem(
    string Id,
    string Text);