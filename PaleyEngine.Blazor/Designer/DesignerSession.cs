using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Designer;

public sealed class DesignerSession
{
    public DesignCanvas RootCanvas { get; } = new();
}