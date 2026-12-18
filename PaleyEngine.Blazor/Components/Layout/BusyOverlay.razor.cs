using Microsoft.AspNetCore.Components;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Components.Layout;

public partial class BusyOverlay : IDisposable
{
    [Inject]
    private BusyState BusyState { get; set; } = null!;

    protected override void OnInitialized()
    {
        BusyState.Changed += OnBusyChanged;
    }

    private void OnBusyChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        BusyState.Changed -= OnBusyChanged;
    }
}