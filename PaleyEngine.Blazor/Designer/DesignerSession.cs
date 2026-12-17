using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Designer;

public sealed class DesignerSession
{
    public Guid SessionId { get; } = Guid.NewGuid();

    public DesignCanvas RootCanvas { get; } = new();
}