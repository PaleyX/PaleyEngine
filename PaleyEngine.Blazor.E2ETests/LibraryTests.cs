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
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library" })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        var libraryName =
            $"E2E Library {Guid.NewGuid():N}";

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.Locator("#library-notes")
            .FillAsync("Created by Playwright");

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DraggingLibraryAddsReferenceToDesigner()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var libraryName =
            $"Drag Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library" })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        var libraryBox = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        await Expect(libraryBox.Locator(".library-name"))
            .ToHaveTextAsync(libraryName);

        await Expect(Page.Locator(".dialog-window"))
            .ToHaveCountAsync(0);
    }

    [Fact]
    public async Task DeletingLibraryReferencePreservesSavedLibrary()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var libraryName =
            $"Delete Reference Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library" })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var explorerLibrary = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(explorerLibrary).ToBeVisibleAsync();

        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        var libraryBox = Page
            .Locator(".workspace-panel")
            .First
            .Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        await libraryBox.Locator(".library-close")
            .ClickAsync();

        await Expect(libraryBox).ToHaveCountAsync(0);

        await Expect(explorerLibrary).ToBeVisibleAsync();
    }

    [Fact]
    public async Task LibraryReferenceCanMoveBetweenNestedCanvases()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        var libraryName =
            $"Nested Library {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library" })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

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

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBox = Page.Locator(".logic-box");

        await Expect(logicBox).ToHaveCountAsync(1);

        var nestedCanvas = logicBox.Locator(".query-canvas");

        await Expect(nestedCanvas).ToBeVisibleAsync();

        await DragTools.DragLeafAsync(
            Page,
            libraryBox,
            nestedCanvas);

        await Expect(nestedCanvas.Locator(".library-box"))
            .ToHaveCountAsync(1);

        var nestedLibrary =
            nestedCanvas.Locator(".library-box");

        await DragTools.DragLeafAsync(
            Page,
            nestedLibrary,
            rootCanvas);

        await Expect(
            rootCanvas.Locator(":scope > .library-box"))
            .ToHaveCountAsync(1);

        await Expect(
            nestedCanvas.Locator(".library-box"))
            .ToHaveCountAsync(0);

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

        var libraryName =
            $"Invalid Drop {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library" })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();

        await Page.Locator(".workspace-tabs")
            .GetByRole(
                AriaRole.Button,
                new() { Name = "Profiles", Exact = true })
            .ClickAsync();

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

        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        await Expect(library)
            .ToHaveClassAsync(
                new System.Text.RegularExpressions.Regex(
                    @"\bno-drop\b"));

        await Page.Mouse.UpAsync();

        await Expect(
            profilesCanvas.Locator(".profile-group"))
            .ToHaveCountAsync(0);

        await Expect(
            Page.Locator(".workspace-panel")
                .First
                .Locator(".library-box"))
            .ToHaveCountAsync(0);

        await Expect(library).ToBeVisibleAsync();
    }

    /// <summary>
    /// Verifies that a saved Library reconstructs its original
    /// Designer logic, replacing any subsequent changes.
    /// </summary>
    [Fact]
    public async Task SavedLibrary_CanReplaceDesigner()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an AND box.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBoxes = Page.Locator(".logic-box");

        await Expect(logicBoxes).ToHaveCountAsync(1);

        // Save the AND box as a Library.
        var libraryName =
            $"Replace Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library", Exact = true })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Modify the Designer by adding an OR box.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Or", Exact = true })
            .ClickAsync();

        await Expect(logicBoxes).ToHaveCountAsync(2);

        // Find the saved Library.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();

        // Open the context menu.
        await library.ClickAsync(
            new() { Button = MouseButton.Right });

        var menu = Page.GetByRole(
            AriaRole.Menu,
            new() { Name = "Designer context menu" });

        await Expect(menu).ToBeVisibleAsync();

        // Replace Designer contents.
        await menu.GetByRole(
                AriaRole.Menuitem,
                new() { Name = "Replace Designer" })
            .ClickAsync();

        // Only the reconstructed AND box should remain.
        await Expect(logicBoxes).ToHaveCountAsync(1);

        await Expect(
            logicBoxes.First.Locator(".logic-title-text"))
            .ToHaveTextAsync("AND");

        // Verify the activity log.
        await Expect(
            Page.Locator(".activity-entry")
                .Filter(new() { HasText = libraryName }))
            .ToContainTextAsync(
                "replaced the Designer contents");
    }

    /// <summary>
    /// Verifies that adding saved Library logic preserves existing
    /// Designer contents and creates independently editable nodes.
    /// </summary>
    [Fact]
    public async Task SavedLibrary_CanAddToDesigner()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an AND box to save as a Library.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBoxes = Page.Locator(".logic-box");

        await Expect(logicBoxes).ToHaveCountAsync(1);

        // Save the current Designer logic.
        var libraryName =
            $"Add Test {Guid.NewGuid():N}";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library", Exact = true })
            .ClickAsync();

        var dialog = Page.Locator(".dialog-form-window");

        await Expect(dialog).ToBeVisibleAsync();

        await dialog.Locator("#library-name")
            .FillAsync(libraryName);

        await dialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(dialog).Not.ToBeVisibleAsync();

        // Remove the original AND box.
        await logicBoxes.First
            .Locator(".logic-title > .close-button")
            .ClickAsync();

        await Expect(logicBoxes).ToHaveCountAsync(0);

        // Create an OR box as existing Designer logic.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Or", Exact = true })
            .ClickAsync();

        // Move the existing OR box away from the saved AND position.
        // This prevents overlapping nodes from intercepting clicks.
        await logicBoxes.First.EvaluateAsync(
            """
            element => {
                element.style.left = '650px';
                element.style.top = '50px';
            }
            """);

        await Expect(logicBoxes).ToHaveCountAsync(1);

        await Expect(
            logicBoxes.First.Locator(".logic-title-text"))
            .ToHaveTextAsync("OR");

        // Locate the saved Library.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();

        // Open the Library context menu.
        await library.ClickAsync(
            new() { Button = MouseButton.Right });

        var menu = Page.GetByRole(
            AriaRole.Menu,
            new() { Name = "Designer context menu" });

        await Expect(menu).ToBeVisibleAsync();

        // Add the saved Library logic.
        await menu.GetByRole(
                AriaRole.Menuitem,
                new() { Name = "Add to Designer" })
            .ClickAsync();

        // Both the original OR and reconstructed AND must exist.
        await Expect(logicBoxes).ToHaveCountAsync(2);

        var reconstructedAnd = logicBoxes.Filter(
            new()
            {
                Has = Page.Locator(
                ".logic-title-text:text-is('AND')")
            });

        var existingOr = logicBoxes.Filter(
            new()
            {
                Has = Page.Locator(
                ".logic-title-text:text-is('OR')")
            });

        await Expect(reconstructedAnd).ToHaveCountAsync(1);
        await Expect(existingOr).ToHaveCountAsync(1);

        // Delete the reconstructed AND box.
        await reconstructedAnd
            .Locator(".logic-title > .close-button")
            .ClickAsync();

        // The existing OR box must remain untouched.
        await Expect(logicBoxes).ToHaveCountAsync(1);

        await Expect(
            logicBoxes.First.Locator(".logic-title-text"))
            .ToHaveTextAsync("OR");

        // Verify successful reconstruction was logged.
        await Expect(
            Page.Locator(".activity-entry")
                .Filter(new() { HasText = libraryName }))
            .ToContainTextAsync(
                "was added to the Designer");
    }

    /// <summary>
    /// Verifies that a saved Library's information can be viewed
    /// without modifying the Library or Designer.
    /// </summary>
    [Fact]
    public async Task SavedLibrary_CanViewInformation()
    {
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Create an AND box so we can verify that the
        // Designer remains unchanged.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "And", Exact = true })
            .ClickAsync();

        var logicBoxes = Page.Locator(".logic-box");

        await Expect(logicBoxes).ToHaveCountAsync(1);

        // Save the Designer as a Library.
        var libraryName =
            $"Information Test {Guid.NewGuid():N}";

        const string libraryNotes =
            "Library information E2E test";

        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Library", Exact = true })
            .ClickAsync();

        var saveDialog = Page.Locator(".dialog-form-window");

        await Expect(saveDialog).ToBeVisibleAsync();

        await saveDialog.Locator("#library-name")
            .FillAsync(libraryName);

        await saveDialog.Locator("#library-notes")
            .FillAsync(libraryNotes);

        await saveDialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(saveDialog).Not.ToBeVisibleAsync();

        // Locate the saved Library in Explorer.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var library = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(library).ToBeVisibleAsync();

        // Open its context menu.
        await library.ClickAsync(
            new() { Button = MouseButton.Right });

        var menu = Page.GetByRole(
            AriaRole.Menu,
            new() { Name = "Designer context menu" });

        await Expect(menu).ToBeVisibleAsync();

        // Open the information dialog.
        await menu.GetByRole(
                AriaRole.Menuitem,
                new() { Name = "View Information..." })
            .ClickAsync();

        var infoDialog = Page.GetByRole(
            AriaRole.Dialog,
            new() { Name = "Library Information" });

        await Expect(infoDialog).ToBeVisibleAsync();

        // Verify the saved metadata.
        await Expect(infoDialog)
            .ToContainTextAsync(libraryName);

        await Expect(infoDialog)
            .ToContainTextAsync(libraryNotes);

        await Expect(infoDialog)
            .ToContainTextAsync("Created By");

        await Expect(infoDialog)
            .ToContainTextAsync("Modified By");

        // Libraries do not have a selection count.
        await Expect(infoDialog)
            .Not.ToContainTextAsync("Selection Count");

        // The information dialog must be read-only.
        await Expect(infoDialog.Locator("input"))
            .ToHaveCountAsync(0);

        await Expect(infoDialog.Locator("textarea"))
            .ToHaveCountAsync(0);

        await Expect(infoDialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Save", Exact = true }))
            .ToHaveCountAsync(0);

        // Close the information dialog.
        await infoDialog.GetByRole(
                AriaRole.Button,
                new() { Name = "Close", Exact = true })
            .ClickAsync();

        await Expect(infoDialog).Not.ToBeVisibleAsync();

        // Viewing information must not modify the Designer.
        await Expect(logicBoxes).ToHaveCountAsync(1);

        await Expect(
            logicBoxes.First.Locator(".logic-title-text"))
            .ToHaveTextAsync("AND");

        // The saved Library must still exist.
        await Expect(library).ToBeVisibleAsync();
    }
}