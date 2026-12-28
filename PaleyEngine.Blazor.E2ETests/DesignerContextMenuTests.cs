using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class DesignerContextMenuTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task RightClickAttributeOpensContextMenu()
    {
        var attribute = await AddGenderAttribute();

        await OpenContextMenu(attribute);

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Edit Values..." }))
            .ToBeVisibleAsync();

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Remove" }))
            .ToBeVisibleAsync();
    }

    [Fact]
    public async Task EscapeDismissesContextMenu()
    {
        await AddGenderAttribute();
        await OpenContextMenu(GenderAttribute);

        await Page.Keyboard.PressAsync("Escape");

        await Expect(ContextMenu).Not.ToBeVisibleAsync();
        await Expect(GenderAttribute).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task ClickingOutsideDismissesContextMenu()
    {
        await AddGenderAttribute();
        await OpenContextMenu(GenderAttribute);

        await Page.Locator(".designer-context-menu-overlay")
            .ClickAsync(new()
            {
                Position = new() { X = 5, Y = 5 }
            });

        await Expect(ContextMenu).Not.ToBeVisibleAsync();
        await Expect(GenderAttribute).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task RemoveDeletesAttribute()
    {
        await AddGenderAttribute();
        await OpenContextMenu(GenderAttribute);

        await SelectMenuItem("Remove");

        await Expect(ContextMenu).Not.ToBeVisibleAsync();
        await Expect(GenderAttribute).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task EditValuesRestoresExistingSelection()
    {
        await AddGenderAttribute();
        await OpenExistingValuesDialog();

        await Expect(ValuesDialog.Locator(
            ".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(1);

        await Expect(ValuesDialog.Locator(
            ".values-grid tbody input[type='checkbox']:checked"))
            .ToHaveCountAsync(1);

        await Expect(ValuesDialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");
    }

    [Fact]
    public async Task CancellingEditPreservesExistingSelection()
    {
        await AddGenderAttribute();
        await OpenExistingValuesDialog();

        await ValuesDialog.Locator(
            ".values-grid tbody input[type='checkbox']:not(:checked)")
            .First
            .CheckAsync();

        await Expect(ValuesDialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 2 values");

        await ValuesDialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Cancel", Exact = true })
            .ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();
        await Expect(GenderAttribute).ToHaveCountAsync(1);

        await OpenExistingValuesDialog();

        await Expect(ValuesDialog.Locator(
            ".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(1);

        await Expect(ValuesDialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");
    }

    [Fact]
    public async Task SavingEditUpdatesSelectedValues()
    {
        await AddGenderAttribute();
        await OpenExistingValuesDialog();

        await ValuesDialog.Locator(
            ".values-grid tbody input[type='checkbox']:not(:checked)")
            .First
            .CheckAsync();

        await Expect(ValuesDialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 2 values");

        await ValuesDialog.Locator(".dialog-ok").ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();

        await Expect(GenderAttribute.Locator(".attribute-values"))
            .ToContainTextAsync("2 values");

        await OpenExistingValuesDialog();

        await Expect(ValuesDialog.Locator(
            ".values-grid tbody tr.selected-row"))
            .ToHaveCountAsync(2);
    }

    // ---------------------------------------------------------
    // Nested Attribute
    // ---------------------------------------------------------

    [Fact]
    public async Task NestedAttributeContextMenuEditsExistingValues()
    {
        await OpenPaleyEngine();

        // Create an AND box.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "And", Exact = true })
            .ClickAsync();

        var andBox = Page.Locator(".logic-box");

        await Expect(andBox).ToHaveCountAsync(1);

        var andCanvas = andBox.Locator(".query-canvas");

        await Expect(andCanvas).ToBeVisibleAsync();

        // Add Gender inside the AND box.
        await DragTools.DragAttributeAsync(
            Page,
            "Gender",
            andCanvas);

        await Expect(ValuesDialog).ToBeVisibleAsync();

        await SelectValue("Female");

        await ValuesDialog.Locator(".dialog-ok").ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();

        var attribute = andCanvas.Locator(".attribute-box");

        await Expect(attribute).ToHaveCountAsync(1);

        // Open the nested Attribute's context menu.
        await OpenContextMenu(attribute);

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Edit Values..." }))
            .ToBeVisibleAsync();

        await SelectMenuItem("Edit Values...");

        await Expect(ValuesDialog).ToBeVisibleAsync();

        // Female must still be selected.
        var femaleRow = FindValueRow("Female");

        await Expect(femaleRow).ToHaveClassAsync("selected-row");

        await Expect(femaleRow.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();

        // Cancel the edit.
        await ValuesDialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Cancel", Exact = true })
            .ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();

        // The nested Attribute must remain.
        await Expect(andCanvas.Locator(".attribute-box"))
            .ToHaveCountAsync(1);

        // Its original query must still execute correctly.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("499,372");
    }

    // ---------------------------------------------------------
    // Library
    // ---------------------------------------------------------

    [Fact]
    public async Task LibraryContextMenuRemovesReferenceButPreservesLibrary()
    {
        await OpenPaleyEngine();

        var libraryName =
            $"Context Menu Library {Guid.NewGuid():N}";

        // Save a uniquely named Library.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Library", Exact = true })
            .ClickAsync();

        var saveDialog = Page.Locator(".dialog-form-window");

        await Expect(saveDialog).ToBeVisibleAsync();

        await saveDialog.Locator("#library-name")
            .FillAsync(libraryName);

        await saveDialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(saveDialog).Not.ToBeVisibleAsync();

        // Open Library Explorer.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Libraries", Exact = true })
            .ClickAsync();

        var explorerLibrary = Page
            .Locator(".tree-drag-library")
            .Filter(new() { HasText = libraryName });

        await Expect(explorerLibrary).ToBeVisibleAsync();

        // Add a Library reference to the Designer.
        await DragTools.DragLibraryToDesignerAsync(
            Page,
            libraryName);

        var libraryBox = Designer.Locator(".library-box");

        await Expect(libraryBox).ToHaveCountAsync(1);

        await Expect(libraryBox.Locator(".library-name"))
            .ToHaveTextAsync(libraryName);

        // Open its context menu.
        await OpenContextMenu(libraryBox);

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Remove" }))
            .ToBeVisibleAsync();

        // Libraries must not offer Attribute editing.
        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Edit Values..." }))
            .ToHaveCountAsync(0);

        // Remove the Designer reference.
        await SelectMenuItem("Remove");

        await Expect(libraryBox).ToHaveCountAsync(0);

        // The saved Library must still exist.
        await Expect(explorerLibrary).ToBeVisibleAsync();
    }

    // ---------------------------------------------------------
    // Snapshot
    // ---------------------------------------------------------

    [Fact]
    public async Task SnapshotContextMenuRemovesReferenceButPreservesSnapshot()
    {
        await OpenPaleyEngine();

        // Create Gender = Female.
        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        await Expect(ValuesDialog).ToBeVisibleAsync();

        await SelectValue("Female");

        await ValuesDialog.Locator(".dialog-ok").ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();

        // Execute the query before saving its result.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("499,372");

        var snapshotName =
            $"Context Menu Snapshot {Guid.NewGuid():N}";

        // Save the Snapshot.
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
            .FillAsync("Context menu E2E test");

        await saveDialog.GetByRole(
            AriaRole.Button,
            new() { Name = "Save", Exact = true })
            .ClickAsync();

        await Expect(saveDialog).Not.ToBeVisibleAsync();

        // Remove the original Attribute.
        await GenderAttribute.Locator(".attribute-close")
            .ClickAsync();

        await Expect(GenderAttribute).ToHaveCountAsync(0);

        // Open Snapshot Explorer.
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Snapshots", Exact = true })
            .ClickAsync();

        var explorerSnapshot = Page
            .Locator(".tree-drag-snapshot")
            .Filter(new() { HasText = snapshotName });

        await Expect(explorerSnapshot).ToBeVisibleAsync();

        // Add the Snapshot reference.
        await DragTools.DragSnapshotToDesignerAsync(
            Page,
            snapshotName);

        var snapshotBox = Designer.Locator(".snapshot-box");

        await Expect(snapshotBox).ToHaveCountAsync(1);

        await Expect(snapshotBox.Locator(".snapshot-name"))
            .ToHaveTextAsync(snapshotName);

        // Open its context menu.
        await OpenContextMenu(snapshotBox);

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Remove" }))
            .ToBeVisibleAsync();

        await Expect(ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = "Edit Values..." }))
            .ToHaveCountAsync(0);

        // Remove the reference.
        await SelectMenuItem("Remove");

        await Expect(snapshotBox).ToHaveCountAsync(0);

        // The saved Snapshot must remain available.
        await Expect(explorerSnapshot).ToBeVisibleAsync();
    }

    // ---------------------------------------------------------
    // Shared helpers
    // ---------------------------------------------------------

    private ILocator Designer =>
        Page.Locator(".workspace-panel").First;

    private ILocator GenderAttribute =>
        Designer.Locator(".attribute-box")
            .Filter(new() { HasText = "Gender" });

    private ILocator ContextMenu =>
        Page.Locator(".designer-context-menu");

    private ILocator ValuesDialog =>
        Page.Locator(".dialog-window");

    private Task OpenPaleyEngine() =>
        PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

    /// <summary>
    /// Adds Gender with one selected value.
    /// </summary>
    private async Task<ILocator> AddGenderAttribute()
    {
        await OpenPaleyEngine();

        await DragTools.DragAttributeToDesignerAsync(
            Page,
            "Gender");

        await Expect(ValuesDialog).ToBeVisibleAsync();

        await Expect(ValuesDialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");

        var rows = ValuesDialog.Locator(".values-grid tbody tr");

        await Expect(rows.First).ToBeVisibleAsync();

        await rows.First.ClickAsync();

        await Expect(ValuesDialog.Locator(".values-summary"))
            .ToContainTextAsync("Selected 1 values");

        await ValuesDialog.Locator(".dialog-ok").ClickAsync();

        await Expect(ValuesDialog).Not.ToBeVisibleAsync();
        await Expect(GenderAttribute).ToHaveCountAsync(1);

        return GenderAttribute;
    }

    /// <summary>
    /// Opens a leaf's context menu using the right mouse button.
    /// </summary>
    private async Task OpenContextMenu(ILocator leaf)
    {
        await leaf.ClickAsync(
            new()
            {
                Button = Microsoft.Playwright.MouseButton.Right
            });

        await Expect(ContextMenu).ToBeVisibleAsync();
    }

    /// <summary>
    /// Selects a command from the currently open menu.
    /// </summary>
    private async Task SelectMenuItem(string name)
    {
        await ContextMenu.GetByRole(
            AriaRole.Menuitem,
            new() { Name = name, Exact = true })
            .ClickAsync();

        await Expect(ContextMenu).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Opens Edit Values for the root Gender Attribute.
    /// </summary>
    private async Task OpenExistingValuesDialog()
    {
        await OpenContextMenu(GenderAttribute);

        await SelectMenuItem("Edit Values...");

        await Expect(ValuesDialog).ToBeVisibleAsync();

        await Expect(ValuesDialog.Locator(".dialog-title"))
            .ToHaveTextAsync("Gender");
    }

    /// <summary>
    /// Finds a value's row using its exact Value-column text.
    /// </summary>
    private ILocator FindValueRow(string value)
    {
        var valueCell = ValuesDialog
            .Locator(
                ".values-grid tbody td:nth-child(2) .truncated-text")
            .GetByText(
                value,
                new() { Exact = true });

        return valueCell.Locator("xpath=../..");
    }

    /// <summary>
    /// Selects an Attribute value and verifies the selection.
    /// </summary>
    private async Task SelectValue(string value)
    {
        var row = FindValueRow(value);

        await Expect(row).ToBeVisibleAsync();

        await row.ClickAsync();

        await Expect(row).ToHaveClassAsync("selected-row");

        await Expect(row.Locator("input[type='checkbox']"))
            .ToBeCheckedAsync();
    }
}