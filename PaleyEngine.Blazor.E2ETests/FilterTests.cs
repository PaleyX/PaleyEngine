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
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var filter = Page.Locator("#query-filter");

        // Individuals.
        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "Individuals"
            });

        await Expect(filter)
            .ToHaveJSPropertyAsync(
                "selectedIndex",
                0);

        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetUniverse(Page))
            .ToHaveTextAsync("1,000,007");

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // One per household.
        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "One per household"
            });

        await Expect(filter)
            .ToHaveJSPropertyAsync(
                "selectedIndex",
                1);

        await QueryTools.RunQueryAsync(Page);

        // The filter changes Selection, not Universe.
        await Expect(QueryTools.GetUniverse(Page))
            .ToHaveTextAsync("1,000,007");

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("425,916");
    }
}