using Microsoft.Playwright;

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

    public static async Task DragLogicBoxAsync(
        IPage page,
        ILocator logicBox,
        ILocator targetCanvas)
    {
        // Find the logic box's drag handle.
        var handle = logicBox.Locator(".drag-handle");

        await Assertions.Expect(handle)
            .ToBeVisibleAsync();

        await Assertions.Expect(targetCanvas)
            .ToBeVisibleAsync();

        // Calculate source and destination coordinates.
        var source = await handle.BoundingBoxAsync();
        var target = await targetCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag the logic box into the target canvas.
        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }

    /// <summary>
    /// Drags a saved Library from the Library Explorer
    /// onto the root Designer canvas.
    /// </summary>
    public static async Task DragLibraryToDesignerAsync(
        IPage page,
        string libraryName)
    {
        var library = page
            .Locator(".tree-drag-library")
            .Filter(new()
            {
                HasText = libraryName
            });

        var designer = page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas");

        await Assertions.Expect(library)
            .ToBeVisibleAsync();

        await Assertions.Expect(designer)
            .ToBeVisibleAsync();

        var source = await library.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }

    /// <summary>
    /// Drags an existing Designer leaf into another canvas.
    /// Supports both Attribute and Library nodes.
    /// </summary>
    public static async Task DragLeafAsync(
        IPage page,
        ILocator leaf,
        ILocator targetCanvas)
    {
        await Assertions.Expect(leaf)
            .ToBeVisibleAsync();

        await Assertions.Expect(targetCanvas)
            .ToBeVisibleAsync();

        var source = await leaf.BoundingBoxAsync();
        var target = await targetCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }

    /// <summary>
    /// Drags a saved Snapshot from the Snapshot Explorer
    /// onto the root Designer canvas.
    /// </summary>
    public static async Task DragSnapshotToDesignerAsync(
        IPage page,
        string snapshotName)
    {
        var snapshot = page
            .Locator(".tree-drag-snapshot")
            .Filter(new()
            {
                HasText = snapshotName
            });

        var designer = page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas")
            .First;

        await Assertions.Expect(snapshot)
            .ToBeVisibleAsync();

        await Assertions.Expect(designer)
            .ToBeVisibleAsync();

        var source = await snapshot.BoundingBoxAsync();
        var target = await designer.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }

    /// <summary>
    /// Drags a saved Snapshot from Explorer into a specified
    /// Designer canvas, including nested logic canvases.
    /// </summary>
    public static async Task DragSnapshotAsync(
        IPage page,
        string snapshotName,
        ILocator targetCanvas)
    {
        var snapshot = page
            .Locator(".tree-drag-snapshot")
            .Filter(new()
            {
                HasText = snapshotName
            });

        await Assertions.Expect(snapshot)
            .ToBeVisibleAsync();

        await Assertions.Expect(targetCanvas)
            .ToBeVisibleAsync();

        var source = await snapshot.BoundingBoxAsync();
        var target = await targetCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        await page.Mouse.MoveAsync(startX, startY);
        await page.Mouse.DownAsync();

        await page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await page.Mouse.UpAsync();
    }
}