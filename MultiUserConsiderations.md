# PaleyEngine: Multi-User and Multi-Instance Considerations

## Purpose

Record considerations for running PaleyEngine with multiple users and, potentially, multiple instances of its Blazor application. These are **future design considerations**, not requirements for the current personal, single-instance deployment.

## Current architecture

- `PaleyEngine.Blazor` runs as a Blazor Server application.
- `DesignerSession` is scoped to an interactive Blazor circuit and holds its session identifier.
- `PaleyEngine.Api` caches query results by session and query identifiers, allowing profiling and URN export without rerunning the query.
- `UrnDownloadTicketStore` is proposed as a singleton in the Blazor application. It stores short-lived, single-use download tickets in a `ConcurrentDictionary`.
- Each ticket associates a query ID with a session ID, allowing a separate browser download request to retrieve the appropriate cached result without putting the session ID in the download URL.

A singleton is shared by requests and circuits **within one application process**. It is not shared across separate processes or containers.

## Multiple users versus multiple instances

**Multiple users** can use one running Blazor application instance. Their circuit-scoped `DesignerSession` objects are separate, while the singleton ticket store is shared. Ticket creation and consumption therefore need to be thread-safe and tickets must refer to the correct session and query.

**Multiple instances** means running two or more copies of `PaleyEngine.Blazor`, often behind a load balancer for capacity or resilience. Each copy has its own memory, singleton services and ticket dictionary.

### Example failure scenario

1. A user is connected to Blazor instance A.
2. The user requests URN export; instance A creates a ticket in its in-memory store.
3. The browser makes a separate HTTP request to download the file.
4. A load balancer routes that request to instance B.
5. Instance B cannot find the ticket because it exists only in instance A's memory.

The API being in a separate container is **not itself** this problem. The issue arises when there are multiple Blazor processes that need to access the same ticket state.

## Possible future approaches

### Shared ticket store

Store tickets in a shared system, such as Redis or a database, accessible to all Blazor instances. Ticket consumption must remain atomic so a ticket cannot be used twice. Expiry, cleanup and access controls must still be enforced.

### Instance-affinity routing

Configure routing so related browser requests reach the same Blazor instance. This may help, but introduces operational dependencies and does not remove the need to consider instance failure or restart.

### Other state to review

Scaling beyond one instance would also warrant reviewing:

- **API query-result cache:** if API instances multiply, a query cached in one process may not be available to another. Sharing ticket state alone will not solve this.
- **Blazor circuits:** circuit lifetime, reconnection and routing must be considered independently of download requests.
- **Security:** download tickets are bearer credentials. Use unpredictable identifiers, short expiry, one-time consumption, HTTPS and appropriate access controls. Avoid logging full ticket values.
- **Resource limits:** large URN exports should remain streamed and cancellable; consider concurrency limits and the effect of long downloads on server resources.
- **Restarts:** in-memory tickets disappear on restart; a download already in progress may also be interrupted.

## Current decision

**Keep the implementation simple for now.** Use the in-memory `UrnDownloadTicketStore` singleton for the current single-instance Blazor deployment. Do not introduce Redis, distributed caching, load-balancer affinity or other scaling infrastructure until a concrete deployment requirement justifies it.

## Trigger for revisiting

Reassess this design before deploying multiple Blazor or API instances, or when real multi-user load and availability requirements demand it. At that point, test ticket creation and consumption across instances, session isolation, cached-result availability, expiry, retries and interrupted downloads.
