# Shopping Assistant

Shopping Assistant is a .NET 10 API that turns natural-language requests into shopping-list updates. It uses llama.cpp to interpret requests, select products from search results, validate them against the current list, and generate a concise response.

## Architecture

The solution follows a Clean Architecture-inspired, vertical-slice structure within a single API project:

- `Domain/Catalog` contains the `Product` entity shared by the feature and adapters.
- `Features/RunList` owns the run-list use case:
  - `Endpoint` validates and maps the HTTP request.
  - `Handler` coordinates planning, execution, and response generation.
  - `Planning` defines the planner and LLM ports and implements request planning and product validation.
  - `Execution` defines external API ports and executes selected product additions.
- `Infrastructure` implements the LLM, product-search, and shopping-list HTTP clients and binds configuration.
- `ShoppingAssistant.UnitTests` tests feature logic and infrastructure clients; `ShoppingAssistant.IntegrationTests` tests the HTTP endpoint and use-case flow.

`Program.cs` composes the feature and infrastructure services. Feature code depends on interfaces for external services; infrastructure provides their implementations.

## Use cases

- **Add one or more products:** The planner extracts add actions from the request. For each action, the executor searches for products, retrieves the current list, and asks the planner to select a search result and check whether it is already listed. Selected products are sent to the shopping-list API in one batch.
- **Avoid adding an existing product:** If validation reports that a selected product is already in the list, the executor does not issue the update.
- **Handle unsupported or unsuccessful requests:** Unsupported requests produce no add actions. Failed selection or update actions are returned in `outcomes`.
- **Return a useful result:** `message` preserves the caller's original text. `response` is generated from the products actually added, and successful outcomes include a shopping-list deep link.

## API

`POST /api/list/run`

Request:

```json
{
  "listId": "lst-42",
  "message": "add milk"
}
```

The response contains the original `listId` and `message`, a generated `response`, and an `outcomes` array. Requests with an empty `listId` or `message` receive `400 Bad Request`.

The search service is expected to expose `GET /products/search?q={query}` and return products with `id`, `title`, `images`, and `packaging`. The shopping-list service is expected to expose `GET /lists/{listId}` and `PATCH /lists/{listId}`; updates send an `{ "items": [...] }` body containing the selected product entities.

## Run with Docker Compose

The default Compose setup runs the API, llama.cpp, and a MockServer configured with sample search and list responses. The first run downloads the configured model.

```mermaid
flowchart LR
    Client -->|"HTTP :8081"| API
    API -->|"Private network · LLM requests :8080"| Llama["llama.cpp server"]
    API -->|"Product search and list requests :1080"| MockServer["MockServer"]
    ModelDownloader["Model downloader"] -->|"Downloads model"| ModelVolume[("llama-models volume")]
    ModelVolume -->|"Provides model file"| Llama
    Expectations["mockserver/expectations.json"] -->|"Initializes responses"| MockServer
```

The API is exposed to the host on port `8081`; it sends language-model requests to llama.cpp over a private network shared only by those two services, and product-search and shopping-list requests to MockServer. The llama.cpp port is not published to the host. The model downloader stores the configured model in the shared `llama-models` volume, which llama.cpp reads. MockServer loads its sample responses from `mockserver/expectations.json`.

```sh
docker compose up --build
```

By default, the API is available at `http://localhost:8081`. The Compose configuration can be adjusted through `.env`; in particular, `LLAMA_MODEL_URL` controls the model download.

### Debug the API locally

For host-based debugging, the VS Code launch task starts llama.cpp and MockServer with the debug Compose override, then launches the API under the debugger. This override publishes llama.cpp on `127.0.0.1:8080` and opens its Compose network; the API uses the local service URLs configured in `.vscode/launch.json`.

To start these dependencies manually instead, run:

```sh
docker compose --env-file .env -f docker-compose.yml -f docker-compose.debug.yml up --detach --wait llama-server mockserver
```

The isolated default setup remains available with `docker compose up --build`; it does not publish llama.cpp to the host.

## Test

Requires the .NET 10 SDK:

```sh
dotnet test ShoppingAssistant.slnx
```
