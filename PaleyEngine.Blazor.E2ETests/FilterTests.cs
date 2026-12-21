using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class FilterTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task EmptyQueryRespectsSelectedFilter()
    {
        // Open PaleyEngine and wait for Blazor.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Locate the filter dropdown.
        var filter = Page.Locator("#query-filter");

        // Locate the Run button.
        var run = Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Run",
                Exact = true
            });

        // Locate the Universe metric.
        var universe = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Universe" })
            })
            .Locator(".status-value");

        // Locate the Selection metric.
        var selection = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Selection" })
            })
            .Locator(".status-value");

        // -------------------------------------------------
        // Individuals: empty query.
        // -------------------------------------------------

        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "Individuals"
            });

        await Expect(filter)
            .ToHaveJSPropertyAsync(
                "selectedIndex",
                0);

        await run.ClickAsync();

        await Expect(universe)
            .ToHaveTextAsync("1,000,007");

        await Expect(selection)
            .ToHaveTextAsync("1,000,007");

        await Expect(run).ToBeEnabledAsync();

        // -------------------------------------------------
        // One per household: empty query.
        // -------------------------------------------------

        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "One per household"
            });

        // Verify the browser selected the correct option.
        await Expect(filter)
            .ToHaveJSPropertyAsync(
                "selectedIndex",
                1);

        await run.ClickAsync();

        await Expect(universe)
            .ToHaveTextAsync("1,000,007");

        await Expect(selection)
            .ToHaveTextAsync("425,916");
    }
}
