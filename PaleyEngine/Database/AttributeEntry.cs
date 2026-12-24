using PaleyEngine.Schemas;

namespace PaleyEngine.Database;

internal class AttributeEntry
{
    private readonly Dictionary<string, ValueInfo> _values =
        new(StringComparer.OrdinalIgnoreCase);

    internal AttributeEntry(AttributeInfo info)
    {
        Info = info;
    }

    internal AttributeInfo Info { get; }

    internal void AddValue(ValueInfo value)
    {
        _values.Add(value.Value, value);
    }

    internal ValueInfo GetValue(string value)
    {
        if (_values.TryGetValue(value, out var result))
        {
            return result;
        }

        throw new PaleyEngineException(
            "Cannot find value: " + value);
    }

    internal IEnumerable<ValueInfo> Values => _values.Values;
}