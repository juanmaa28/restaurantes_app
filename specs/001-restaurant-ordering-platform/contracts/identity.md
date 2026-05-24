# Identity API Contract

**Context**: Identity
**Base path**: `/api/identity`
**Auth**: Most endpoints require a bearer token. `POST /login` and `POST /register-customer`
are anonymous.

---

## Registration

### `POST /api/identity/register-customer`
Anonymous self-registration as a Customer.
- **Request**:
  ```json
  { "email": "string", "password": "string", "displayName": "string" }
  ```
- **201**: `{ "id": guid, "email": string, "displayName": string, "roles": ["Customer"] }`
- **409**: duplicate email.

### `POST /api/identity/users`
Administrative creation of any-role users (Restaurant Manager/Staff, Courier, Admin).
Requires `PlatformAdministrator`.
- **Request**:
  ```json
  {
    "email": "string",
    "password": "string",
    "displayName": "string",
    "roles": ["RestaurantManager"],
    "restaurantId": "guid?"
  }
  ```
- **201**: User representation.
- **400**: Restaurant Manager/Staff missing `restaurantId`; Courier with `restaurantId`.

---

## Authentication

### `POST /api/identity/login`
Exchange email/password for an opaque bearer token.
- **Request**: `{ "email": "string", "password": "string" }`
- **200**: `{ "token": "string", "expiresAt": "datetime", "user": { "id": guid, "displayName": string, "roles": [string] } }`
- **401**: invalid credentials.

### `POST /api/identity/logout`
Revoke the current token.
- **204**.

---

## Current user / authorization

### `GET /api/identity/me`
- **200**:
  ```json
  {
    "id": "guid",
    "email": "string",
    "displayName": "string",
    "roles": ["string"],
    "restaurantId": "guid?",
    "permissions": ["string"]
  }
  ```

### `GET /api/identity/permissions/matrix`
Read the role-permission matrix. Requires `PlatformAdministrator`.
- **200**: `{ "matrix": { "<RoleName>": ["<Permission>", ...] } }`

---

## User administration

### `GET /api/identity/users/{userId}`  — Admin or self.
### `PATCH /api/identity/users/{userId}/deactivate`  — Admin.
### `PATCH /api/identity/users/{userId}/roles`  — Admin.
- **Request**: `{ "roles": ["string"], "restaurantId": "guid?" }`

All return **204** on success unless otherwise noted.

---

## Token semantics

- Opaque, 128-bit random, base64-url encoded. Not a JWT — clients MUST treat as opaque.
- TTL: 8 hours (configurable). Sliding renewal is **not** implemented in this phase.
- Revocation: server-side via `ITokenStore.Revoke(token)`. Logout calls it.

This token shape is intentionally swappable: replacing the in-memory `ITokenStore` and the
custom `AuthenticationHandler` with an OIDC handler later requires no changes to other
contexts' endpoints, which depend only on standard `[Authorize]` policies populated from
claims.
