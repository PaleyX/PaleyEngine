using PaleyEngine.Schemas;
using System.Data;
using System.Xml.Linq;

namespace PaleyEngine.Schemas.Tests;

public sealed class SchemaValidatorTests
{
    [Fact]
    public void ValidateXml_NullDocument_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            SchemaValidator.ValidateXml(
                null!,
                SchemaType.Count));
    }

    [Fact]
    public void ValidateXml_InvalidSchemaType_ThrowsArgumentOutOfRangeException()
    {
        var document = new XDocument(
            new XElement("Count"));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SchemaValidator.ValidateXml(
                document,
                (SchemaType)999));
    }

    [Fact]
    public void ValidateXml_WrongRootElement_ThrowsSchemasException()
    {
        var document = new XDocument(
            new XElement("InvalidRoot"));

        Assert.Throws<SchemasException>(() =>
            SchemaValidator.ValidateXml(
                document,
                SchemaType.Library));
    }

    [Theory]
    [InlineData(SchemaType.Attributes)]
    [InlineData(SchemaType.Count)]
    [InlineData(SchemaType.Info)]
    [InlineData(SchemaType.Library)]
    [InlineData(SchemaType.Values)]
    public void ValidateXml_AllSchemaResources_LoadSuccessfully(SchemaType schemaType)
    {
        // An invalid root deliberately triggers validation failure.
        // The schema itself must load and compile successfully.
        var document = new XDocument(
            new XElement("InvalidRoot"));

        var exception = Assert.Throws<SchemasException>(() =>
            SchemaValidator.ValidateXml(document, schemaType));

        // A validation error proves we got past resource loading
        // and schema compilation.
        Assert.StartsWith(
            "Schema validation error:",
            exception.Message);
    }
    [Fact]
    public void ValidateXml_ValidLibrary_Succeeds()
    {
        var document = XDocument.Parse(
            """
            <Library ver="1.0">
                <generator>PaleyEngine.Blazor</generator>
                <selection />
            </Library>
            """);

        var exception = Record.Exception(() =>
            SchemaValidator.ValidateXml(
                document,
                SchemaType.Library));

        Assert.Null(exception);
    }

    [Fact]
    public void ValidateXml_ConcurrentLibraryValidation_Succeeds()
    {
        const string xml =
            """
            <Library ver="1.0">
                <generator>PaleyEngine.Blazor</generator>
                <selection />
            </Library>
            """;

        // Exercise the shared schema cache from multiple threads.
        Parallel.For(0, 100, _ =>
        {
            // Each iteration uses its own XDocument.
            // Only the compiled schema set is shared.
            var document = XDocument.Parse(xml);

            SchemaValidator.ValidateXml(
                document,
                SchemaType.Library);
        });
    }

}