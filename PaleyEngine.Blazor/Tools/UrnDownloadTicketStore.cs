using System.Collections.Concurrent;

namespace PaleyEngine.Blazor.Tools;

/// <summary>
/// Manages short-lived tickets for downloading URNs.
///
/// Blazor Server maintains the user's DesignerSession inside
/// an interactive circuit.
///
/// A browser download, however, is a separate HTTP request.
/// It cannot directly access that circuit's DesignerSession.
///
/// A download ticket bridges the two requests without exposing
/// the session identifier in the download URL.
/// </summary>
public sealed class UrnDownloadTicketStore
{
    // Tickets are valid for five minutes.
    // This gives the browser time to start the download.
    private static readonly TimeSpan TicketLifetime =
        TimeSpan.FromMinutes(5);

    // ConcurrentDictionary allows multiple Blazor sessions
    // and HTTP requests to access the store safely.
    //
    // The key is the random ticket identifier.
    // The value identifies the query to export.
    private readonly ConcurrentDictionary<Guid, UrnDownloadTicket>
        _tickets = new();

    /// <summary>
    /// Creates a temporary download ticket for a query.
    ///
    /// The returned identifier can be included in a browser URL.
    /// The session identifier itself remains on the server.
    /// </summary>
    public Guid Create(Guid queryId, Guid sessionId)
    {
        if (queryId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid query identifier is required.",
                nameof(queryId));
        }

        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid session identifier is required.",
                nameof(sessionId));
        }

        // Remove expired tickets so abandoned downloads
        // don't accumulate indefinitely.
        RemoveExpiredTickets();

        // Generate an unpredictable identifier.
        var ticketId = Guid.NewGuid();

        var ticket = new UrnDownloadTicket(
            queryId,
            sessionId,
            DateTimeOffset.UtcNow.Add(TicketLifetime));

        if (!_tickets.TryAdd(ticketId, ticket))
        {
            throw new InvalidOperationException(
                "Could not create a unique download ticket.");
        }

        return ticketId;
    }

    /// <summary>
    /// Attempts to retrieve and consume a download ticket.
    ///
    /// A ticket can only be consumed once.
    /// Expired or unknown tickets are rejected.
    /// </summary>
    public bool TryConsume(
        Guid ticketId,
        out UrnDownloadTicket? ticket)
    {
        ticket = null;

        if (ticketId == Guid.Empty)
        {
            return false;
        }

        // TryRemove is atomic.
        //
        // If two requests attempt to use the same ticket,
        // only one can successfully remove it.
        if (!_tickets.TryRemove(ticketId, out var stored))
        {
            return false;
        }

        // The ticket has already been removed.
        // Even an expired ticket cannot be reused.
        if (stored.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return false;
        }

        ticket = stored;

        return true;
    }

    /// <summary>
    /// Removes tickets whose expiry time has passed.
    /// </summary>
    private void RemoveExpiredTickets()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in _tickets)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                _tickets.TryRemove(
                    entry.Key,
                    out _);
            }
        }
    }
}

/// <summary>
/// Identifies the cached query result associated with
/// a browser download request.
/// </summary>
public sealed record UrnDownloadTicket(
    Guid QueryId,
    Guid SessionId,
    DateTimeOffset ExpiresAt);