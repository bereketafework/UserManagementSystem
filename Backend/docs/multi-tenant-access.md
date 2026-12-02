<!--
  FILE    : docs/multi-tenant-access.md
  PURPOSE : How one person belongs to many companies (tenants), how roles and
            permissions differ per company, and how product subscriptions
            (ERP / LMS / EMR) limit what each person can open. Also the exact
            HTTP contract the front-end and downstream products rely on.
-->

# Multi-tenant accounts, roles and product access

## 1. The three scenarios

| Scenario | How it is handled |
|---|---|
| One email belongs to several companies | **One global account** per email in the CENTRAL database (one password). The account has a **membership** in each company it belongs to. Sign in once, choose a workspace, and switch workspaces without typing the password again. |
| A different role in each company | Roles and role assignments live in **each company's own database**. The same person can be *Administrator* in company A and *Accountant* in company B. Neither company can see or change the other's roles. |
| A company only uses the products it bought | **Subscriptions** (company → product) live in the CENTRAL database. A permission belongs to exactly one product. **Effective permissions = role permissions ∩ permissions of subscribed products.** Company A (ERP + LMS + EMR) and company B (ERP only) can give the same person the same role, and in B the LMS/EMR permissions are filtered out. |

## 2. Data model

```
CENTRAL DB                                         TENANT DB (one per company)
───────────                                        ──────────────────────────
Tenants              (existing)                    Users        Id = UserAccounts.Id
UserAccounts         Email UNIQUE, password,                    Email, FullName (per company),
                     one-time password, IsActive                IsActive (per company), LastLoginAt
TenantMemberships    (AccountId, TenantId) UNIQUE  Roles        Name UNIQUE, Description, IsSystem,
                     IsActive (mirror)                          GrantsAllPermissions, Permissions text[]
TenantSubscriptions  (TenantId, ProductCode) UNIQUE UserRoles   (UserId, RoleId)
                     Status, StartedAt, ExpiresAt
```

* **Credentials are global, authorization is per company.** A company administrator can never
  change another company's data, and can never reset the password of an account that already
  has one (that account may belong to other companies too).
* `TenantMemberships` is an **index** so sign-in can list a person's companies without opening
  every tenant database. The tenant database stays the authority: selecting a workspace
  re-checks the tenant `Users` row.
* The **same id** is used for the account and for its user row in every company, so `user_id`
  in a token, `UserDto.id` and audit columns (`CreatedBy`, ...) always mean the same person.

### Products and permissions (code catalog: `Domain/Common/Access`)

Permission codes are `<product>.<area>.<action>`. The `platform` product is the core of this
service and is always included; the others need a subscription.

| Product | Code | Permissions |
|---|---|---|
| Platform | `platform` | `platform.users.read`, `platform.users.manage`, `platform.roles.read`, `platform.roles.manage`, `platform.branding.manage` |
| ERP | `erp` | `erp.finance.read`, `erp.finance.manage`, `erp.inventory.read`, `erp.inventory.manage`, `erp.procurement.manage`, `erp.hr.manage` |
| LMS | `lms` | `lms.courses.read`, `lms.courses.manage`, `lms.enrollments.manage`, `lms.grades.manage` |
| EMR | `emr` | `emr.patients.read`, `emr.patients.manage`, `emr.encounters.manage`, `emr.prescriptions.manage` |

### System roles (seeded into every tenant database by migration, read-only)

| Role | Id | Grants |
|---|---|---|
| Administrator | `0192f5d0-0000-7000-8000-000000000001` | every permission of every product the company subscribes to (`grantsAllPermissions = true`) |
| Member | `0192f5d0-0000-7000-8000-000000000002` | `platform.users.read` |

Companies create their own roles (for example *Accountant* = `erp.finance.*`). A role may only
contain permissions of products the company subscribes to. If a subscription later ends, the
role keeps its stored permissions, but they stop being effective until the product is active again.

Rules that prevent lock-out:
* The last active **Administrator** of a company cannot be demoted, deactivated or removed.
* System roles cannot be edited or deleted. A custom role cannot be deleted while users still have it.

### Effective access (computed on every protected request)

```
granted     = any role GrantsAllPermissions ? all catalog permissions : ∪ role.Permissions
subscribed  = { platform } ∪ { s.ProductCode | s active: Status = Active and (ExpiresAt is null or > now) }
effective   = { p ∈ granted | p is in the catalog and product(p) ∈ subscribed }
products    = { product(p) | p ∈ effective } − { platform }    ← the products this person can open
```

