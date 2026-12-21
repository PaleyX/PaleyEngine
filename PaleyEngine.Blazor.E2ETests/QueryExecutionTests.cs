using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class QueryExecutionTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task RootCanvasCombinesAttributesWithAnd()
    {
        // Open PaleyEngine and wait for Blazor interactivity.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // -------------------------------------------------
        // Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "Female");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Age = 20 OR 21
        // -------------------------------------------------

        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Age");

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "20");
        await SelectValue(dialog, "21");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute query
        // -------------------------------------------------

        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Run", Exact = true })
            .ClickAsync();

        // -------------------------------------------------
        // Verify selection count
        // -------------------------------------------------

        var selectionMetric = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Selection" })
            });

        await Expect(
            selectionMetric.Locator(".status-value"))
            .ToHaveTextAsync("11,821");
    }

    [Fact]
    public async Task AndLogicBoxCombinesAttributes()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an AND logic box.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "And", Exact = true })
            .ClickAsync();

        // Locate the AND box.
        var andBox = Page.Locator(".logic-box");

        await Expect(andBox).ToHaveCountAsync(1);

        // Find its nested canvas.
        var andCanvas = andBox.Locator(".query-canvas");

        await Expect(andCanvas).ToBeVisibleAsync();

        // -------------------------------------------------
        // Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Gender",
            andCanvas);

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "Female");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Age = 20 OR 21
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Age",
            andCanvas);

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "20");
        await SelectValue(dialog, "21");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute query
        // -------------------------------------------------

        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Run", Exact = true })
            .ClickAsync();

        // -------------------------------------------------
        // Verify selection count
        // -------------------------------------------------

        var selectionMetric = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Selection" })
            });

        await Expect(
            selectionMetric.Locator(".status-value"))
            .ToHaveTextAsync("11,821");
    }

    [Fact]
    public async Task OrLogicBoxCombinesAttributes()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an OR logic box.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Or", Exact = true })
            .ClickAsync();

        // Locate the OR box.
        var orBox = Page.Locator(".logic-box");

        await Expect(orBox).ToHaveCountAsync(1);

        // Find its nested canvas.
        var orCanvas = orBox.Locator(".query-canvas");

        await Expect(orCanvas).ToBeVisibleAsync();

        // -------------------------------------------------
        // Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Gender",
            orCanvas);

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "Female");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Age = 20 OR 21
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Age",
            orCanvas);

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "20");
        await SelectValue(dialog, "21");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute query
        // -------------------------------------------------

        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Run", Exact = true })
            .ClickAsync();

        // -------------------------------------------------
        // Verify selection count
        // -------------------------------------------------

        var selectionMetric = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Selection" })
            });

        await Expect(
            selectionMetric.Locator(".status-value"))
            .ToHaveTextAsync("511,235");
    }

    [Fact]
    public async Task NotLogicBoxCombinesAttributes()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create a NOT logic box.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Not", Exact = true })
            .ClickAsync();

        // Locate the NOT box.
        var notBox = Page.Locator(".logic-box");

        await Expect(notBox).ToHaveCountAsync(1);

        // Find its nested canvas.
        var notCanvas = notBox.Locator(".query-canvas");

        await Expect(notCanvas).ToBeVisibleAsync();

        // -------------------------------------------------
        // Gender = Female
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Gender",
            notCanvas);

        var dialog = Page.Locator(".dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "Female");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Age = 20 OR 21
        // -------------------------------------------------

        await DragTools.DragAttributeAsync(
            Page,
            "Age",
            notCanvas);

        await Expect(dialog).ToBeVisibleAsync();

        await SelectValue(dialog, "20");
        await SelectValue(dialog, "21");

        await dialog.Locator(".dialog-ok").ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // -------------------------------------------------
        // Execute query
        // -------------------------------------------------

        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Run", Exact = true })
            .ClickAsync();

        // -------------------------------------------------
        // Verify selection count
        // -------------------------------------------------

        var selectionMetric = Page
            .Locator(".status-metric")
            .Filter(new()
            {
                Has = Page.Locator(
                    ".status-label",
                    new() { HasText = "Selection" })
            });

        await Expect(
            selectionMetric.Locator(".status-value"))
            .ToHaveTextAsync("488,772");
    }

    // Select a value by its exact Value-column text.
    private async Task SelectValue(
        ILocator dialog,
        string value)
    {
        var valueCell = dialog
            .Locator(
                ".values-grid tbody td:nth-child(2) .truncated-text")
            .GetByText(
                value,
                new() { Exact = true });

        await Expect(valueCell).ToBeVisibleAsync();

        // Click the containing row.
        var row = valueCell.Locator("xpath=../..");

        await row.ClickAsync();

        // Verify selection completed.
        await Expect(row)
            .ToHaveClassAsync("selected-row");

        await Expect(
            row.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();
    }
}