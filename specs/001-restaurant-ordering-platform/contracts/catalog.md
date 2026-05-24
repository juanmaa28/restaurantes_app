# Catalog API Contract

**Context**: Catalog
**Base path**: `/api/catalog`
**Auth**: Bearer token (Identity-issued). Read endpoints are open to any authenticated user;
write endpoints require `Catalog.ManageMenu` permission **and** ownership of the target
restaurant.

All endpoints return `application/json`. Errors use RFC 7807 ProblemDetails.

---

## Restaurants

### `POST /api/catalog/restaurants`
Create a restaurant. Requires `PlatformAdministrator` role.
- **Request**: `{ "name": string, "ownerUserId": guid }`
- **201**: `{ "id": guid, "name": string, "ownerUserId": guid, "isActive": true }`
- **400**: validation failure.

### `GET /api/catalog/restaurants/{restaurantId}`
Read a restaurant's summary.
- **200**: as above.
- **404**: unknown restaurant.

---

## Menus

### `GET /api/catalog/restaurants/{restaurantId}/menu`
Read the published menu (visible to any caller; only `Available` products listed).
- **200**:
  ```json
  {
    "restaurantId": "guid",
    "categories": [
      {
        "id": "guid",
        "name": "string",
        "displayOrder": 0,
        "products": [
          { "id": "guid", "name": "string", "description": "string", "price": { "amount": 12.50, "currency": "USD" } }
        ]
      }
    ]
  }
  ```

### `POST /api/catalog/restaurants/{restaurantId}/categories`
Create a category. Requires `Catalog.ManageMenu` for the target restaurant.
- **Request**: `{ "name": string, "displayOrder": int }`
- **201**: `{ "id": guid, "name": string, "displayOrder": int }`
- **403**: not your restaurant.
- **409**: duplicate category name in this menu.

### `PUT /api/catalog/restaurants/{restaurantId}/categories/{categoryId}`
Rename / reorder. Same auth rules.
- **204** on success; **409** on duplicate-name conflict.

### `DELETE /api/catalog/restaurants/{restaurantId}/categories/{categoryId}`
- **204** on success; **404** if missing; **409** if category contains products (must empty first).

---

## Products

### `POST /api/catalog/restaurants/{restaurantId}/categories/{categoryId}/products`
- **Request**: `{ "name": string, "description": string?, "price": { "amount": decimal, "currency": "USD" } }`
- **201**: `{ "id": guid, ... }`
- **400**: `price.amount <= 0`, missing name, etc.
- **403**: not your restaurant.
- **409**: duplicate product name within the category.

### `PUT /api/catalog/restaurants/{restaurantId}/products/{productId}`
Update name/description/price. Price changes do NOT affect existing orders (snapshot semantics).
- **204** on success.

### `PATCH /api/catalog/restaurants/{restaurantId}/products/{productId}/availability`
Toggle availability without deleting.
- **Request**: `{ "availability": "Available" | "Unavailable" }`
- **204** on success.

### `DELETE /api/catalog/restaurants/{restaurantId}/products/{productId}`
- **204** on success; **404** if missing.

---

## Status codes summary

- `200 OK` — successful read.
- `201 Created` — resource created; `Location` header set.
- `204 No Content` — successful mutation with no body.
- `400 Bad Request` — input validation (FluentValidation pipeline behavior).
- `401 Unauthorized` — missing/invalid bearer token.
- `403 Forbidden` — authenticated but lacks permission or ownership.
- `404 Not Found` — unknown resource.
- `409 Conflict` — domain rule violation (duplicate, optimistic concurrency, etc.).
