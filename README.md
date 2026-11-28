<!--
  FILE    : README.md
  PURPOSE : Entry point for anyone opening the repository: what the service is,
            how to start it in 5 minutes, and where to read more.
  WHY     : The first file GitHub shows. Keep it short;
            details live in STRUCTURE.md and docs/.
-->

# Backend Service Template (Clean Architecture · Multi-Tenant · .NET 10)

A starting point for new .NET backend microservices: Clean Architecture, database-per-tenant,
transactional outbox and a zero-warning build — with one complete sample feature (**Order**) that you
copy for every new module. Everything builds from **nuget.org only**; there are no private packages.

> 📖 **Every file and folder is explained in [STRUCTURE.md](STRUCTURE.md)** — what it is, why we use it,
> and when you touch it. Every source file also starts with a header comment saying the same.

## What you get

| Area | Included |
|---|---|
| Architecture | Domain → Application → Infrastructure → WebAPI, enforced by architectural tests |
| Use cases | CQRS with MediatR, FluentValidation pipeline, DTO mappers, typed exceptions → RFC 7807 ProblemDetails |
| Data | PostgreSQL + EF Core, **Central DB + one DB per tenant**, soft delete filter, automatic audit fields, domain events after commit |
| Multi-tenancy | Tenant from JWT `tenant_id` or `X-Tenant-Id` header, per-request connection string, tenant provisioning + `migrate-all-tenants` |
| Messaging | MassTransit/RabbitMQ consumers, Central + Tenant **Outbox** with a built-in background publisher |
| API | Controllers + route registry, JWT auth, Swagger with Bearer button, CORS, `/health` |
| Quality | Zero-warning build, `.editorconfig`, Sonar analyzer, git hooks, Makefile, coverage |
| Delivery | Multi-stage Dockerfile, Docker Swarm stacks + deploy script, GitHub Actions CI |

## Create a new service from this template

```powershell
# 1. Copy the template folder and rename the service (Windows)
.\rename-template.ps1 -ServiceName "inventory-service"
#    Linux / Git Bash:  ./rename-template.sh inventory-service

# 2. Restore + build (nuget.org only, no credentials needed)
dotnet restore
make build

# 3. Enable the git hooks
make hooks
```

## First run

1. Start PostgreSQL (and RabbitMQ — or disable it, see step 2).
2. Put your **local** secrets in .NET User Secrets (stored outside the repo, loaded only in Development —
   never edit the committed `appsettings.*.json` placeholders):
   ```bash
   dotnet user-secrets set "ConnectionStrings:CentralDatabase" "Host=localhost;Port=5432;Database=template_service_central_dev_db;Username=postgres;Password=<your-password>" --project src/WebAPI
   dotnet user-secrets set "TenantDatabase:Password" "<your-password>" --project src/WebAPI
   dotnet user-secrets set "RabbitMQ:Enabled" "false" --project src/WebAPI   # no local broker
   ```
3. Apply the central migration (creates the database). New migrations: `make add-central-migration NAME=X`
   / `make add-tenant-migration NAME=X`.
   ```bash
   make migrate-central-dev
   ```
4. Run: `make run-dev` → Swagger at **https://localhost:9501/template-service/swagger**.
5. Create a tenant — either:
   * **API:** `POST /template-service/central/protected/api/v1/tenants` `{ "displayName": "Acme" }` with
     an **admin** token (role claim `admin`). It creates + migrates the tenant database and returns the
     Active tenant; use its `tenantId` in the `X-Tenant-Id` header / `tenant_id` claim. More requests in
     `src/WebAPI/WebAPI.http`.
   * **Event:** your identity service publishes `identity.tenant.created` (contract in
     `Infrastructure/Central/External/Tenant/TenantCreatedEvent.cs`), handled by `CreateTenantConsumer`.
6. Tokens: the API validates HS256 JWTs using `Jwt:Issuer`, `Jwt:Audience` and `Jwt:SecretKey`; it reads
   the `user_id`, `tenant_id` and `role` claims (see `tests/WebApiTests/Helpers/TenantHttpClientExtensions.cs`
   for how to mint one).

## Daily commands

| Command | What it does |
|---|---|
| `make build` / `make build-strict` | Build (strict = fail on any warning) |
| `make run-dev` / `make watch-dev` | Run / hot-reload with the Development profile |
| `make test` | Architectural + API tests with coverage. API tests need PostgreSQL; pass your password via env vars, e.g. `ConnectionStrings__CentralDatabase="Host=localhost;Database=template_service_central_test_db;Username=postgres;Password=<pw>"` and `TenantDatabase__Password=<pw>` (the test DB is created/migrated automatically) |
| `make format` | Auto-format with `.editorconfig` |
| `make add-tenant-migration NAME=X` | New migration for tenant databases |
| `make migrate-tenant-dev` | Apply tenant migrations to **all** active tenants |
| `make audit` | List vulnerable NuGet packages |

## Read next

* [STRUCTURE.md](STRUCTURE.md) — file-by-file explanation and request flow
* [docs/adding-a-new-feature.md](docs/adding-a-new-feature.md) — recipe for a new module
* [docs/developer-guidelines.md](docs/developer-guidelines.md) — team workflow & checklists
* [.github/workflows/ci.yml](.github/workflows/ci.yml) — CI: restore, zero-warning build, tests