This service authorizes its own endpoints against **live** data (role and subscription changes
apply at once). The access token also carries a snapshot (`products`, `permissions`) for
front-ends and downstream products (ERP / LMS / EMR). Such a snapshot is refreshed when the
person selects or switches a workspace, and it can be up to one access-token lifetime old.

## 3. Sign-in flow

```
POST /auth/login {email, password}
   ├─ one-time password still pending → requiresPasswordChange = true (password-reset token)
   ├─ companyName sent, or exactly one workspace → access token for that workspace
   └─ several workspaces → requiresWorkspaceSelection = true + workspace-selection token (10 min)
          └─ POST /account/workspaces/select {companyName} → access token for that workspace

Signed in to A ──POST /account/workspaces/select {companyName:"B"}──► access token for B (switch)
```

Token kinds (`token_use` claim):

| token_use | Has tenant_id | Accepted by |
|---|---|---|
| `access` | yes | every protected endpoint (plus permission checks) |
| `workspace_selection` | no | `GET /account/workspaces`, `POST /account/workspaces/select` only |
| `password_reset` | no | nothing (the client calls change-password with the one-time password) |

Access-token claims: `user_id`, `tenant_id`, `email`, `token_use`, `products` (array),
`permissions` (array), `exp`. Single values may be serialized as a string instead of an array.

## 4. HTTP contract

JSON is camelCase. Enums are strings. Errors are RFC 7807 `ProblemDetails` with `errorCode`
(and `errors` for validation). Base path: `/user-management-service`.

### 4.1 Central, public

`GET /central/public/api/v1/products` → `200`
```json
[{ "code": "erp", "name": "ERP", "description": "..." }, { "code": "lms", ... }, { "code": "emr", ... }]
```

`POST /central/public/api/v1/tenants/register` → `201`
```json
// request
{ "companyName": "Alpha", "companyEmail": "owner@alpha.com", "adminFullName": "Ann", "defaultLocale": "en-US",
  "products": ["erp", "lms"] }               // optional; unknown codes → 400
// response
{ "companyName": "Alpha", "adminEmail": "owner@alpha.com", "products": ["erp", "lms"],
  "message": "Company registered successfully. Sign-in instructions have been sent to the company email." }
```
If the email has no account yet, the email contains a one-time password. If it already has an
account (the same person registering a second company), the email tells them to sign in with
their existing password. The response is identical in both cases, so registration cannot be used
to find out which emails have accounts.

### 4.2 Central, internal (platform operator) — header `X-Api-Key: <PlatformOperator:ApiKey>`

| Method & path | Body | Response |
|---|---|---|
| `GET /central/internal/api/v1/tenants` | – | `200 [{ tenantId, companyName, status, products: ["erp"] }]` |
| `GET /central/internal/api/v1/tenants/{tenantId}/subscriptions` | – | `200 [SubscriptionDto]` |
| `PUT /central/internal/api/v1/tenants/{tenantId}/subscriptions/{productCode}` | `{ "expiresAt": "2027-01-01T00:00:00Z" \| null }` | `200 SubscriptionDto` (activate or renew) |
| `DELETE /central/internal/api/v1/tenants/{tenantId}/subscriptions/{productCode}` | – | `204` (cancel) |

`SubscriptionDto = { productCode, productName, status: "Active"|"Cancelled", startedAt, expiresAt, isActive }`

### 4.3 Tenant, public auth

`POST /tenant/public/api/v1/auth/login`
```json
{ "email": "ann@x.com", "password": "...", "companyName": "Alpha" }   // companyName optional
```
`200 LoginResponseDto`:
```json
{
  "accessToken": "...",              // access, workspace-selection or password-reset token
  "expiresAt": "2026-12-02T10:00:00Z",
  "requiresPasswordChange": false,
  "requiresWorkspaceSelection": false,
  "userId": "guid",
  "companyName": "Alpha",            // null unless the token is an access token
  "email": "ann@x.com",
  "fullName": "Ann",
  "workspaces": [{ "companyName": "Alpha" }, { "companyName": "Beta" }],
  "roles": [{ "id": "guid", "name": "Administrator" }],
  "products": ["erp", "lms", "emr"],
  "permissions": ["platform.users.read", "..."],
  "message": "Login successful."
}
```
Errors: `401` "Invalid email or password." (unknown email, wrong password, or a `companyName` the
account cannot use: same message for all), `403` (account or every membership inactive).

`POST /tenant/public/api/v1/auth/change-password`
`{ "email", "currentPassword", "newPassword" }` → `200 { email, message }`. `currentPassword` is
the one-time password while the account still has to choose a password.

### 4.4 Tenant, account (access token or workspace-selection token)

