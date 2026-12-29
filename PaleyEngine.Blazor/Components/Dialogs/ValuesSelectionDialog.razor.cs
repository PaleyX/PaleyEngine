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

    private string _sortColumn = "Value";
    private bool _sortAscending = true;

    protected override async Task OnParametersSetAsync()
    {
        if (!Visible || _wasVisible)
        {
            return;
        }

        _wasVisible = true;
        IsLoading = true;

        try
        {
            _values.Clear();
            _selectedValues.Clear();

            // Restore the Attribute's existing selections.
            // Copy them so Cancel cannot modify the original.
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
        foreach (var value in _values)
        {
            _selectedValues.Add(value.Value);
        }
    }

    private void ClearAll()
    {
        _selectedValues.Clear();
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
                System.Globalization.CultureInfo.CurrentCulture,
                System.Globalization.CompareOptions.NumericOrdering |
                System.Globalization.CompareOptions.IgnoreCase);

            return (_sortColumn, _sortAscending) switch
            {
                ("Value", true) =>
                    _values.OrderBy(v => v.Value, comparer),

                ("Value", false) =>
                    _values.OrderByDescending(v => v.Value, comparer),

                ("Description", true) =>
                    _values.OrderBy(v => v.Description, comparer),

                ("Description", false) =>
                    _values.OrderByDescending(v => v.Description, comparer),

                ("Tally", true) =>
                    _values.OrderBy(v => v.Tally),

                ("Tally", false) =>
                    _values.OrderByDescending(v => v.Tally),

                _ => _values
            };
        }
    }

    private string SelectedTally =>
        _values
            .Where(v => _selectedValues.Contains(v.Value))
            .Sum(v => v.Tally)
            .ToString("N0");
}