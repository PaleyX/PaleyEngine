using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PaleyEngine.Blazor.Designer;
using PaleyEngine.Blazor.Models;
using PaleyEngine.Blazor.Models.Activities;
using PaleyEngine.Blazor.Services;
using PaleyEngine.Blazor.Tools;

namespace PaleyEngine.Blazor.Components;

public partial class ProfilesPanel
{
    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private DesignerSession DesignerSession
    {
        get;
        set;
    } = null!;

    [Inject]
    private ProfileService ProfileService
    {
        get;
        set;
    } = null!;

    [Inject]
    private ILogger<ProfilesPanel> Logger { get; set; } = null!;

    [Inject]
    private ActivityLog ActivityLog { get; set; } = null!;

    // Move the contents of the existing
    // @code block here, unchanged.
    [Parameter]
    public QueryExecutionResult? QueryResult { get; set; }

    [Parameter]
    public string CurrentSignature { get; set; } = "";

    private readonly List<ProfileGroup> _groups = [];

    private string? _error;
    private bool _isLoading;
    private Guid? _pendingScrollId;

    private string? _sortColumn;
    private int _sortDirection;

    private readonly int[] _columnWidths =
    [
        65,   // Value
        250,  // Description
        90,   // Universe
        90,   // Selection
        110,  // % Universe
        110,  // % Selection
        75,   // Index
        140   // ZScore
    ];

    private int TotalColumnWidth =>
        _columnWidths.Sum();

    private bool IsDesignerStale =>
        QueryResult is not null &&
        CurrentSignature != QueryResult.Signature;

    private bool IsStale(ProfileGroup group)
    {
        return QueryResult is null ||
               group.QueryId != QueryResult.QueryId ||
               IsDesignerStale;
    }

    private void SortBy(string column)
    {
        if (_sortColumn != column)
        {
            _sortColumn = column;
            _sortDirection = 1;
            return;
        }

        _sortDirection = (_sortDirection + 1) % 3;

        if (_sortDirection == 0)
        {
            _sortColumn = null;
        }
    }

    private string SortIndicator(string column)
    {
        if (_sortColumn != column)
        {
            return "";
        }

        return _sortDirection == 1
            ? "ascending"
            : "descending";
    }

    private IEnumerable<ProfileRow> GetSortedItems(
        ProfileGroup group)
    {
        var items = group.Rows.AsEnumerable();

        if (_sortColumn is null)
        {
            return items;
        }

        var comparer = StringComparer.Create(
            System.Globalization.CultureInfo.CurrentCulture,
            System.Globalization.CompareOptions.NumericOrdering |
            System.Globalization.CompareOptions.IgnoreCase);

        if (_sortColumn == "Value")
        {
            return _sortDirection == 1
                ? items.OrderBy(x => x.Value, comparer)
                : items.OrderByDescending(
                    x => x.Value, comparer);
        }

        if (_sortColumn == "Description")
        {
            return _sortDirection == 1
                ? items.OrderBy(x => x.Description)
                : items.OrderByDescending(x => x.Description);
        }

        double SortValue(ProfileRow item)
        {
            return _sortColumn switch
            {
                "Universe" => item.Universe,
                "Selection" => item.Selection,
                "UniversePct" => item.UniversePct,
                "SelectionPct" => item.SelectionPct,
                "Index" => item.Index,
                "ZScore" => item.ZScore,
                _ => 0
            };
        }

        return _sortDirection == 1
            ? items.OrderBy(SortValue)
            : items.OrderByDescending(SortValue);
    }

    private void ToggleGroup(ProfileGroup group)
    {
        group.IsExpanded = !group.IsExpanded;
    }

    private void RemoveGroup(ProfileGroup group)
    {
        _groups.Remove(group);
    }

    /// <summary>
    /// Clears all displayed Profile groups without affecting
    /// the Designer or the current query result.
    /// </summary>
    public void ClearProfiles()
    {
        if (_isLoading)
        {
            return;
        }

        _groups.Clear();

        _error = null;
        _pendingScrollId = null;

        _sortColumn = null;
        _sortDirection = 0;

        StateHasChanged();
    }

