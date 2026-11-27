<!--
  FILE    : README.md
  PURPOSE : Entry point for anyone opening the repository: what the service is,
            how to start it in 5 minutes, and where to read more.
  WHY     : The first file GitHub / Azure DevOps shows. Keep it short;
            details live in STRUCTURE.md and docs/.
-->

# HST Backend Service Template (Clean Architecture · Multi-Tenant · .NET 10)

The **mandatory starting point for every new HST backend microservice**. It reproduces the structure,
conventions and infrastructure of `hst-audit-service` / `identity-service`, with one complete sample
feature (**Order**) that you copy for every new module.

> 📖 **Every file and folder is explained in [STRUCTURE.md](STRUCTURE.md)** — what it is, why we use it,
> and when you touch it. Every source file also starts with a header comment saying the same.

## What you get

| Area | Included |
|---|---|
| Architecture | Domain → Application → Infrastructure → WebAPI, enforced by architectural tests |
| Use cases | CQRS with MediatR, FluentValidation pipeline, DTO mappers, typed HST exceptions |
| Data | PostgreSQL + EF Core, **Central DB + one DB per tenant**, soft delete filter, automatic audit fields |
| Multi-tenancy | Tenant from JWT `tenant_id` or `X-Tenant-Id` header, per-request connection string, tenant provisioning + `migrate-all-tenants` |
| Messaging | MassTransit/RabbitMQ consumers, Central + Tenant **Outbox** via HST.Shared.Messaging |
| API | Controllers + route registry, JWT auth, Swagger with Bearer button, CORS, `/health` |
| Quality | Zero-warning build, `.editorconfig`, Sonar analyzer, git hooks, Makefile, coverage |
| Delivery | Multi-stage Dockerfile, Docker Swarm stacks, Azure DevOps pipelines (dev / staging / production) |

## Create a new service from this template

```powershell
# 1. Copy the template folder and rename the service (Windows)
.\rename-template.ps1 -ServiceName "inventory-service"
#    Linux / Git Bash:  ./rename-template.sh inventory-service

# 2. Give NuGet access to the HST private feed (never commit the PAT)
setx HST_NUGET_PAT "<your Azure DevOps PAT>"          # reopen the terminal after setx

# 3. Enable the git hooks
make hooks
```

## First run

1. Start PostgreSQL (and RabbitMQ, or set `RabbitMQ:Enabled` / `OutboxProcessor:Enabled` to `false`).
2. Edit `src/WebAPI/appsettings.Development.json` (connection string, tenant DB server).
3. Create the first migrations (DB migration owner only):
   ```bash
   make add-central-migration NAME=InitialCreate
   make add-tenant-migration  NAME=InitialCreate
   make migrate-central-dev
   ```
4. Run: `make run-dev` → Swagger at **https://localhost:9501/template-service/swagger**.
5. Tenants arrive automatically from Identity Service (`identity.tenant.created`); their databases are
   created and migrated by `CreateTenantConsumer`.

## Daily commands

| Command | What it does |
|---|---|
| `make build` / `make build-strict` | Build (strict = fail on any warning) |
| `make run-dev` / `make watch-dev` | Run / hot-reload with the Development profile |
| `make test` | Architectural + API tests with HTML coverage report |
| `make format` | Auto-format with `.editorconfig` |
| `make add-tenant-migration NAME=X` | New migration for tenant databases |
| `make migrate-tenant-dev` | Apply tenant migrations to **all** active tenants |
| `make audit` | List vulnerable NuGet packages |

## Read next

* [STRUCTURE.md](STRUCTURE.md) — file-by-file explanation and request flow
* [docs/adding-a-new-feature.md](docs/adding-a-new-feature.md) — recipe for a new module
* [docs/developer-guidelines.md](docs/developer-guidelines.md) — team workflow & checklists
* [.github/copilot-instructions.md](.github/copilot-instructions.md) — architecture rules (also read by Copilot)
