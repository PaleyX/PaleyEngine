using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class WorkspaceTests(AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task CanSwitchBetweenDesignerAndProfiles()
    {
        // Open PaleyEngine and wait for Blazor.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Locate the workspace tabs.
        var designer = Page.Locator(
            ".workspace-tab",
            new() { HasText = "Designer" });

        var profiles = Page.Locator(
            ".workspace-tab",
            new() { HasText = "Profiles" });

        // Designer should initially be active.
        await Expect(designer)
            .ToHaveAttributeAsync("aria-pressed", "true");

        // Switch to Profiles.
        await profiles.ClickAsync();

        await Expect(profiles)
            .ToHaveAttributeAsync("aria-pressed", "true");

        await Expect(designer)
            .ToHaveAttributeAsync("aria-pressed", "false");

        // Switch back to Designer.
        await designer.ClickAsync();

        await Expect(designer)
            .ToHaveAttributeAsync("aria-pressed", "true");

        await Expect(profiles)
            .ToHaveAttributeAsync("aria-pressed", "false");
    }
}