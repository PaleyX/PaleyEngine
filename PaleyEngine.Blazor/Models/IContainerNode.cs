namespace PaleyEngine.Blazor.Models;

public interface IContainerNode : ILogicNode
{
    DesignCanvas Canvas { get; }
}