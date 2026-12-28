namespace PaleyEngine.Api.Snapshots;

/// <summary>
/// Request to save an executed query result as a Snapshot.
/// </summary>
public sealed record SaveSnapshotRequest(
    string Name,
    string Definition,
    string? Notes,
    Guid QueryId);