using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class ValuesSelectionTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task DraggingAttributeOpensValuesDialog()
    {
        await OpenGenderDialog();

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await Expect(dialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");
    }

    [Fact]
    public async Task CanSelectAndDeselectValueRow()
    {
        var dialog = await OpenGenderDialog();

        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.First).ToBeVisibleAsync();

        var row = rows.First;

        // Select the first row.
        await row.ClickAsync();

        await Expect(row)
            .ToHaveClassAsync("selected-row");

        await Expect(row.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Deselect the same row.
        await row.ClickAsync();

        await Expect(row)
            .Not.ToHaveClassAsync("selected-row");

        await Expect(row.Locator("input[type='checkbox']"))
            .Not.ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 0 values");
    }

    [Fact]
    public async Task CanSelectMultipleValues()
    {
        var dialog = await OpenGenderDialog();

        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.Nth(1)).ToBeVisibleAsync();

        var first = rows.Nth(0);
        var second = rows.Nth(1);

        // Select the first value.
        await first.ClickAsync();

        await Expect(first)
            .ToHaveClassAsync("selected-row");

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Select the second value.
        await second.ClickAsync();

        await Expect(first)
            .ToHaveClassAsync("selected-row");

        await Expect(second)
            .ToHaveClassAsync("selected-row");

        await Expect(first.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(second.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 2 values");

        // Deselect the first value.
        await first.ClickAsync();

        await Expect(first)
            .Not.ToHaveClassAsync("selected-row");

        await Expect(first.Locator("input[type='checkbox']"))
            .Not.ToBeCheckedAsync();

        await Expect(second)
            .ToHaveClassAsync("selected-row");

        await Expect(second.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");
    }

    [Fact]
    public async Task CanAddAllAndClearAllValues()
    {
        var dialog = await OpenGenderDialog();

        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.First).ToBeVisibleAsync();

        var valueCount = await rows.CountAsync();

        Assert.True(valueCount > 1);

        // Initially nothing is selected.
        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 0 values");

        // Select one value manually.
        await rows.First.ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Add All.
        await dialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Add All" })
            .ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync(
                $"Selected {valueCount} values");

        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(valueCount);

        await Expect(
            dialog.Locator(
                ".values-grid tbody input[type='checkbox']:checked"))
            .ToHaveCountAsync(valueCount);

        // Clear All.
        await dialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Clear All" })
            .ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 0 values");

        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(0);

        await Expect(
            dialog.Locator(
                ".values-grid tbody input[type='checkbox']:checked"))
            .ToHaveCountAsync(0);

        await Expect(dialog.Locator(".dialog-ok"))
            .ToBeDisabledAsync();
    }

    [Fact]
    public async Task SortingPreservesSelectedValues()
    {
        var dialog = await OpenGenderDialog();

        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.Nth(1)).ToBeVisibleAsync();

        // Select the first two values.
        await rows.Nth(0).ClickAsync();

        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(1);

        await rows.Nth(1).ClickAsync();

        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(2);

        // Record the selected values.
        var selectedValues = await dialog
            .Locator(
                ".values-grid tbody tr.selected-row td:nth-child(2)")
            .AllTextContentsAsync();

        Assert.Equal(2, selectedValues.Count);

        // Test each sortable column.
        foreach (var column in new[]
        {
            "Value",
            "Description",
            "Tally"
        })
        {
            var heading = dialog.GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = column,
                    Exact = true
                });

            // Sort ascending.
            await heading.ClickAsync();
            await VerifySelections();

            // Sort descending.
            await heading.ClickAsync();
            await VerifySelections();
        }

        // Verify selections remain associated with their values.
        async Task VerifySelections()
        {
            var selectedRows = dialog.Locator(
                ".values-grid tbody tr.selected-row");

            await Expect(selectedRows).ToHaveCountAsync(2);

            foreach (var value in selectedValues)
            {
                var valueCell = dialog
                    .Locator(
                        ".values-grid tbody td:nth-child(2) .truncated-text")
                    .GetByText(
                        value.Trim(),
                        new() { Exact = true });

                await Expect(valueCell).ToBeVisibleAsync();

                var row = valueCell.Locator("xpath=../..");

                await Expect(row)
                    .ToHaveClassAsync("selected-row");

                await Expect(
                    row.Locator("input[type='checkbox']"))
                    .ToBeCheckedAsync();
            }

            await Expect(dialog.Locator(".values-summary"))
                .ToContainTextAsync("Selected 2 values");
        }
    }

    [Fact]
    public async Task CancellingValuesDialogRemovesAttribute()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Drag Gender into the Designer.
        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await Expect(dialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");

        // Cancel without selecting any values.
        await dialog.GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = "Cancel",
                    Exact = true
                })
            .ClickAsync();

        // Dialog should close.
        await Expect(dialog).Not.ToBeVisibleAsync();

        // No attribute should remain in the Designer.
        await Expect(
                Page.Locator(".workspace-panel")
                    .First
                    .Locator(".attribute-box"))
            .ToHaveCountAsync(0);
    }

    // Shared setup for Values Selection tests.
    private async Task<ILocator> OpenGenderDialog()
    {
        // Open PaleyEngine and wait for Blazor.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Drag Gender onto the Designer.
        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        // Wait for the dialog.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await Expect(dialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");

        return dialog;
    }
}