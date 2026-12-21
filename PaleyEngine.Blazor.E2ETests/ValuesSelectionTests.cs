using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class ValuesSelectionTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task DraggingAttributeOpensValuesDialog()
    {
        // Open PaleyEngine.
        await Page.GotoAsync(fixture.UiUrl);

        // Wait until Blazor is interactive.
        await Expect(Page.Locator(".home-page"))
            .ToHaveAttributeAsync("data-interactive", "true");

        await Page.PauseAsync();

        // Find Gender in the Attribute Tree.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = "Gender"
            });

        await Expect(attribute).ToBeVisibleAsync();

        // Find the root Designer canvas.
        var designer = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Expect(designer).ToBeVisibleAsync();

        // Get source and destination coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Begin dragging.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        // Move to the Designer canvas.
        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        // Release the mouse.
        await Page.Mouse.UpAsync();

        // Verify the Values Selection dialog opens.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Verify the dialog title.
        await Expect(
                dialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");
    }

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            ViewportSize = new()
            {
                Width = 1440,
                Height = 900
            }
        };
    }

    [Fact]
    public async Task CanSelectAndDeselectValueRow()
    {
        // Open PaleyEngine.
        await Page.GotoAsync(fixture.UiUrl);

        // Wait until Blazor is interactive.
        await Expect(Page.Locator(".home-page"))
            .ToHaveAttributeAsync("data-interactive", "true");

        // Find Gender in the Attribute Tree.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = "Gender"
            });

        await Expect(attribute).ToBeVisibleAsync();

        // Find the root Designer canvas.
        var designer = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Expect(designer).ToBeVisibleAsync();

        // Get drag coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag Gender onto the Designer.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await Page.Mouse.UpAsync();

        // Wait for the Values Selection dialog.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await Expect(dialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");

        // Wait until the values grid has loaded.
        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.First).ToBeVisibleAsync();

        // Select the first row.
        var row = rows.First;

        await row.ClickAsync();

        // Verify selection.
        await Expect(row)
            .ToHaveClassAsync("selected-row");

        await Expect(row.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Deselect the same row.
        await row.ClickAsync();

        // Verify deselection.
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
        // Open PaleyEngine.
        await Page.GotoAsync(fixture.UiUrl);

        // Wait until Blazor is interactive.
        await Expect(Page.Locator(".home-page"))
            .ToHaveAttributeAsync("data-interactive", "true");

        // Find Gender in the Attribute Tree.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = "Gender"
            });

        await Expect(attribute).ToBeVisibleAsync();

        // Find the root Designer canvas.
        var designer = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Expect(designer).ToBeVisibleAsync();

        // Calculate drag coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag Gender onto the Designer.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await Page.Mouse.UpAsync();

        // Wait for the Values Selection dialog.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Locate the first two rows.
        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.Nth(1)).ToBeVisibleAsync();

        var first = rows.Nth(0);
        var second = rows.Nth(1);

        // Select the first value.
        await first.ClickAsync();

        await Expect(first).ToHaveClassAsync("selected-row");

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Select the second value.
        await second.ClickAsync();

        // Both values should remain selected.
        await Expect(first).ToHaveClassAsync("selected-row");
        await Expect(second).ToHaveClassAsync("selected-row");

        await Expect(first.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(second.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 2 values");

        // Deselect the first value.
        await first.ClickAsync();

        // First value should be deselected.
        await Expect(first)
            .Not.ToHaveClassAsync("selected-row");

        await Expect(first.Locator("input[type='checkbox']"))
            .Not.ToBeCheckedAsync();

        // Second value should remain selected.
        await Expect(second).ToHaveClassAsync("selected-row");

        await Expect(second.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");
    }

    [Fact]
    public async Task CanAddAllAndClearAllValues()
    {
        // Open PaleyEngine.
        await Page.GotoAsync(fixture.UiUrl);

        // Wait until Blazor is interactive.
        await Expect(Page.Locator(".home-page"))
            .ToHaveAttributeAsync("data-interactive", "true");

        // Find Gender in the Attribute Tree.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = "Gender"
            });

        await Expect(attribute).ToBeVisibleAsync();

        // Find the root Designer canvas.
        var designer = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Expect(designer).ToBeVisibleAsync();

        // Calculate drag coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag Gender onto the Designer.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await Page.Mouse.UpAsync();

        // Wait for the Values Selection dialog.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Wait until values have loaded.
        var rows = dialog.Locator(".values-grid tbody tr");

        await Expect(rows.First).ToBeVisibleAsync();

        var valueCount = await rows.CountAsync();

        Assert.True(valueCount > 1);

        // Initially, nothing should be selected.
        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 0 values");

        // Select one value manually.
        await rows.First.ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        // Add All should select every value.
        await dialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Add All" })
            .ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync(
                $"Selected {valueCount} values");

        // Every row should be selected.
        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(valueCount);

        // Every checkbox should be checked.
        await Expect(
            dialog.Locator(
                ".values-grid tbody input[type='checkbox']:checked"))
            .ToHaveCountAsync(valueCount);

        // Clear All should deselect everything.
        await dialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Clear All" })
            .ClickAsync();

        await Expect(dialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 0 values");

        // No rows should remain selected.
        await Expect(
            dialog.Locator(".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(0);

        // No checkboxes should remain checked.
        await Expect(
            dialog.Locator(
                ".values-grid tbody input[type='checkbox']:checked"))
            .ToHaveCountAsync(0);

        // OK must be disabled when nothing is selected.
        await Expect(dialog.Locator(".dialog-ok"))
            .ToBeDisabledAsync();
    }

    [Fact]
    public async Task SortingPreservesSelectedValues()
    {
        // Open PaleyEngine.
        await Page.GotoAsync(fixture.UiUrl);

        // Wait until Blazor is interactive.
        await Expect(Page.Locator(".home-page"))
            .ToHaveAttributeAsync("data-interactive", "true");

        // Find Gender in the Attribute Tree.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = "Gender"
            });

        await Expect(attribute).ToBeVisibleAsync();

        // Find the root Designer canvas.
        var designer = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Expect(designer).ToBeVisibleAsync();

        // Calculate drag coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag Gender onto the Designer.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await Page.Mouse.UpAsync();

        // Wait for the Values Selection dialog.
        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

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

        // Test sorting by Value, Description and Tally.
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
                // Find the exact value in the Value column.
                var valueCell = dialog
                    .Locator(
                        ".values-grid tbody td:nth-child(2) .truncated-text")
                    .GetByText(
                        value.Trim(),
                        new() { Exact = true });

                await Expect(valueCell).ToBeVisibleAsync();

                // Locate the containing table row.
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

}