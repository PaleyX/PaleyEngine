using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

/// <summary>
/// E2E tests for saving and executing query results as Snapshots.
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

    /// <summary>
    /// Verifies the complete Snapshot workflow:
    ///
    /// 1. Execute an Attribute query.
    /// 2. Save its result as a Snapshot.
    /// 3. Remove the original Attribute.
    /// 4. Drag the Snapshot into the Designer.
    /// 5. Execute the Snapshot reference.
    /// 6. Verify the original selection count is reproduced.
    /// </summary>
    [Fact]
    public async Task SavedSnapshot_CanBeDraggedAndExecuted()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // -------------------------------------------------
        // Create Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        var valuesDialog = Page.Locator(".dialog-window");

        await Expect(valuesDialog).ToBeVisibleAsync();

        // Find Female in the Values grid.
        var valueCell = valuesDialog
            .Locator(
                ".values-grid tbody td:nth-child(2) .truncated-text")
            .GetByText(
                "Female",
                new() { Exact = true });

        await Expect(valueCell).ToBeVisibleAsync();

        // Select the containing row.
        var row = valueCell.Locator("xpath=../..");

        await row.ClickAsync();

        await Expect(row)
            .ToHaveClassAsync("selected-row");

        await Expect(
            row.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        // Confirm the Values selection.
        await valuesDialog.Locator(".dialog-ok")
            .ClickAsync();

        await Expect(valuesDialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute the original query
        // -------------------------------------------------

        await QueryTools.RunQueryAsync(Page);

        var selection = QueryTools.GetSelection(Page);

        // Known Million7 result for Gender = Female.
        await Expect(selection)
            .ToHaveTextAsync("499,372");

        // Capture the displayed count.
        var originalCount = await selection.InnerTextAsync();

        // -------------------------------------------------
        // Save the query result as a Snapshot
        // -------------------------------------------------

        var snapshotName =
            $"E2E Snapshot {Guid.NewGuid():N}";

        var saveSnapshot = Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "Snapshot",
                Exact = true
            });

        await Expect(saveSnapshot).ToBeEnabledAsync();

        await saveSnapshot.ClickAsync();

        var saveDialog = Page.Locator(".dialog-form-window");

        await Expect(saveDialog).ToBeVisibleAsync();

        await saveDialog.Locator("#snapshot-name")
            .FillAsync(snapshotName);

        await saveDialog.Locator("#snapshot-notes")
            .FillAsync("Created by Playwright E2E test");

        await saveDialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        // Successful save closes the dialog.
        await Expect(saveDialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Remove the original Attribute
        // -------------------------------------------------

        var attribute = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".attribute-box");

        await Expect(attribute).ToHaveCountAsync(1);

        await attribute.Locator(".attribute-close")
            .ClickAsync();

        await Expect(attribute).ToHaveCountAsync(0);

        // -------------------------------------------------
        // Locate the saved Snapshot in Explorer
        // -------------------------------------------------

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Snapshots", Exact = true })
            .ClickAsync();

        var explorerSnapshot = Page
            .Locator(".tree-drag-snapshot")
            .Filter(new() { HasText = snapshotName });

        await Expect(explorerSnapshot).ToBeVisibleAsync();

        // -------------------------------------------------
        // Drag the Snapshot onto the Designer
        // -------------------------------------------------

        await DragTools.DragSnapshotToDesignerAsync(
            Page,
            snapshotName);

        var snapshotBox = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".snapshot-box");

        await Expect(snapshotBox).ToHaveCountAsync(1);

        await Expect(
            snapshotBox.Locator(".snapshot-name"))
            .ToHaveTextAsync(snapshotName);

        // Snapshot references do not require a Values dialog.
        await Expect(Page.Locator(".dialog-window"))
            .ToHaveCountAsync(0);

        // -------------------------------------------------
        // Execute the Snapshot reference
        // -------------------------------------------------

        await QueryTools.RunQueryAsync(Page);

        // The Snapshot must reproduce the original selection.
        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync(originalCount);
    }

    [Fact]
    public async Task SnapshotInsideAndBoxCombinesWithAttribute()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // -------------------------------------------------
        // Create Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        var valuesDialog = Page.Locator(".dialog-window");

        await Expect(valuesDialog).ToBeVisibleAsync();

        var femaleCell = valuesDialog
            .Locator(
                ".values-grid tbody td:nth-child(2) .truncated-text")
            .GetByText("Female", new() { Exact = true });

        await Expect(femaleCell).ToBeVisibleAsync();

        var femaleRow = femaleCell.Locator("xpath=../..");

        await femaleRow.ClickAsync();

        await Expect(femaleRow)
            .ToHaveClassAsync("selected-row");

        await valuesDialog.Locator(".dialog-ok")
            .ClickAsync();

        await Expect(valuesDialog).Not.ToBeVisibleAsync();

        // Execute the original query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("499,372");

        // -------------------------------------------------
        // Save the result as a Snapshot
        // -------------------------------------------------

        var snapshotName =
            $"Nested Snapshot {Guid.NewGuid():N}";

        var saveSnapshot = Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Snapshot", Exact = true });

        await Expect(saveSnapshot).ToBeEnabledAsync();

        await saveSnapshot.ClickAsync();

        var saveDialog = Page.Locator(".dialog-form-window");

        await Expect(saveDialog).ToBeVisibleAsync();

        await saveDialog.Locator("#snapshot-name")
            .FillAsync(snapshotName);

        await saveDialog.Locator("#snapshot-notes")
            .FillAsync("Nested Snapshot E2E test");

        await saveDialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(saveDialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Remove the original Gender Attribute
        // -------------------------------------------------

        var attribute = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".attribute-box");

        await Expect(attribute).ToHaveCountAsync(1);

        await attribute.Locator(".attribute-close")
            .ClickAsync();

        await Expect(attribute).ToHaveCountAsync(0);

        // -------------------------------------------------
        // Create an AND logic box
        // -------------------------------------------------

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var andBox = Page.Locator(".logic-box");

        await Expect(andBox).ToHaveCountAsync(1);

        var andCanvas = andBox.Locator(".query-canvas");

        await Expect(andCanvas).ToBeVisibleAsync();

        // -------------------------------------------------
        // Locate the saved Snapshot
        // -------------------------------------------------

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Snapshots", Exact = true })
            .ClickAsync();

        var explorerSnapshot = Page
            .Locator(".tree-drag-snapshot")
            .Filter(new() { HasText = snapshotName });

        await Expect(explorerSnapshot).ToBeVisibleAsync();

        // -------------------------------------------------
        // Drag Snapshot into the AND box
        // -------------------------------------------------

        await DragTools.DragSnapshotAsync(
            Page,
            snapshotName,
            andCanvas);

        var snapshotBox = andCanvas.Locator(".snapshot-box");

        await Expect(snapshotBox).ToHaveCountAsync(1);

        await Expect(snapshotBox.Locator(".snapshot-name"))
            .ToHaveTextAsync(snapshotName);

        // -------------------------------------------------
        // Add Age = 20 OR 21 to the same AND box
        // -------------------------------------------------

        // Switch Explorer back to Attributes.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Attributes", Exact = true })
            .ClickAsync();

        await DragTools.DragAttributeAsync(
            Page,
            "Age",
            andCanvas);

        await Expect(valuesDialog).ToBeVisibleAsync();

        foreach (var value in new[] { "20", "21" })
        {
            var valueCell = valuesDialog
                .Locator(
                    ".values-grid tbody td:nth-child(2) .truncated-text")
                .GetByText(value, new() { Exact = true });

            await Expect(valueCell).ToBeVisibleAsync();

            var row = valueCell.Locator("xpath=../..");

            await row.ClickAsync();

            await Expect(row)
                .ToHaveClassAsync("selected-row");
        }

        await valuesDialog.Locator(".dialog-ok")
            .ClickAsync();

        await Expect(valuesDialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute the combined query
        // -------------------------------------------------

        await QueryTools.RunQueryAsync(Page);

        // Gender = Female AND (Age = 20 OR 21)
        // Known Million7 selection count.
        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("11,821");
    }

}