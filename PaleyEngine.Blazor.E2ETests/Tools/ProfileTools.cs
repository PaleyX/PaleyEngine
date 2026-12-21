using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace PaleyEngine.Blazor.E2ETests.Tools;

public static class ProfileTools
{
    public static async Task OpenProfilesAsync(IPage page)
    {
        var profilesTab = page
            .Locator(".workspace-tabs")
            .GetByRole(
                AriaRole.Button,
                new()
                {
                    Name = "Profiles",
                    Exact = true
                });

        await profilesTab.ClickAsync();

        await Assertions.Expect(profilesTab)
            .ToHaveAttributeAsync(
                "aria-pressed",
                "true");
    }

    public static async Task AddProfileAsync(
        IPage page,
        string attributeName)
    {
        var profiles = page.Locator(
            ".profiles-container");

        await DragTools.DragAttributeAsync(
            page,
            attributeName,
            profiles);
    }

    public static ILocator GetProfileGroup(IPage page, string attributeName)
    {
        return page
            .Locator(".profiles-container .profile-group")
            .Filter(new()
            {
                Has = page.Locator("strong")
                    .GetByText(
                        attributeName,
                        new() { Exact = true })
            });
    }

    public static ILocator GetProfileRow(
        IPage page,
        ILocator group,
        string value)
    {
        var rows = group.Locator(
            "xpath=following-sibling::tr");

        return rows.Filter(new()
        {
            Has = page.Locator(
                    "td:first-child .truncated-text")
                .GetByText(
                    value,
                    new() { Exact = true })
        });
    }

}