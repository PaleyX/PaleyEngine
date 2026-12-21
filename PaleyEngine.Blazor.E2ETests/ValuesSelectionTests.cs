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
}