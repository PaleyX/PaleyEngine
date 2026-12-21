using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests.Tools;

public static class PageTools
{
    public static async Task OpenPaleyEngineAsync(
        IPage page,
        string uiUrl)
    {
        await page.GotoAsync(uiUrl);

        // Wait until Blazor is interactive.
        await Assertions.Expect(
                page.Locator(".home-page"))
            .ToHaveAttributeAsync(
                "data-interactive",
                "true");
    }
}