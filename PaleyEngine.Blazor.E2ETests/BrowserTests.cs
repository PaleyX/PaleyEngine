using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class BrowserTests(AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task CanOpenPaleyEngine()
    {
        await Page.GotoAsync(fixture.UiUrl);

        await Expect(Page).ToHaveTitleAsync("PaleyEngine");
    }
}