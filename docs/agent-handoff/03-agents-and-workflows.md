---
### `03-agents-and-workflows.md`

```markdown
# Agents & Orchestration Rules

## PlannerAgent
- Calls `LlamaClient.ChatAsync` with `temperature = 0.0`.
- System prompt instructs JSON-only output matching `PlanResult`.
- Strip optional markdown fences (` ```json ` / ` ``` `) before `JsonSerializer.Deserialize`.
- On malformed/empty JSON or unsupported output, return an empty list (`[]`) rather than throwing 500.

## ExecutorAgent
- Execute `PlannedAction` items **sequentially** (preserves ordering and avoids saturating a single `llama-server` slot).
- For add actions, search each requested product, match exact titles locally and validate only non-exact matches, retrieve the shopping list once, then send all validated `Product` instances in a single list update.
- Keep `RunResponse.Message` as the original user request. After execution, use `ResponseMessageGenerator` with llama.cpp to produce `RunResponse.Response` from the actual added titles.
- Use the `ISearchApiClient` and `IShoppingListApiClient` ports; Infrastructure supplies the HTTP adapters.
- Propagate `CancellationToken` to every async call; do not swallow `OperationCanceledException`.
- Convert non-cancellation exceptions into failed action outcomes.
- Return the shopping-list deeplink in each successful action outcome's `Link`; failed outcomes have no link.

## LinkBuilder Rules
- `search_product` -> `{WebBaseUrl}/search?query={Uri.EscapeDataString(userInput)}`
- `get_items_in_list` -> `{WebBaseUrl}/lists/{Uri.EscapeDataString(listId)}`
- `add_item_in_list` -> `{WebBaseUrl}/lists/{Uri.EscapeDataString(listId)}`
- Unknown/failed action -> `null`
