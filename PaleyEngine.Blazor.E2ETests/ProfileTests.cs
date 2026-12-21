using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class ProfileTests(
    AspireFixture fixture) : PageTest
{
    [Fact]
    public async Task DraggingAttributeCreatesProfileGroup()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Execute an empty query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetUniverse(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles.
        await ProfileTools.OpenProfilesAsync(Page);

        // Drag Gender into Profiles.
        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        // Verify the Gender profile group appears.
        var group = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(group)
            .ToBeVisibleAsync();

        await Expect(group.Locator("strong"))
            .ToHaveTextAsync("Gender");

        await Expect(
            Page.Locator(".profiles-container .profile-group"))
            .ToHaveCountAsync(1);
    }

    [Fact]
    public async Task GenderProfileDisplaysCorrectCounts()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Execute an empty query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles.
        await ProfileTools.OpenProfilesAsync(Page);

        // Add Gender.
        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        var group = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(group)
            .ToBeVisibleAsync();

        // Find the Gender profile rows.
        var rows = group.Locator("xpath=following-sibling::tr");

        await Expect(rows)
            .ToHaveCountAsync(2);

        // Female.
        var female = ProfileTools.GetProfileRow(
            Page,
            group,
            "Female");

        await Expect(female.Locator("td").Nth(2))
            .ToHaveTextAsync("499,372");

        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        // Male.
        var male = ProfileTools.GetProfileRow(
            Page,
            group,
            "Male");

        await Expect(male.Locator("td").Nth(2))
            .ToHaveTextAsync("500,635");

        await Expect(male.Locator("td").Nth(3))
            .ToHaveTextAsync("500,635");
    }
}