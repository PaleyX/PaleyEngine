using System.Globalization;
using Microsoft.AspNetCore.Components;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Services;

namespace PaleyEngine.Blazor.Components.Dialogs;

public partial class ValuesSelectionDialog
{
    [Inject]
    private MetadataService MetadataService { get; set; } = null!;

    [Parameter]
    public bool Visible { get; set; }

    [Parameter]
    public string AttributeName { get; set; } = "";

    [Parameter]
    public IReadOnlyCollection<string>? SelectedValues { get; set; }

    [Parameter]
    public EventCallback CancelRequested { get; set; }

    [Parameter]
    public EventCallback<List<string>> OkRequested { get; set; }

    private readonly List<ValueDefinition> _values = [];
    private readonly HashSet<string> _selectedValues = [];

    private bool IsLoading;
    private bool _wasVisible;

    private string _searchText = "";
    private bool _showSelectedOnly;

    private string _sortColumn = "Value";
    private bool _sortAscending = true;

    protected override async Task OnParametersSetAsync()
    {
        if (!Visible)
        {
            _wasVisible = false;
            return;
        }

        if (_wasVisible)
        {
            return;
        }

        _wasVisible = true;
        IsLoading = true;

        _searchText = "";
        _showSelectedOnly = false;

        try
        {
            _values.Clear();
            _selectedValues.Clear();

            // Work with a copy so Cancel cannot modify
            // the Attribute's existing selection.
            if (SelectedValues is not null)
            {
                _selectedValues.UnionWith(SelectedValues);
            }

            _values.AddRange(
                await MetadataService.GetValuesAsync(AttributeName));
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task Cancel()
    {
        _wasVisible = false;
        await CancelRequested.InvokeAsync();
    }

    private async Task Ok()
    {
        if (_selectedValues.Count == 0)
        {
            return;
        }

        _wasVisible = false;
        await OkRequested.InvokeAsync([.. _selectedValues]);
    }

    private void ToggleValue(string value, bool selected)
    {
        if (selected)
        {
            _selectedValues.Add(value);
        }
        else
        {
            _selectedValues.Remove(value);
        }
    }

    private void ToggleRow(string value)
    {
        if (!_selectedValues.Add(value))
        {
            _selectedValues.Remove(value);
        }
    }

    private void AddAll()
    {
        // Only operate on values visible through the filter.
        foreach (var value in FilteredValues)
        {
            _selectedValues.Add(value.Value);
        }
    }

    private void ClearAll()
    {
        // With no filter, retain the original Clear All behaviour.
        if (string.IsNullOrWhiteSpace(_searchText))
        {
            _selectedValues.Clear();
            return;
        }

        // Preserve selections outside the current filter.
        foreach (var value in FilteredValues)
        {
            _selectedValues.Remove(value.Value);
        }
    }

    private void ClearSearch()
    {
        _searchText = "";
    }

    private IEnumerable<ValueDefinition> FilteredValues
    {
        get
        {
            // Show Selected overrides search, allowing users
            // to review their complete selection.
            if (_showSelectedOnly)
            {
                return _values.Where(v =>
                    _selectedValues.Contains(v.Value));
            }

            if (string.IsNullOrWhiteSpace(_searchText))
            {
                return _values;
            }

            var search = _searchText.Trim();

            return _values.Where(v =>
                v.Value.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ||
                (v.Description?.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ?? false));
        }
    }

    private void SortBy(string column)
    {
        if (_sortColumn == column)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumn = column;
            _sortAscending = true;
        }
    }

    private IEnumerable<ValueDefinition> SortedValues
    {
        get
        {
            var comparer = StringComparer.Create(
                CultureInfo.CurrentCulture,
                CompareOptions.NumericOrdering |
                CompareOptions.IgnoreCase);

            var values = FilteredValues;

            return (_sortColumn, _sortAscending) switch
            {
                ("Value", true) =>
                    values.OrderBy(v => v.Value, comparer),

                ("Value", false) =>
                    values.OrderByDescending(v => v.Value, comparer),

                ("Description", true) =>
                    values.OrderBy(v => v.Description, comparer),

                ("Description", false) =>
                    values.OrderByDescending(v => v.Description, comparer),

                ("Tally", true) =>
                    values.OrderBy(v => v.Tally),

                ("Tally", false) =>
                    values.OrderByDescending(v => v.Tally),

                _ => values
            };
        }
    }

    // Split text into matching and non-matching segments.
    // Razor renders each segment as encoded text, avoiding
    // the need to generate HTML strings.
    private IEnumerable<(string Text, bool IsMatch)> HighlightParts(
        string? text)
    {
        text ??= "";

        var search = _searchText.Trim();

        if (search.Length == 0)
        {
            yield return (text, false);
            yield break;
        }

        var position = 0;

        while (position < text.Length)
        {
            var match = text.IndexOf(
                search,
                position,
                StringComparison.OrdinalIgnoreCase);

            if (match < 0)
            {
                yield return (text[position..], false);
                yield break;
            }

            if (match > position)
            {
                yield return (
                    text[position..match],
                    false);
            }

            yield return (
                text.Substring(match, search.Length),
                true);

            position = match + search.Length;
        }
    }

    private void ToggleShowSelected()
    {
        _showSelectedOnly = !_showSelectedOnly;
    }

    private string SelectedTally =>
        _values
            .Where(v => _selectedValues.Contains(v.Value))
            .Sum(v => v.Tally)
            .ToString("N0");
}