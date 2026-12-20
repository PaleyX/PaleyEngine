namespace PaleyEngine.Blazor.E2ETests;

public class AspireStartupTests(AspireFixture fixture) : IClassFixture<AspireFixture>
{
    [Fact]
    public void AspireStartsBlazorUi()
    {
        Assert.False(string.IsNullOrWhiteSpace(fixture.UiUrl));
    }
}