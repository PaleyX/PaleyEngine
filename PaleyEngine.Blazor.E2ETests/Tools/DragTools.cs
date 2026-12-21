using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests.Tools;

public static class DragTools
{
    public static async Task DragAttributeToDesignerAsync(
        IPage page,
        string attributeName)
    {
        var designer = page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await DragAttributeAsync(
            page,
            attributeName,
            designer);
    }

    public static async Task DragAttributeAsync(
        IPage page,
        string attributeName,
        ILocator targetCanvas)
    {
        // Find the attribute in the tree.
        var attribute = page
            .Locator(".tree-drag-attribute")
            .Filter(new()
            {
                HasText = attributeName
            });

        await Assertions.Expect(attribute)
            .ToBeVisibleAsync();

        await Assertions.Expect(targetCanvas)
            .ToBeVisibleAsync();

        // Calculate drag coordinates.
        var source = await attribute.BoundingBoxAsync();
        var target = await targetCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Perform the drag.
        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }
}