using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class LogicGhostTests(AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task DragLogicBox_ShowsGhostAndPreservesOriginal()
    {
        // Open the application.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an AND box.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBox = Page.Locator(".logic-box");

        await Expect(logicBox).ToHaveCountAsync(1);

        var original = await logicBox.BoundingBoxAsync();

        Assert.NotNull(original);

        // Locate the drag handle.
        var handle = logicBox.Locator(".drag-handle");

        var bounds = await handle.BoundingBoxAsync();

        Assert.NotNull(bounds);

        var startX = bounds.X + bounds.Width / 2;
        var startY = bounds.Y + bounds.Height / 2;

        // Begin dragging.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        // Move the pointer without releasing it.
        await Page.Mouse.MoveAsync(
            startX + 100,
            startY + 80,
            new() { Steps = 10 });

        // The ghost should now be visible.
        var ghost = Page.Locator(".logic-ghost");

        await Expect(ghost).ToBeVisibleAsync();

        await Expect(
            ghost.Locator(".logic-ghost-title"))
            .ToHaveTextAsync("AND");

        // The original logic box must remain stationary.
        var duringDrag = await logicBox.BoundingBoxAsync();

        Assert.NotNull(duringDrag);

        Assert.Equal(original.X, duringDrag.X);
        Assert.Equal(original.Y, duringDrag.Y);

        // Complete the drag.
        await Page.Mouse.UpAsync();

        // The ghost must disappear.
        await Expect(ghost).ToHaveCountAsync(0);

        // The original logic box must still exist.
        await Expect(logicBox).ToHaveCountAsync(1);
    }
}