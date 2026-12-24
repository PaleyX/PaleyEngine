using System.Xml.Serialization;

namespace PaleyEngine.Schemas;

/// <summary>
/// Represents the information stored in a bitmap database's
/// Info XML document.
/// </summary>
[XmlRoot("Info")]
public sealed record DatabaseInfo
{
    public int BitmapLength { get; set; }
    public string BitmapVersion { get; set; } = "";
    public string DatabaseDescription { get; set; } = "";
    public string DatabaseVersion { get; set; } = "";
    public string DataFile { get; set; } = "";
    public int FileLength { get; set; }
    public int FileSplit { get; set; }
    public int MaxPermUrn { get; set; }
    public int MaxTempUrn { get; set; }
    public string PermTemp { get; set; } = "";
    public string TempPerm { get; set; } = "";
}