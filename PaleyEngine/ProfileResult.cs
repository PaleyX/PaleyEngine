namespace PaleyEngine;

public class ProfileResult
{
    public readonly List<ProfileItem> Items = [];
}

public class ProfileItem(string value, string description, long selection, long universe)
{
    public string Value { get; } = value;
    public string Description { get; } = description;
    public long Selection { get; } = selection;
    public long Universe { get; } = universe;
}
