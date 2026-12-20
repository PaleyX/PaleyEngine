using Microsoft.AspNetCore.Components;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Services;

namespace PaleyEngine.Blazor.Components;

public partial class ValuesSelectionDialog
{
    [Inject]
    private MetadataService MetadataService
    {
        get;
        set;
    } = null!;

    [Parameter]
    public bool Visible { get; set; }

    [Parameter]
    public string AttributeName { get; set; } = "";

    [Parameter]
    public EventCallback CancelRequested { get; set; }

    [Parameter]
    public EventCallback<List<string>> OkRequested
    {
        get;
        set;
    }

    private readonly List<ValueDefinition> _values = [];

    private readonly HashSet<string> _selectedValues = [];

    private bool IsLoading;
    private bool _wasVisible;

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

            _values.AddRange(
                await MetadataService.GetValuesAsync(
                    AttributeName));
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

        await OkRequested.InvokeAsync(
            [.. _selectedValues]);
    }

    private void ToggleValue(
        string value,
        bool selected)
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

    private string SelectedTally =>
        _values
            .Where(v => _selectedValues.Contains(v.Value))
            .Sum(v => v.Tally)
            .ToString("N0");
}