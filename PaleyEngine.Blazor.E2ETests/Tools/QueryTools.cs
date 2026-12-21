using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests.Tools;

public static class QueryTools
{
    public static async Task RunQueryAsync(IPage page)
    {
        var run = page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Run",
                Exact = true
            });

        await run.ClickAsync();
    }

    public static ILocator GetUniverse(IPage page)
    {
        return GetStatusMetric(page, "Universe");
    }

    public static ILocator GetSelection(IPage page)
    {
        return GetStatusMetric(page, "Selection");
    }

    private static ILocator GetStatusMetric(
        IPage page,
        string label)
    {
        return page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = page.Locator(".status-label")
                    .GetByText(
                        label,
                        new() { Exact = true })
            })
            .Locator(".status-value");
    }
}