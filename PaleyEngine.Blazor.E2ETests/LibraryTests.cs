using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class LibraryTests(AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task SavingLibraryAddsItToExplorer()
    {
        // Open PaleyEngine and wait until Blazor is interactive.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Open the Save Library dialog.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Save Library" })
            .ClickAsync();

        var dialog = Page.Locator(".library-dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        // Use a unique name to avoid collisions with other tests.
        var libraryName =
            $"E2E Library {Guid.NewGuid():N}";

        // Enter the Library name and notes.
        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.Locator("#library-notes")
            .FillAsync("Created by Playwright");

        // Save the Library.
        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        // The dialog should close after a successful save.
        await Expect(dialog).Not.ToBeVisibleAsync();

        // Switch to the Libraries tab in Explorer.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        // The saved Library should appear in the list.
        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DraggingLibraryAddsReferenceToDesigner()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create a uniquely named Library.
        var libraryName =
            $"Drag Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Save Library" })
            .ClickAsync();

        var dialog = Page.Locator(".library-dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Switch to Library Explorer.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        // Drag the saved Library onto the Designer.
        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        // Verify that a Library reference appears.
        var libraryBox = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        await Expect(libraryBox.Locator(".library-name"))
            .ToHaveTextAsync(libraryName);

        // Libraries don't require a Values Selection dialog.
        await Expect(Page.Locator(".dialog-window"))
            .ToHaveCountAsync(0);
    }

    [Fact]
    public async Task DeletingLibraryReferencePreservesSavedLibrary()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create a uniquely named Library.
        var libraryName =
            $"Delete Reference Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Save Library" })
            .ClickAsync();

        var dialog = Page.Locator(".library-dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Switch to Library Explorer.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var explorerLibrary = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(explorerLibrary).ToBeVisibleAsync();

        // Drag the Library onto the Designer.
        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        var libraryBox = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        // Delete the reference from the Designer.
        await libraryBox.Locator(".library-close")
            .ClickAsync();

        // The Designer reference should disappear.
        await Expect(libraryBox).ToHaveCountAsync(0);

        // The saved Library must still exist in Explorer.
        await Expect(explorerLibrary).ToBeVisibleAsync();
    }

    [Fact]
    public async Task LibraryReferenceCanMoveBetweenNestedCanvases()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create a uniquely named Library.
        var libraryName =
            $"Nested Library {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Save Library" })
            .ClickAsync();

        var dialog = Page.Locator(".library-dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Switch to Library Explorer.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        // Drag the Library onto the root Designer canvas.
        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        var rootCanvas = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".query-canvas")
            .First;

        var libraryBox = rootCanvas.Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        // Create an AND Logic Box.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBox = Page.Locator(".logic-box");

        await Expect(logicBox).ToHaveCountAsync(1);

        // Locate the nested canvas inside the AND box.
        var nestedCanvas = logicBox.Locator(".query-canvas");

        await Expect(nestedCanvas).ToBeVisibleAsync();

        // Move the Library into the AND canvas.
        await DragTools.DragLeafAsync(
            Page,
            libraryBox,
            nestedCanvas);

        await Expect(nestedCanvas.Locator(".library-box"))
            .ToHaveCountAsync(1);

        // Move the same Library back to the root canvas.
        var nestedLibrary =
            nestedCanvas.Locator(".library-box");

        await DragTools.DragLeafAsync(
            Page,
            nestedLibrary,
            rootCanvas);

        // The Library should now be a direct child of root.
        await Expect(
            rootCanvas.Locator(
                ":scope > .library-box"))
            .ToHaveCountAsync(1);

        // The nested canvas should be empty again.
        await Expect(
            nestedCanvas.Locator(".library-box"))
            .ToHaveCountAsync(0);

        // The reference still displays the correct Library name.
        await Expect(
            rootCanvas.Locator(
                ":scope > .library-box .library-name"))
            .ToHaveTextAsync(libraryName);
    }

    [Fact]
    public async Task LibraryCannotBeDroppedOntoProfiles()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create a uniquely named Library.
        var libraryName =
            $"Invalid Drop {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Save Library" })
            .ClickAsync();

        var dialog = Page.Locator(".library-dialog-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Switch Explorer to Libraries.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();

        // Switch the workspace to Profiles.
        await Page.Locator(".workspace-tabs")
            .GetByRole(
                AriaRole.Button,
                new() { Name = "Profiles", Exact = true })
            .ClickAsync();

        // Locate the Profiles workspace.
        var profilesCanvas = Page
            .Locator(".workspace-panel")
            .Nth(1);

        await Expect(profilesCanvas).ToBeVisibleAsync();

        var source = await library.BoundingBoxAsync();
        var target = await profilesCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Begin dragging the Library.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        // The Library should indicate that dropping is prohibited.
        await Expect(library)
            .ToHaveClassAsync(
                new System.Text.RegularExpressions.Regex(
                    @"\bno-drop\b"));

        // Release the Library over Profiles.
        await Page.Mouse.UpAsync();

        // The invalid drop must not create a Profile group.
        await Expect(
            profilesCanvas.Locator(".profile-group"))
            .ToHaveCountAsync(0);

        // No Library node should have been added to the Designer.
        await Expect(
            Page.Locator(".workspace-panel")
                .First
                .Locator(".library-box"))
            .ToHaveCountAsync(0);

        // The Explorer Library remains available.
        await Expect(library).ToBeVisibleAsync();
    }
}