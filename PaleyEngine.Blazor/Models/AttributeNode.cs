namespace PaleyEngine.Blazor.Models;

public sealed class AttributeNode : LeafNode
{
    public override string Name { get; set; } = "";

    public const int Width = 120;

    public const int Height = 50;

    public List<string> SelectedValues { get; } = [];
}