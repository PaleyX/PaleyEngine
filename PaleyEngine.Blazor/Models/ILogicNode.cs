namespace PaleyEngine.Blazor.Models;

public interface ILogicNode
{
    Guid Id { get; }

    int Left { get; set; }

    int Top { get; set; }

    int ZIndex { get; set; }
}