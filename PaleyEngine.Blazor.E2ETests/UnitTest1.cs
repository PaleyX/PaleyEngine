using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests;

public class BrowserTests : PageTest
{
    [Fact]
    public async Task CanOpenWebPage()
    {
        await Page.GotoAsync("https://example.com");

        await Expect(Page).ToHaveTitleAsync("Example Domain");
    }

    [Fact]
    public async Task CanOpenPaleyEngine()
    {
        await Page.GotoAsync(
            "https://ui-paleyengine.dev.localhost:7058");

        await Expect(Page).ToHaveTitleAsync("PaleyEngine");
    }
}