using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using PaleyEngine.Blazor.E2ETests.Tools;

namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class ProfileTests(AspireFixture fixture) : PageTest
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

    [Fact]
    public async Task CanAddMultipleProfileGroups()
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

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(gender)
            .ToBeVisibleAsync();

        // Add Age.
        await ProfileTools.AddProfileAsync(
            Page,
            "Age");

        var age = ProfileTools.GetProfileGroup(
            Page,
            "Age");

        await Expect(age)
            .ToBeVisibleAsync();

        // Verify both groups exist.
        await Expect(
                Page.Locator(".profiles-container .profile-group"))
            .ToHaveCountAsync(2);

        await Expect(gender.Locator("strong"))
            .ToHaveTextAsync("Gender");

        await Expect(age.Locator("strong"))
            .ToHaveTextAsync("Age");
    }

    [Fact]
    public async Task RemovingProfileGroupPreservesOtherGroups()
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

        // Add Gender and wait until it has been rendered.
        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(gender)
            .ToBeVisibleAsync();

        // Only begin the second drag once the first
        // profile group is ready.
        await ProfileTools.AddProfileAsync(
            Page,
            "Age");

        var age = ProfileTools.GetProfileGroup(
            Page,
            "Age");

        await Expect(age)
            .ToBeVisibleAsync();

        // Both groups must exist before removing either.
        await Expect(
            Page.Locator(".profiles-container .profile-group"))
            .ToHaveCountAsync(2);

        // Remove Gender using its group button.
        await gender.Locator("button").Nth(1).ClickAsync();

        // Gender should disappear.
        await Expect(gender)
            .ToHaveCountAsync(0);

        // Age must remain.
        await Expect(age)
            .ToBeVisibleAsync();

        await Expect(
            Page.Locator(".profiles-container .profile-group"))
            .ToHaveCountAsync(1);
    }

    [Fact]
    public async Task CanCollapseAndExpandProfileGroup()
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

        await Expect(group).ToBeVisibleAsync();

        // Locate the collapse/expand button.
        var toggle = group.Locator(".collapse-button");

        // Initially expanded.
        await Expect(toggle)
            .ToHaveAttributeAsync("aria-expanded", "true");

        var rows = group.Locator(
            "xpath=following-sibling::tr");

        await Expect(rows)
            .ToHaveCountAsync(2);

        // Collapse Gender.
        await toggle.ClickAsync();

        await Expect(toggle)
            .ToHaveAttributeAsync("aria-expanded", "false");

        await Expect(rows)
            .ToHaveCountAsync(0);

        // Expand Gender again.
        await toggle.ClickAsync();

        await Expect(toggle)
            .ToHaveAttributeAsync("aria-expanded", "true");

        await Expect(rows)
            .ToHaveCountAsync(2);
    }

    [Fact]
    public async Task ChangingQueryPreservesExistingProfiles()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Run an empty query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles.
        await ProfileTools.OpenProfilesAsync(Page);

        // Add Gender.
        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(gender).ToBeVisibleAsync();

        var female = ProfileTools.GetProfileRow(
            Page,
            gender,
            "Female");

        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        // Return to Designer.
        var designerTab = Page
            .Locator(".workspace-tabs")
            .GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = "Designer",
                    Exact = true
                });

        await designerTab.ClickAsync();

        await Expect(designerTab)
            .ToHaveAttributeAsync(
                "aria-pressed",
                "true");

        // Change the query by adding an AND box.
        await Page.GetByRole(
            AriaRole.Button,
            new()
            {
                Name = "And",
                Exact = true
            })
            .ClickAsync();

        await Expect(Page.Locator(".logic-box"))
            .ToHaveCountAsync(1);

        // Return to Profiles.
        await ProfileTools.OpenProfilesAsync(Page);

        // Existing profile remains visible.
        await Expect(gender).ToBeVisibleAsync();

        // Historical count is unchanged.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        // Query-changed warning appears.
        await Expect(
            Page.Locator(".profiles-container .alert-warning")
                .GetByText(
                    "The query has changed.",
                    new() { Exact = false }))
            .ToBeVisibleAsync();

        // Refresh must be disabled until the query is run.
        var refresh = Page.Locator(".refresh-button");

        await Expect(refresh)
            .ToBeDisabledAsync();
    }

    [Fact]
    public async Task ProfilesRefreshOnlyWhenRequested()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Run the Individuals query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles and add Gender.
        await ProfileTools.OpenProfilesAsync(Page);

        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        var female = ProfileTools.GetProfileRow(
            Page,
            gender,
            "Female");

        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        // Change the filter to One per household.
        var filter = Page.Locator("#query-filter");

        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "One per household"
            });

        // Run the modified query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("425,916");

        // Existing profile must retain its historical count.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        // It should now be marked as out of date.
        await Expect(
                gender.Locator(".stale-marker"))
            .ToHaveTextAsync("Out of date");

        // Explicitly refresh profiles.
        var refresh = Page.Locator(".refresh-button");

        await Expect(refresh).ToBeEnabledAsync();

        await refresh.ClickAsync();

        // Historical count should be replaced.
        await Expect(female.Locator("td").Nth(3))
            .Not.ToHaveTextAsync("499,372");

        // Stale marker should disappear.
        await Expect(
                gender.Locator(".stale-marker"))
            .ToHaveCountAsync(0);
    }

    [Fact]
    public async Task SortingProfilesPreservesCounts()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Run an empty query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles and add Gender.
        await ProfileTools.OpenProfilesAsync(Page);

        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        await Expect(gender).ToBeVisibleAsync();

        // Locate the two Gender rows.
        var rows = gender.Locator(
            "xpath=following-sibling::tr");

        await Expect(rows)
            .ToHaveCountAsync(2);

        // Sort by Selection.
        await Page
            .Locator(".profiles-grid")
            .GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = "Selection",
                    Exact = true
                })
            .ClickAsync();


        // Verify both values remain present.
        var female = ProfileTools.GetProfileRow(
            Page,
            gender,
            "Female");

        var male = ProfileTools.GetProfileRow(
            Page,
            gender,
            "Male");

        await Expect(female).ToBeVisibleAsync();
        await Expect(male).ToBeVisibleAsync();

        // Verify counts are unchanged.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        await Expect(male.Locator("td").Nth(3))
            .ToHaveTextAsync("500,635");

        // Verify ascending Selection order.
        await Expect(
                rows.Nth(0).Locator("td").First)
            .ToHaveTextAsync("Female");

        await Expect(
                rows.Nth(1).Locator("td").First)
            .ToHaveTextAsync("Male");

        // Click Selection again to reverse the sort.
        await Page
            .Locator(".profiles-grid")
            .GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = "Selection",
                    Exact = true
                })
            .ClickAsync();

        // Verify descending Selection order.
        await Expect(
                rows.Nth(0).Locator("td").First)
            .ToHaveTextAsync("Male");

        await Expect(
                rows.Nth(1).Locator("td").First)
            .ToHaveTextAsync("Female");

        // Verify counts remain unchanged.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        await Expect(male.Locator("td").Nth(3))
            .ToHaveTextAsync("500,635");
    }

    [Fact]
    public async Task RefreshingMultipleProfileGroupsUpdatesBoth()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Run the Individuals query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("1,000,007");

        // Switch to Profiles.
        await ProfileTools.OpenProfilesAsync(Page);

        // Add Gender and Age.
        await ProfileTools.AddProfileAsync(
            Page,
            "Gender");

        // Wait until Gender has been created.
        await Expect(
                ProfileTools.GetProfileGroup(Page, "Gender"))
            .ToBeVisibleAsync();

        await ProfileTools.AddProfileAsync(
            Page,
            "Age");

        var gender = ProfileTools.GetProfileGroup(
            Page,
            "Gender");

        var age = ProfileTools.GetProfileGroup(
            Page,
            "Age");

        await Expect(gender).ToBeVisibleAsync();
        await Expect(age).ToBeVisibleAsync();

        // Locate representative rows.
        var female = ProfileTools.GetProfileRow(
            Page,
            gender,
            "Female");

        var age20 = ProfileTools.GetProfileRow(
            Page,
            age,
            "20");

        // Verify original Individuals counts.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        await Expect(age20.Locator("td").Nth(3))
            .ToHaveTextAsync("12,020");

        // Change to One per household.
        var filter = Page.Locator("#query-filter");

        await filter.SelectOptionAsync(
            new SelectOptionValue
            {
                Label = "One per household"
            });

        // Execute the modified query.
        await QueryTools.RunQueryAsync(Page);

        await Expect(QueryTools.GetSelection(Page))
            .ToHaveTextAsync("425,916");

        // Both profiles must retain historical counts.
        await Expect(female.Locator("td").Nth(3))
            .ToHaveTextAsync("499,372");

        await Expect(age20.Locator("td").Nth(3))
            .ToHaveTextAsync("12,020");

        // Both groups must be marked stale.
        await Expect(gender.Locator(".stale-marker"))
            .ToHaveTextAsync("Out of date");

        await Expect(age.Locator(".stale-marker"))
            .ToHaveTextAsync("Out of date");

        // Explicitly refresh both profiles.
        var refresh = Page.Locator(".refresh-button");

        await Expect(refresh).ToBeEnabledAsync();

        await refresh.ClickAsync();

        // Both Selection counts must be recalculated.
        await Expect(female.Locator("td").Nth(3))
            .Not.ToHaveTextAsync("499,372");

        await Expect(age20.Locator("td").Nth(3))
            .Not.ToHaveTextAsync("12,020");

        // Both stale indicators must disappear.
        await Expect(gender.Locator(".stale-marker"))
            .ToHaveCountAsync(0);

        await Expect(age.Locator(".stale-marker"))
            .ToHaveCountAsync(0);

        // Both profile groups must still exist.
        await Expect(
            Page.Locator(".profiles-container .profile-group"))
            .ToHaveCountAsync(2);
    }

    [Fact]
    public async Task DirtyQueryRejectsAttributeDropOntoProfiles()
    {
        // Open PaleyEngine.
        await PageTools.OpenPaleyEngineAsync(
            Page,
            fixture.UiUrl);

        // Execute the initial query.
        await Page.GetByRole(
                AriaRole.Button,
                new() { Name = "Run", Exact = true })
            .ClickAsync();

        // Wait for the query result to appear.
        await Expect(
            Page.Locator(".status-bar"))
            .ToContainTextAsync("Universe");

        // Change the filter without rerunning the query.
        // This makes the current query result stale.
        await Page.Locator("#query-filter")
            .SelectOptionAsync("One per household");

        // Switch to Profiles.
        await Page.Locator(".workspace-tabs")
            .GetByRole(
                AriaRole.Button,
                new() { Name = "Profiles", Exact = true })
            .ClickAsync();

        // Find the Gender attribute in Explorer.
        var attribute = Page
            .Locator(".tree-drag-attribute")
            .Filter(new() { HasText = "Gender" });

        await Expect(attribute).ToBeVisibleAsync();

        var profilesCanvas = Page
            .Locator(".workspace-panel")
            .Nth(1);

        await Expect(profilesCanvas).ToBeVisibleAsync();

        var source = await attribute.BoundingBoxAsync();
        var target = await profilesCanvas.BoundingBoxAsync();

        Assert.NotNull(source);
        Assert.NotNull(target);

        var startX = source.X + source.Width / 2;
        var startY = source.Y + source.Height / 2;

        var endX = target.X + target.Width / 2;
        var endY = target.Y + target.Height / 2;

        // Drag the Attribute over Profiles.
        await Page.Mouse.MoveAsync(startX, startY);
        await Page.Mouse.DownAsync();

        await Page.Mouse.MoveAsync(
            endX,
            endY,
            new() { Steps = 15 });

        // A stale query must prohibit profiling.
        await Expect(attribute)
            .ToHaveClassAsync(
                new System.Text.RegularExpressions.Regex(
                    @"\bno-drop\b"));

        // Release the Attribute over Profiles.
        await Page.Mouse.UpAsync();

        // No Profile group should have been created.
        await Expect(
            profilesCanvas.Locator(".profile-group"))
            .ToHaveCountAsync(0);
    }
}