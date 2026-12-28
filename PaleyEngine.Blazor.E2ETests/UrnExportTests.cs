using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class UrnExportTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task ExportUrnsRequiresCurrentQuery()
    {
        // Open PaleyEngine and wait for Blazor interactivity.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var export = Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Ids",
                Exact = true
            });

        // No query has been executed yet.
        // Export must be disabled.
        await Expect(export).ToBeDisabledAsync();

        // Execute an empty Individuals query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // The current query is now valid for export.
        await Expect(export).ToBeEnabledAsync();

        // Change the filter without rerunning the query.
        var filter = Page.Locator("#query-filter");

        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "One per household"
            });

        // The Designer no longer matches the executed query.
        // Export must be disabled.
        await Expect(export).ToBeDisabledAsync();

        // Execute the modified query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("425,916");

        // Export becomes available again.
        await Expect(export).ToBeEnabledAsync();

        // Change the Designer logic.
        await Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "And",
                Exact = true
            })
            .ClickAsync();

        await Expect(Page.Locator(".logic-box"))
            .ToHaveCountAsync(1);

        // The query is stale again.
        // Export must be disabled.
        await Expect(export).ToBeDisabledAsync();
    }

    [Fact]
    public async Task ExportUrnsDownloadsCorrectFile()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Add Age to the Designer.
        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Age");

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Select Age = 20 using exact matching.
        var valueCell = dialog
            .Locator(
                ".values-grid tbody td:nth-child(2) .truncated-text")
            .GetByText(
                "20",
                new() { Exact = true });

        await Expect(valueCell).ToBeVisibleAsync();

        var row = valueCell.Locator("xpath=../..");

        await row.ClickAsync();

        await Expect(row)
            .ToHaveClassAsync("selected-row");

        // Confirm the selection.
        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Execute Age = 20.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("12,020");

        // Locate Export URNs.
        var export = Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Ids",
                Exact = true
            });

        await Expect(export).ToBeEnabledAsync();

        // Start waiting BEFORE clicking the export button.
        // This ensures Playwright captures the download event.
        var downloadTask = Page.WaitForDownloadAsync();

        await export.ClickAsync();

        var download = await downloadTask;

        // Verify the suggested filename.
        Assert.Equal(
            "paleyengine-urns.txt",
            download.SuggestedFilename);

        // Read the downloaded file directly from Playwright.
        // No permanent file is created in the Downloads folder.
        await using var stream =
            await download.CreateReadStreamAsync();

        using var reader = new StreamReader(stream);

        long urnCount = 0;

        var uniqueUrns = new HashSet<long>();

        while (await reader.ReadLineAsync(TestContext.Current.CancellationToken) is { } line)
        {
            // Every line must contain a valid permanent URN.
            Assert.True(
                long.TryParse(line, out var urn),
                $"Invalid URN: {line}");

            Assert.True(
                urn >= 0,
                $"Negative URN: {urn}");

            // Detect duplicate URNs.
            Assert.True(
                uniqueUrns.Add(urn),
                $"Duplicate URN: {urn}");

            urnCount++;
        }

        // Verify the complete selection was downloaded.
        Assert.Equal(12_020, urnCount);
        Assert.Equal(12_020, uniqueUrns.Count);
    }
}
