---
### `04-external-apis.md`

```markdown

# External APIs & List Storage

## Typed HttpClients
- `LlamaClient`: `POST /v1/chat/completions` against `Llama:BaseUrl`; extracts `choices[0].message.content`.
- `SearchApiClient`: `GET /products/search?q={encodedQuery}` against `Apis:SearchBaseUrl`; returns product entities with `id`, `title`, `images`, and `packaging`.
- `ShoppingListApiClient`: `GET /lists/{encodedListId}` to retrieve existing items, then one `PATCH /lists/{encodedListId}` with all validated product models (`id`, `title`, `images`, and `packaging`) in `items`.
