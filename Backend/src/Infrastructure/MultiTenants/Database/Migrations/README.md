# MultiTenants migrations

**Purpose:** EF Core generates the migration classes for `TenantDbContext` into this folder.

**Why a dedicated folder:** the service has two databases (Central + Tenant), so each
context keeps its own migration history and the two never mix.

**How:** never create files here by hand. Run:

```bash
make add-tenant-migration NAME=InitialCreate
```

Only the configured DB migration owner may commit changes in this folder
(enforced by `.githooks/pre-commit`, see `docs/developer-guidelines.md`).
You can delete this README after the first migration is generated.