    public async Task ProfileAttributeAsync(
        string attributeName)
    {
        if (QueryResult is null ||
            _isLoading ||
            IsDesignerStale)
        {
            return;
        }

        _error = null;

        try
        {
            _isLoading = true;
            await InvokeAsync(StateHasChanged);

            var queryId = QueryResult.QueryId;

            var result =
                await ProfileService.GetProfileAsync(
                    queryId,
                    attributeName,
                    DesignerSession.SessionId);

            var existing =
                _groups.FirstOrDefault(
                    g => g.AttributeName == attributeName);

            if (existing is not null)
            {
                _groups.Remove(existing);
            }

            var group = new ProfileGroup(
                attributeName,
                queryId,
                result,
                QueryResult.Universe,
                QueryResult.Selection);

            group.CalculateBarRanges();

            _groups.Add(group);

            _pendingScrollId = group.Id;
        }
        catch (Exception ex)
        {
            _error = ex.Message;
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    public async Task RefreshProfilesAsync()
    {
        if (QueryResult is null ||
            IsDesignerStale ||
            _isLoading)
        {
            return;
        }

        var attributes = _groups
            .Select(group => group.AttributeName)
            .ToList();

        _groups.Clear();

        foreach (var attribute in attributes)
        {
            await ProfileAttributeAsync(attribute);
        }
    }

    protected override async Task OnAfterRenderAsync(
        bool firstRender)
    {
        if (_pendingScrollId is null)
        {
            return;
        }

        var id = _pendingScrollId.Value;
        _pendingScrollId = null;

        try
        {
            await using var module =
                await JS.InvokeAsync<IJSObjectReference>(
                    "import",
                    "./js/profileScroll.js");

            await module.InvokeVoidAsync(
                "scrollToProfile",
                $"profile-{id:N}");
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogWarning(
                ex,
                "Browser disconnected while scrolling to a profile.");
        }
        catch (JSException ex)
        {
            Logger.LogWarning(
                ex,
                "JavaScript error while scrolling to a profile.");

            ActivityLog.Add(
                "Unable to scroll to the new profile.",
                ActivityType.Error);
        }
    }


    private static double BarWidth(
        double magnitude,
        double maximum)
    {
        if (maximum <= 0)
        {
            return 0;
        }

        return Math.Clamp(
            magnitude / maximum * 100.0,
            0,
            100);
    }

    private static double IndexBarWidth(double index)
    {
        return Math.Clamp(
            index / 5.0 * 100.0,
            0,
            100);
    }

    private static string IndexBarClass(double index)
    {
        return index switch
        {
            >= 1.20 => "index-high",
            <= 0.80 => "index-low",
            _ => "index-normal"
        };
    }

    private sealed class ProfileGroup(
        string attributeName,
        Guid queryId,
        ProfileResultDto result,
        long universeCount,
        long selectionCount)
    {
        public string AttributeName { get; } =
            attributeName;

        public Guid QueryId { get; } = queryId;

        public ProfileResultDto Result { get; } = result;
        public List<ProfileRow> Rows { get; } = [];

        public bool IsExpanded { get; set; } = true;

        public Guid Id { get; } = Guid.NewGuid();

        private long SelectionSum { get; } =
            result.Items.Sum(x => x.Selection);

        private double _maxPositiveZScore;
        private double _maxNegativeZScore;

        public void CalculateBarRanges()
        {
            Rows.Clear();

            _maxPositiveZScore = 0;
            _maxNegativeZScore = 0;

            // First pass: determine Z-score ranges.

            foreach (var item in Result.Items)
            {
                var zScore = Stats.ZScore(
                    item.Universe,
                    item.Selection,
                    universeCount,
                    selectionCount,
                    SelectionSum);

                _maxPositiveZScore = Math.Max(
                    _maxPositiveZScore,
                    zScore);

                _maxNegativeZScore = Math.Max(
                    _maxNegativeZScore,
                    -zScore);
            }

            // Second pass: prepare the display rows.

            foreach (var item in Result.Items)
            {
                var zScore = Stats.ZScore(
                    item.Universe,
                    item.Selection,
                    universeCount,
                    selectionCount,
                    SelectionSum);

                var universePct = Stats.Percentage(
                    item.Universe,
                    universeCount);

                var selectionPct = Stats.Percentage(
                    item.Selection,
                    selectionCount);

                var index = Stats.Index(
                    item.Universe,
                    item.Selection,
                    universeCount,
                    selectionCount);

                Rows.Add(new ProfileRow
                {
                    Value = item.Value,
                    Description = item.Description,

                    Universe = item.Universe,
                    Selection = item.Selection,

                    UniversePct = universePct,
                    SelectionPct = selectionPct,

                    Index = index,
                    ZScore = zScore,

                    IndexBarWidth = IndexBarWidth(index),
                    IndexBarClass = IndexBarClass(index),

                    NegativeBarWidth = zScore < 0
                        ? BarWidth(
                            -zScore,
                            _maxNegativeZScore)
                        : 0,

                    PositiveBarWidth = zScore > 0
                        ? BarWidth(
                            zScore,
                            _maxPositiveZScore)
                        : 0
                });
            }
        }
    }

}