namespace PaleyEngine.Blazor.Models;

public sealed class ProfileResultDto
{
    public List<ProfileItemDto> Items { get; set; } = [];
}

public sealed class ProfileItemDto
{
    public string Value { get; set; } = "";
    public string Description { get; set; } = "";

    public long Selection { get; set; }
    public long Universe { get; set; }
}