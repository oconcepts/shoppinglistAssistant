---

# System Architecture

## Goal
Expose `POST /api/list/run` through a thin ASP.NET Core Minimal API endpoint. The RunList feature plans the requested changes, validates products, batches additions, and returns a localized confirmation.

## Structure and Boundaries
- The solution remains a single .NET 10 API project, organized with Clean Architecture dependency direction and feature-first folders rather than separate layer projects.
- `Features/RunList` owns the endpoint contract, handler, planning and execution logic, and outbound ports.
- `Domain/Catalog` contains product concepts independent of HTTP and service configuration.
- `Infrastructure` implements the feature ports for LLM, product search, and shopping-list APIs, and owns configuration and dependency registration.
- `Program.cs` is the composition root: it registers Infrastructure and the RunList feature, then maps the feature endpoint.
- There is no MediatR, event bus, or `skills/` loader.
- Do not use RAG/vector search as the source of truth for user lists or mutations.

## Component Flow
Client -> RunList endpoint -> RunList handler -> PlannerAgent -> ILlmClient -> llama-server
                                                -> ExecutorAgent -> ISearchApiClient
                                                                  -> IShoppingListApiClient
                                                -> ResponseMessageGenerator -> ILlmClient -> llama-server
                                                -> RunResponse (message, response, action links)
