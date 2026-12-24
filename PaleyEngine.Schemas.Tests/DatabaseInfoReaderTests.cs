using System.Xml;
using PaleyEngine.Schemas;

namespace PaleyEngine.Schemas.Tests;

/// <summary>
/// Tests loading, validating and deserialising database Info XML.
/// </summary>
public sealed class DatabaseInfoReaderTests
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
            var info = DatabaseInfoReader.Read(path);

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
                DatabaseInfoReader.Read(path));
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
                DatabaseInfoReader.Read(path));

            Assert.IsType<XmlException>(
                exception.InnerException);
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