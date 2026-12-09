namespace RegressionTests;

public class ExtendedLogicTests(DatabaseFixture fixture)
    : IClassFixture<DatabaseFixture>
{
    private const int Universe = 1_000_007;

    [Fact]
    public void LogicOr_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Newspaper", "2", "5"),
                Tools.Attr("Town", "London", "Leeds")));

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(499299, result.SelectionCount);
    }

    [Fact]
    public void LogicAnd_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument(
            Tools.And(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(7141, result.SelectionCount);
    }

    /*
      PaleyEngine uses bitmap set algebra rather than SQL's three-valued logic.
   
      SQLite treats comparisons against NULL as UNKNOWN, which can cause
      NOT expressions to return different counts from bitmap complements.
   
      COALESCE converts NULL values to an ordinary value before comparison,
      making SQLite behave like PaleyEngine where a record either matches
      a bitmap or it does not.
   
      Equivalent SQLite query:
   
      SELECT COUNT(*)
      FROM ForTyke
      WHERE NOT (
         COALESCE(Newspaper, '') IN ('2','3','4')
         OR
         COALESCE(Town, '') IN ('Bradford','Leeds')
      );
     */

    [Fact]
    public void LogicNot_ReturnsExpectedCount()
    {
        var document = Tools.CreateDocument(
            Tools.Not(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var result = fixture.PaleyEngine.Execute(document);

        Assert.Equal(772209, result.SelectionCount);
    }

    // Effectively NOT(A, B) is NOT( A OR B )
    [Fact]
    public void LogicNot_Is_Equivalent_To_Not_With_Or()
    {
        var document1 = Tools.CreateDocument(
            Tools.Not(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));
        var result1 = fixture.PaleyEngine.Execute(document1);

        var document2 = Tools.CreateDocument(
            Tools.Not(
                Tools.Or(
                    Tools.Attr("Newspaper", "2", "3", "4"),
                    Tools.Attr("Town", "Bradford", "Leeds"))));
        var result2 = fixture.PaleyEngine.Execute(document2);

        Assert.Equal(772209, result1.SelectionCount);
        Assert.Equal(772209, result2.SelectionCount);
        Assert.Equal(result1.SelectionCount, result2.SelectionCount);
    }

    // A ∪ ~A = Universe
    [Fact]
    public void LogicOr_And_LogicNot_Partition_All_Rows()
    {
        var orDocument = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var notDocument = Tools.CreateDocument(
            Tools.Not(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Bradford", "Leeds")));

        var orResult = fixture.PaleyEngine.Execute(orDocument);
        var notResult = fixture.PaleyEngine.Execute(notDocument);

        Assert.Equal(Universe, orResult.SelectionCount + notResult.SelectionCount);
    }

    [Fact]
    public void Attribute_And_Its_Complement_Partition_The_Universe()
    {
        var document1 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2", "3", "4"));

        var document2 = Tools.CreateDocument(
            Tools.Not(
                Tools.Attr("Newspaper", "2", "3", "4")));

        Assert.Equal(
            Universe,
            fixture.PaleyEngine.Execute(document1).SelectionCount
            + fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    // NOT(NOT(A)) = A
    [Fact]
    public void Double_Not_Is_Identity()
    {
        var document1 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2", "3", "4"));

        var document2 = Tools.CreateDocument(
            Tools.Not(
                Tools.Not(
                    Tools.Attr("Newspaper", "2", "3", "4"))));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    // A OR A = A
    [Fact]
    public void Or_Is_Idempotent()
    {
        var document1 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2", "3", "4"));

        var document2 = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Newspaper", "2", "3", "4")));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    // A AND A = A
    [Fact]
    public void And_Is_Idempotent()
    {
        var document1 = Tools.CreateDocument(
            Tools.Attr("Newspaper", "2", "3", "4"));

        var document2 = Tools.CreateDocument(
            Tools.And(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Newspaper", "2", "3", "4")));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    // NOT(A OR B)
    // =
    // NOT(A) AND NOT(B)
    // https://en.wikipedia.org/wiki/De_Morgan%27s_laws
    [Fact]
    public void DeMorgan_Or_Works()
    {
        var document1 = Tools.CreateDocument(
            Tools.Not(
                Tools.Or(
                    Tools.Attr("Newspaper", "2", "3", "4"),
                    Tools.Attr("Town", "Bradford", "Leeds"))));

        var document2 = Tools.CreateDocument(
            Tools.And(
                Tools.Not(
                    Tools.Attr("Newspaper", "2", "3", "4")),
                Tools.Not(
                    Tools.Attr("Town", "Bradford", "Leeds"))));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    [Fact]
    public void DeMorgan_And_Works()
    {
        var document1 = Tools.CreateDocument(
            Tools.Not(
                Tools.And(
                    Tools.Attr("Newspaper", "2", "3", "4"),
                    Tools.Attr("Town", "Bradford", "Leeds"))));

        var document2 = Tools.CreateDocument(
            Tools.Or(
                Tools.Not(
                    Tools.Attr("Newspaper", "2", "3", "4")),
                Tools.Not(
                    Tools.Attr("Town", "Bradford", "Leeds"))));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    // A OR B = B OR A
    [Fact]
    public void Or_Is_Commutative()
    {
        var document1 = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Newspaper", "2", "3", "4"),
                Tools.Attr("Town", "Leeds")));

        var document2 = Tools.CreateDocument(
            Tools.Or(
                Tools.Attr("Town", "Leeds"),
                Tools.Attr("Newspaper", "2", "3", "4")));

        Assert.Equal(
            fixture.PaleyEngine.Execute(document1).SelectionCount,
            fixture.PaleyEngine.Execute(document2).SelectionCount);
    }

    [Fact]
    public void Impossible_And_Returns_Zero()
    {
        var document = Tools.CreateDocument(
            Tools.And(
                Tools.Attr("Town", "Leeds"),
                Tools.Attr("Town", "London")));

        Assert.Equal(0, fixture.PaleyEngine.Execute(document).SelectionCount);
    }

    /*
     SELECT COUNT(*)
       FROM ForTyke
       WHERE
       (
           COALESCE(Newspaper,'') IN ('1','2')
           OR
           COALESCE(Town,'') IN ('Leeds','Bradford')
       )
       AND
       NOT
       (
           SUBSTR(COALESCE([Postcode],''),1,2) IN ('HP','SA')
           OR
           COALESCE(Newspaper,'') IN ('5')
       )
       AND
       (
           (
               COALESCE(Town,'') = 'Leeds'
               AND
               COALESCE(Newspaper,'') = '2'
           )
           OR
           (
               COALESCE(Town,'') = 'Bradford'
               AND
               COALESCE(Newspaper,'') = '3'
           )
       )
       AND
       NOT
       (
           COALESCE(Town,'') = 'London'
           AND
           COALESCE(Newspaper,'') = '1'
       );
     */
    [Fact]
    public void Complex_Nested_Logic_Returns_Expected_Count()
    {
        var document = Tools.CreateDocument(
            Tools.And(

                Tools.Or(
                    Tools.Attr("Newspaper", "1", "2"),
                    Tools.Attr("Town", "Leeds", "Bradford")),

                Tools.Not(
                    Tools.Or(
                        Tools.Attr("Postcode area", "HP", "SA"),
                        Tools.Attr("Newspaper", "5"))),

                Tools.Or(
                    Tools.And(
                        Tools.Attr("Town", "Leeds"),
                        Tools.Attr("Newspaper", "2")),
                    Tools.And(
                        Tools.Attr("Town", "Bradford"),
                        Tools.Attr("Newspaper", "3"))),

                Tools.Not(
                    Tools.And(
                        Tools.Attr("Town", "London"),
                        Tools.Attr("Newspaper", "1")))));

        var result = fixture.PaleyEngine.Execute(document);
        Assert.Equal(2637, result.SelectionCount);
    }
}

