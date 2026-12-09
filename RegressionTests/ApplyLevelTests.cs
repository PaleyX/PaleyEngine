namespace RegressionTests;

/// <summary>
/// Verifies that level counts produce the same results as
/// SQL COUNT(DISTINCT HouseholdId) queries in the source database
/// </summary>
public class ApplyLevelTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    // SELECT COUNT(DISTINCT HouseholdId)
    // FROM Million7
    [Fact]
    public void UniverseWithLevel_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument("One per household");

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(425916, result.SelectionCount);
    }
    
    // SELECT COUNT(DISTINCT HouseholdId)
    // FROM Million7
    // WHERE Newspaper = "1";
    [Fact]
    public void SimpleQueryWithLevel_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument(
            "One per household",
            Tools.Attr("Newspaper", "1"));

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(77130, result.SelectionCount);
    }

    // SELECT COUNT(DISTINCT HouseholdId)
    // FROM Million7
    // WHERE COALESCE(Newspaper, '') = "1" OR Gender = "F"
    [Fact]
    public void OrQueryWithLevel_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument(
            "One per household",
            Tools.Or(
                Tools.Attr("Newspaper", "1"),
                Tools.Attr("Gender", "Female")));

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(328372, result.SelectionCount);
    }
}
