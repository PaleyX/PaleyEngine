# PaleyEngine

PaleyEngine is an experimental bitmap database and visual query platform written in modern C# and .NET.

The project explores high-performance bitmap-based querying, visual query design, metadata-driven filtering, and modern application architecture. It also serves as a personal testbed for investigating new technologies, design ideas, and approaches to building tools for non-technical users.

## Why PaleyEngine Exists

The ideas behind PaleyEngine have their roots in several earlier systems, most notably ListKnife, a bitmap-based query engine and visual query designer used for large-scale marketing database analysis.

Rather than recreating those systems directly, PaleyEngine aims to revisit many of the underlying concepts using current technologies and development techniques.

The primary goals are:

- Investigate bitmap-based query processing on modern hardware
- Explore contemporary .NET development practices
- Build a modern visual query designer
- Provide a platform for experimentation and learning
- Create a maintainable foundation for future development

## Current Solution Structure

### PaleyEngine

The core bitmap engine.

Responsibilities include:

- Bitmap storage
- Query execution
- Result generation
- Query composition
- Core engine experimentation

### PaleyEngine.Api

ASP.NET Core API exposing engine functionality.

Responsibilities include:

- Query execution endpoints
- Metadata access
- Future persistence and administration endpoints
- Integration between the user interface and the engine

### PaleyEngine.Blazor

Browser-based visual query designer built using Blazor Server.

Current capabilities include:

- Logic box creation
- Selection and z-ordering
- Mouse-driven movement
- Four-corner resizing
- Pointer capture support
- Box deletion and management
- Interactive query canvas

The long-term goal is to enable construction of complex logical query structures entirely through direct manipulation of visual elements.

### AppHost

.NET Aspire orchestration project.

Responsibilities include:

- Local development startup
- Coordinated execution of services
- Simplified development environment
- Future multi-service orchestration

## Current Development Focus

The current focus is the query designer.

Near-term objectives include:

- Canvas boundary management
- Resize edge clamping
- Structural drag-and-drop
- Parent-child logic nesting
- Metadata integration
- Attribute-based query construction

These features will establish the foundations for building complete visual queries.

## Long-Term Vision

PaleyEngine aims to combine:

- A fast bitmap query engine
- Rich metadata support
- A visual query designer
- Modern .NET technologies
- An intuitive user experience

The ultimate objective is to allow users to build sophisticated logical queries visually, without needing to understand query languages or database internals.

## Project Status

PaleyEngine is an active experimental project and should currently be regarded as a development and learning platform rather than a production-ready database system.

The repository is expected to evolve significantly as ideas are explored, tested and refined.

## License

See LICENSE.txt for licensing information.