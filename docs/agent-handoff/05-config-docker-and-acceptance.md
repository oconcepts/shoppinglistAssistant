---

### `05-config-docker-and-acceptance.md`

```markdown
# Configuration, Local LLM & Acceptance Criteria

## Configuration Keys (`appsettings.json` / env vars)
- `Llama:BaseUrl` (default `http://localhost:8080`)
- `Llama:Model` (default `qwen3.5`)
- `Apis:SearchBaseUrl`
- `Apis:ItemsBaseUrl`
- `Web:BaseUrl` (default `https://app.example.com`)

## Docker Compose Expectation
- One `llama-server` container serving Qwen 3.5 on an internal network (`8080`), with `/health` healthcheck.
- One .NET API container depending on `llama-server` healthy state.

## Acceptance Tests (Must Pass)
1. `search_product` calls `SearchApiClient` once and returns `ok: true` + `/search?q=...` link.
2. `get_items_in_list` calls `ShoppingListApiClient` once and returns `ok: true` + `/lists/{listId}` link.
3. `add_item_in_list` calls `ShoppingListApiClient` once and returns `ok: true` + `/lists/{listId}` link, and fails cleanly (`ok: false, link: null`) when `item` is blank.
4. Markdown-wrapped JSON from `PlannerAgent` parses cleanly; invalid JSON returns `[]`.
5. Request cancellation aborts with `OperationCanceledException` rather than `ok: false`.
