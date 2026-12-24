using System.Xml;
using PaleyEngine.Schemas;

namespace PaleyEngine.Schemas.Tests;

/// <summary>
/// Tests loading, validating and deserialising database Info XML.
/// </summary>
public sealed class XmlDataReaderTests
{
    [Fact]
    public void Read_ValidInfoXml_ReturnsDatabaseInfo()
    {
        const string xml =
            """
            <?xml version="1.0" encoding="utf-8"?>
            <Info>
                <BitmapLength>10000</BitmapLength>
                <BitmapVersion>1</BitmapVersion>
                <DatabaseDescription>Customer Database</DatabaseDescription>
                <DatabaseVersion>1</DatabaseVersion>
                <DataFile>testbm.dat</DataFile>
                <FileLength>125100</FileLength>
                <FileSplit>20000</FileSplit>
                <MaxPermUrn>1500010</MaxPermUrn>
                <MaxTempUrn>1000007</MaxTempUrn>
                <PermTemp>PermTemp.dat</PermTemp>
                <TempPerm>TempPerm.dat</TempPerm>
            </Info>
            """;

        var path = CreateTempFile(xml);

        try
        {
            var info = XmlDataReader.ReadInfo(path);
            
            Assert.Equal(10000, info.BitmapLength);
            Assert.Equal("1", info.BitmapVersion);
            Assert.Equal("Customer Database", info.DatabaseDescription);
            Assert.Equal("1", info.DatabaseVersion);
            Assert.Equal("testbm.dat", info.DataFile);
            Assert.Equal(125100, info.FileLength);
            Assert.Equal(20000, info.FileSplit);
            Assert.Equal(1500010, info.MaxPermUrn);
            Assert.Equal(1000007, info.MaxTempUrn);
            Assert.Equal("PermTemp.dat", info.PermTemp);
            Assert.Equal("TempPerm.dat", info.TempPerm);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Read_InvalidInfoXml_ThrowsSchemasException()
    {
        const string xml =
            """
            <Info>
                <BitmapLength>NotAnInteger</BitmapLength>
            </Info>
            """;

        var path = CreateTempFile(xml);

        try
        {
            Assert.Throws<SchemasException>(() =>
                XmlDataReader.ReadInfo(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Read_MalformedXml_ThrowsSchemasException()
    {
        const string xml = "<Info>";

        var path = CreateTempFile(xml);

        try
        {
            var exception = Assert.Throws<SchemasException>(() =>
                XmlDataReader.ReadInfo(path));

            Assert.IsType<XmlException>(
                exception.InnerException);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ReadAttributes_ValidXml_ReturnsAttributes()
    {
        const string xml =
            """
            <Attributes>
                <Attribute id="1" name="Sex" group="Demographics"
                           type="A" system="false" />
                <Attribute id="2" name="UNIVERSE"
                           type="N" system="true" />
            </Attributes>
            """;

        var path = CreateTempFile(xml);

        try
        {
            var attributes = XmlDataReader.ReadAttributes(path);

            Assert.Equal(2, attributes.Count);

            var sex = attributes[0];

            Assert.Equal(1, sex.Id);
            Assert.Equal("Sex", sex.Name);
            Assert.Equal("Demographics", sex.Group);
            Assert.Equal("A", sex.Type);
            Assert.False(sex.IsSystem);

            var universe = attributes[1];

            Assert.Equal(2, universe.Id);
            Assert.Equal("UNIVERSE", universe.Name);
            Assert.Null(universe.Group);
            Assert.Equal("N", universe.Type);
            Assert.True(universe.IsSystem);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ReadAttributes_InvalidXml_ThrowsSchemasException()
    {
        const string xml =
            """
            <Attributes>
                <Attribute id="1" name="Sex"
                           type="INVALID" system="false" />
            </Attributes>
            """;

        var path = CreateTempFile(xml);

        try
        {
            Assert.Throws<SchemasException>(() =>
                XmlDataReader.ReadAttributes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ReadValues_ValidXml_ReturnsValues()
    {
        const string xml =
            """
            <Values>
                <Value
                    id="7"
                    value="F"
                    description="Female"
                    tally="26288165"
                    start="100"
                    number="500"
                    offset="0" />
            </Values>
            """;

        var path = CreateTempFile(xml);

        try
        {
            var values = XmlDataReader.ReadValues(path);

            Assert.Single(values);

            var value = values[0];

            Assert.Equal(7, value.AttributeId);
            Assert.Equal("F", value.Value);
            Assert.Equal("Female", value.Description);
            Assert.Equal(26288165L, value.Tally);
            Assert.Equal(100L, value.Start);
            Assert.Equal(500L, value.Number);
            Assert.Equal(0L, value.Offset);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ReadValues_InvalidXml_ThrowsSchemasException()
    {
        const string xml =
            """
            <Values>
                <Value
                    id="7"
                    value="F"
                    description="Female"
                    tally="-1"
                    start="100"
                    number="500"
                    offset="0" />
            </Values>
            """;

        var path = CreateTempFile(xml);

        try
        {
            Assert.Throws<SchemasException>(() =>
                XmlDataReader.ReadValues(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Creates an isolated temporary XML file for each test.
    /// </summary>
    private static string CreateTempFile(string xml)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"PaleyEngine_Info_{Guid.NewGuid():N}.xml");

        File.WriteAllText(path, xml);

        return path;
    }
}