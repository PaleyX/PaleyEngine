using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

/// <summary>
/// E2E tests for saving query results as Snapshots.
/// </summary>
[Collection("Aspire")]
public class SnapshotTests(AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task SaveSnapshot_RequiresExecutedCleanQuery()
    {
        // Open PaleyEngine and wait for Blazor interactivity.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var saveSnapshot = Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Snapshot",
                Exact = true
            });

        // No query has been executed yet.
        await Expect(saveSnapshot).ToBeDisabledAsync();

        // Execute the current Designer query.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Run", Exact = true })
            .ClickAsync();

        // The completed query should enable Save Snapshot.
        await Expect(saveSnapshot).ToBeEnabledAsync();

        // Open the Snapshot dialog.
        await saveSnapshot.ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Verify the dialog contains the expected fields.
        await Expect(dialog.Locator("#snapshot-name"))
            .ToBeVisibleAsync();

        await Expect(dialog.Locator("#snapshot-notes"))
            .ToBeVisibleAsync();

        // Cancel without saving.
        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Cancel" })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Change the Designer after query execution.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        // The result is now stale, so saving must be disabled.
        await Expect(saveSnapshot).ToBeDisabledAsync();
    }
}