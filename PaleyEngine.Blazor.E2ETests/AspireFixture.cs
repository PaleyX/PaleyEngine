using Aspire.Hosting;
using Aspire.Hosting.Testing;

namespace PaleyEngine.Blazor.E2ETests;

public sealed class AspireFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public string UiUrl { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        var builder =
            await DistributedApplicationTestingBuilder
                .CreateAsync(
                    typeof(Program),
                    []);


        _app = await builder.BuildAsync();

        await _app.StartAsync();

        using var cts =
            new CancellationTokenSource(
                TimeSpan.FromMinutes(2));

        await _app.ResourceNotifications
            .WaitForResourceHealthyAsync(
                "ui",
                cts.Token);

        using var client = _app.CreateHttpClient("ui");

        UiUrl = client.BaseAddress!.ToString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}