| Method & path | Body | Response |
|---|---|---|
| `GET /tenant/protected/api/v1/account/workspaces` | – | `200 [{ companyName }]` |
| `POST /tenant/protected/api/v1/account/workspaces/select` | `{ companyName }` | `200 LoginResponseDto` with an access token for that company. `403` if the account is not an active member. |

### 4.5 Tenant, access (access token)

`GET /tenant/protected/api/v1/access/me` → `200`
```json
{
  "userId": "guid", "companyName": "Beta",
  "roles": [{ "id": "guid", "name": "Accountant" }],
  "permissions": ["erp.finance.read", "erp.finance.manage"],
  "products": [
    { "code": "erp", "name": "ERP", "description": "...", "subscribed": true,  "accessible": true,  "expiresAt": null },
    { "code": "lms", "name": "LMS", "description": "...", "subscribed": false, "accessible": false, "expiresAt": null },
    { "code": "emr", "name": "EMR", "description": "...", "subscribed": false, "accessible": false, "expiresAt": null }
  ]
}
```

`GET /tenant/protected/api/v1/access/permissions` (`platform.roles.read`) → `200`
```json
[{ "productCode": "platform", "productName": "Platform", "subscribed": true,
   "permissions": [{ "code": "platform.users.read", "name": "View users", "description": "..." }] }, ...]
```

### 4.6 Tenant, roles

| Method & path | Permission | Body | Response |
|---|---|---|---|
| `GET /tenant/protected/api/v1/roles` | `platform.roles.read` | – | `200 [RoleDto]` |
| `GET /tenant/protected/api/v1/roles/{id}` | `platform.roles.read` | – | `200 RoleDto` |
| `POST /tenant/protected/api/v1/roles` | `platform.roles.manage` | `{ name, description?, permissions: [code] }` | `201 RoleDto` |
| `PUT /tenant/protected/api/v1/roles/{id}` | `platform.roles.manage` | same as POST | `200 RoleDto` |
| `DELETE /tenant/protected/api/v1/roles/{id}` | `platform.roles.manage` | – | `204` |

`RoleDto = { id, name, description, isSystem, grantsAllPermissions, permissions: [code], userCount }`
Errors: unknown permission → `400 validation_error`; permission of an unsubscribed product → `400 bad_request`;
duplicate name → `409`; editing/deleting a system role → `400`; deleting a role that users still have → `409`.

### 4.7 Tenant, users

| Method & path | Permission | Body / query | Response |
|---|---|---|---|
| `GET /tenant/protected/api/v1/users` | `platform.users.read` | `?pageNumber&pageSize&search&roleId&isActive` | `200 Paginated<UserDto>` |
| `GET /tenant/protected/api/v1/users/me` | any access token | – | `200 UserDto` |
| `GET /tenant/protected/api/v1/users/{id}` | `platform.users.read` | – | `200 UserDto` |
| `POST /tenant/protected/api/v1/users` | `platform.users.manage` | `{ email, fullName, roleIds?: [guid] }` (default: Member) | `201 UserDto` |
| `PATCH /tenant/protected/api/v1/users/{id}` | `platform.users.manage` | `{ fullName?, isActive?, roleIds? }` | `200 UserDto` |
| `DELETE /tenant/protected/api/v1/users/{id}` | `platform.users.manage` | – | `204` (removes the person from this company only) |
| `POST /tenant/protected/api/v1/users/{id}/resend-otp` | `platform.users.manage` | – | `200 UserDto`; `400` once the account has chosen a password |

`UserDto = { id, email, fullName, roles: [{ id, name }], isActive, mustChangePassword, lastLoginAt, passwordChangedAt, createdAt, updatedAt }`
(`mustChangePassword` / `passwordChangedAt` come from the global account; the rest is per company.)

Inviting an email that already has an account adds that account to the company (no new password,
the email says "sign in with your existing password"). Inviting a new email creates the account
and emails a one-time password.

### 4.8 Tenant, branding (unchanged paths)

`GET` any access token. `PUT`, `PUT /logo`, `DELETE /logo`, `DELETE` need `platform.branding.manage`.

## 5. Operating notes

* Migrations: `AddGlobalAccountsAndSubscriptions` (central) and `AddRolesAndPermissions` (tenant).
  The tenant migration converts the old `Users.Role` column (1 = Admin, 2 = Member) into role
  assignments, but **passwords cannot be carried across databases**. Existing users must be
  re-invited or the development databases recreated.
* Configure `PlatformOperator:ApiKey` to enable the internal subscription API. When it is empty or
  `CHANGE_ME`, every internal request gets `401`.
* Billing is out of scope: products picked at registration become active subscriptions with no
  expiry. A billing service would call the internal API (or publish an event that a consumer maps
  to the same commands).
