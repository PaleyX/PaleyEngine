# PaleyEngine

PaleyEngine is an experimental, high-performance bitmap query engine and visual query platform built with modern C# and .NET.

It combines a bitmap-based counting engine, an ASP.NET Core API, persistent storage, and a browser-based visual designer. The project is a personal, non-commercial exercise in software design, performance engineering, and learning, rather than a production-ready product.

## Origins and purpose

PaleyEngine revisits ideas from earlier bitmap counting systems, particularly ListKnife and OmniCount. It is not intended as a direct recreation. Instead, it explores how their strengths, especially fast selection counts and approachable visual query construction, can be developed using current technologies.

The project aims to:

- Explore efficient bitmap-based selection, combination and counting over large datasets.
- Build a visual query interface usable without knowledge of query languages.
- Experiment with modern .NET, Blazor, ASP.NET Core and .NET Aspire.
- Keep the engine, API, persistence and UI responsibilities distinct.
- Use automated tests to support incremental development and refactoring.

## Solution architecture

### PaleyEngine

The core query engine, responsible for bitmap-based selection and counting, logical query composition, and processing reusable query elements. Performance and correctness are central concerns.

### PaleyEngine.Api

An ASP.NET Core interface to the engine. It exposes query execution and metadata operations and supports the UI without requiring callers to use the visual designer.

### StorageManager

SQLite-backed persistence for database-related information and saved objects. The engine owns query semantics and bitmap processing; storage is responsible for persistence.

### PaleyEngine.Blazor

An interactive Blazor Server application providing the visual Designer, Profiles, saved-object interactions and query execution controls.

### .NET Aspire AppHost

Coordinates the application during local development and provides an environment for observing its services, including structured logs.

### Test projects

The solution includes unit and regression tests, API integration tests and Playwright end-to-end tests for the browser UI.

## Current capabilities

### Visual query design

- Nested AND, OR and NOT logic boxes.
- Attribute selection with editable values.
- Repositioning, resizing, z-ordering and drag-and-drop between nested canvases.
- Library and Snapshot references as query inputs.
- Context menus and dialogs for common Designer operations.
- A unified Designer node collection using a flat union of supported node types.

### Query execution

- Bitmap-based query execution and selection counts.
- Database-defined query filters.
- Query results reporting universe, selection and execution duration.
- Export of selected URNs when the current query result is valid.

### Reusable query objects

**Libraries** preserve reusable query logic. **Snapshots** preserve the results of executed queries using compressed bitmap data and can be used as inputs to subsequent queries.

### Profiles

Profiles display attribute-level distributions and counts for a query result. Multiple attribute groups can be added, collapsed, sorted, removed and refreshed.

Profile results deliberately remain visible as historical results when the Designer logic or query result changes. Refreshing is explicit rather than automatic, supporting iterative what-if analysis without silently replacing earlier figures.

### Rolling Activity

A compact, timestamped activity panel records useful session events, beginning with query results and their filter, selection, universe and duration. Messages can be presented as ordinary information, highlights or errors.

The lower workspace panel is vertically resizable and is designed to accommodate future views such as Splits. The existing status bar continues to show the current state.

## Development approach

PaleyEngine is developed incrementally: make a focused change, build, run the relevant tests, then proceed. Automated tests help protect query semantics, saved-object behaviour and UI interactions while the architecture evolves.

The project favours composable components, clear ownership of state, portable code, and useful comments explaining non-obvious decisions. Refactoring is driven by experience rather than treated as an end in itself.

## Areas for future exploration

- Splits and crosstab analysis.
- Further improvements to workspace density and laptop usability.
- Continued profiling and bitmap-performance experimentation.
- Additional activity messages as their practical value becomes apparent.
- External programmatic query generation and execution through the API.

These are directions for exploration, not a promised roadmap.

## Project status

PaleyEngine remains an active personal research and development project. Its interfaces, storage formats and architecture may change as ideas are tested and refined. It should not currently be treated as a production-ready database platform.

## Licence

PaleyEngine is moving to the **PolyForm Noncommercial License 1.0.0**.

The project is publicly available for personal study, experimentation,
research and other permitted non-commercial purposes.

Under this licence, users may use, modify and redistribute the software
for permitted non-commercial purposes, subject to the licence conditions.

Commercial use requires separate permission from the copyright holder.

See [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0)
for the complete terms.

**Licence transition:** Until `LICENSE.txt` is replaced, the repository
remains MIT-licensed. Earlier versions published under MIT retain
their original licensing permissions.

For commercial licensing enquiries, please contact the project owner.
