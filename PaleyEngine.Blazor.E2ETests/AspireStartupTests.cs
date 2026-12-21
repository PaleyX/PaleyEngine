namespace PaleyEngine.Blazor.E2ETests;

[Collection("Aspire")]
public class AspireStartupTests(AspireFixture fixture)
{
    [Fact]
    public void AspireStartsBlazorUi()
    {
        Assert.False(
            string.IsNullOrWhiteSpace(fixture.UiUrl));
    }
}