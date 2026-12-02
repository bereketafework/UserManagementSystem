<!--
  FILE    : STRUCTURE.md
  PURPOSE : The complete map of this template - every folder and file, what it
            contains, WHY it exists and WHEN you change it.
  WHY     : New developers should understand the whole service in one reading,
            and reviewers can point to one document for "where does X go?".
-->

# Project Structure — file by file

Placeholder names:
`user-management-service` (routes, Docker, queues) and `user_management_service` (database names) — replaced by
`rename-template.ps1` / `.sh`.

---

## 1. The big picture

```
            ┌──────────────────────────── WebAPI ─────────────────────────────┐
 HTTP  ───► │ Controllers ─► Contracts ─► IMediator.Send(command/query)        │
            │ Middleware (Exception, Auth, TenantContext) · Swagger · DI root  │
            └───────────────┬──────────────────────────────────────────────────┘
                            │ references
            ┌───────────────▼────────── Application ──────────────────────────┐
            │ Commands · Queries · Handlers · Validators · DTOs · Mappers      │
            │ Abstractions/Interfaces (ITenantUnitOfWork, ITenantContext, …)   │
            └───────────────┬──────────────────────────────────────────────────┘
                            │ references
            ┌───────────────▼──────────── Domain ─────────────────────────────┐
            │ Entities (BaseEntity) · Enums · Repository interfaces           │
            └──────────────────────────────────────────────────────────────────┘
            ┌──────────────────────── Infrastructure ─────────────────────────┐
            │ implements Application + Domain interfaces:                      │
            │ EF Core (CentralDbContext, TenantDbContext) · Repositories ·    │
            │ Tenant resolution · Outbox · RabbitMQ consumers · Encryption    │
            └──────────────────────────────────────────────────────────────────┘
```

**Dependency rule:** arrows point **inward only**. Domain knows nothing; Application knows Domain;
Infrastructure implements Application/Domain interfaces; WebAPI wires everything together.
`tests/ArchitecturalTests` fails the build if this is broken.

**Two kinds of data, two kinds of folders** (same split in every layer):

| Folder name | Meaning | Database |
|---|---|---|
| `Central/` | Data shared by the whole service (tenant registry, central outbox). `Central/External/` = **copies of data owned by another service** (e.g. tenants owned by Identity Service). | One central DB (static connection string) |
| `MultiTenants/` | Business features. Each tenant has its own copy of the tables. | One DB **per tenant** (connection resolved per request) |
| `Common/` | Technical helpers used by both. | — |

---

## 2. Folder tree

```
CleanArchtectureTemplate/
├── user-management-service.sln            Solution: groups the 4 src + 2 test projects
├── Directory.Build.props           Shared build settings for ALL projects (net10, nullable, warnings = errors)
├── Directory.Packages.props        Central NuGet versions (one place to upgrade)
├── NuGet.config                    Package feed (nuget.org only, source mapping)
├── .editorconfig                   Team code style + analyzer severities (enforced at build)
├── .gitignore                      Files Git must never track
├── Makefile                        Short commands: build, run, test, migrations, audit
├── rename-template.ps1 / .sh       One-time rename of the template into your service
├── README.md                       Quick start
├── STRUCTURE.md                    This document
├── .githooks/                      pre-commit, commit-msg, pre-push quality gates
├── .github/workflows/ci.yml        GitHub Actions: restore, strict build, tests
├── .vscode/tasks.json              Ctrl+Shift+B build task
├── deployments/                    Dockerfile, Swarm stacks, deploy script
├── docs/                           Guidelines, feature recipe, Postman collection
├── src/
│   ├── Domain/                     Entities, enums, repository interfaces
│   ├── Application/                CQRS use cases, validators, DTOs, abstractions
│   ├── Infrastructure/             EF Core, multi-tenancy, messaging, security
│   └── WebAPI/                     Controllers, middleware, config, Program.cs
└── tests/
    ├── ArchitecturalTests/         Layer & convention rules (no DB)
    └── WebApiTests/                Domain unit tests + in-memory API tests (PostgreSQL)
```

---

## 3. Root files

| File | What it is | Why we use it | When you change it |
|---|---|---|---|
| `user-management-service.sln` | Visual Studio solution with `src` and `tests` solution folders. | Opens all 6 projects together; used by `dotnet build/test` and the Dockerfile restore step. | Adding a new project (rare). Renamed by the rename script. |
| `Directory.Build.props` | MSBuild properties imported automatically by every `.csproj`. | One place for `net10.0`, `Nullable`, `AnalysisMode=All`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` and SonarAnalyzer → the **zero-warning** rule is enforced by the compiler. | .NET upgrade or a team-wide build rule. |
| `Directory.Packages.props` | Central Package Management: every `PackageVersion`. | `.csproj` files contain no versions → all projects always use the same version; upgrade = one line. | Adding/upgrading a NuGet package. |
| `NuGet.config` | Package sources. | `<clear/>` + nuget.org only, so restores are identical on every machine; `packageSourceMapping` pins packages to that feed (prevents dependency-confusion attacks). No credentials needed. | Adding a private feed (map only your own prefix to it, token from an env var — **never commit a token**). |
| `.editorconfig` | Formatting + analyzer severities. | Same style in every service; violations break the build (file-scoped namespaces, `var` rules, …). | Deliberately, for all services at once. |
| `.gitignore` | Ignore list (bin/obj, IDE files, test results, coverage, `*.local.json`). | Keeps the repository clean and secrets out. | Rarely. |
| `Makefile` | Named shortcuts for long `dotnet` / `dotnet ef` commands. | Same commands for everyone and for the git hooks; documents migration commands for Central vs Tenant DB. | New recurring command. |
| `rename-template.ps1` / `rename-template.sh` | Find/replace `user-management-service` → your name, `user_management_service` → your_name, rename files. | Avoids missing a route prefix, queue name or DB name when creating a service. | Run once, then delete. |
| `README.md` | Overview + quick start. | First thing people read. | When setup steps change. |

### `.githooks/` (enable with `make hooks`)

| File | Runs | Why |
|---|---|---|
| `commit-msg` | On every commit | Enforces Conventional Commits `feat(scope): summary` → readable history & changelogs. |
| `pre-commit` | Before a commit is created | Blocks merge-conflict markers, files > 5 MB, secrets (gitleaks), migration commits by anyone but `hooks.dbMigrationOwner`; runs `format-check` + `build-strict`. |
| `pre-push` | Before `git push` | `audit-strict` (vulnerable packages) + build + all tests. |

### `.github/`

| File | Why |
|---|---|
| `copilot-instructions.md` | Rules GitHub Copilot reads automatically: Clean Architecture boundaries, CQRS, multi-tenancy, outbox, coding style. Keeps AI-generated code consistent. |
| `backend-development-skill.md` | Prompt preamble: "analyse the existing code and mimic the closest existing feature; don't invent new patterns". |

### `.vscode/tasks.json`
Default build task (Ctrl+Shift+B) for `src/WebAPI`, errors shown in the Problems panel.

---

## 4. `src/Domain` — business core

| File | What / Why |
|---|---|
| `Domain.csproj` | No project references and **no NuGet packages**. No EF Core, no ASP.NET. |
| `Common/BaseEntity.cs` | Base of every entity: `Id` (Guid v7), CreatedAt/By, UpdatedAt/By, DeletedAt/By + `MarkAsDeleted()`, `RaiseDomainEvent()` / `GetDomainEvents()`. Private setters; audit fields are filled by the EF interceptor. |
| `Common/IDomainEvent.cs` | Marker for in-process domain events (published by the unit of work after commit). |
| `Common/Exceptions/AppExceptions.cs` | `AppException` + `BadRequest`/`Unauthorized`/`Forbidden`/`NotFound`/`Conflict`/`ValidationException`, each with a stable `ErrorCode`. Mapped to HTTP by `GlobalExceptionHandler`. |
| `Central/External/Tenant/TenantStatus.cs` | `Pending`, `Active`, `Suspended`, `Deactivated` — only Active tenants are served, migrated and polled by the outbox. |
| `Central/External/Tenant/TenantEntity.cs` | Local copy of a tenant owned by the identity service: status, DB name (`Name`), shared vs dedicated DB server and its connection data. Used to validate the tenant and build its connection string on every request. |
| `Central/External/Tenant/ITenantRepository.cs` | Contract to read/write tenants in the central DB. Interface in Domain, implementation in Infrastructure. |
| `MultiTenants/Order/OrderEntity.cs` | **Sample entity.** Inherits `BaseEntity` (Id, CreatedAt/By, UpdatedAt/By, DeletedAt/By, domain events). Private setters, private EF constructor, `Create(...)` factory, `Update(...)` (PATCH semantics), `ChangeStatus(...)` with allowed transitions, length constants reused by validators and EF config, UTC normalisation for PostgreSQL. |
| `MultiTenants/Order/OrderStatus.cs` | Enum with explicit values (safe to reorder). Stored as int, serialised as string. |
| `MultiTenants/Order/IOrderRepository.cs` | What the use cases need from storage (get, exists, paged search, add, update). Never `SaveChanges`. |

---

## 5. `src/Application` — use cases

| File | What / Why |
|---|---|
| `Application.csproj` | References Domain only. MediatR, FluentValidation. |
| `ApplicationDI.cs` | `AddApplication()`: scans the assembly for all handlers (MediatR) and validators (FluentValidation). New handlers need **no registration**. |

### `Abstractions/` — interfaces Infrastructure/WebAPI must implement

| File | Purpose | Implemented by |
|---|---|---|
| `DTOs/TenantContextDto.cs` | TenantId of the current request, stored in `HttpContext.Items`. | — |
| `DTOs/PaginatedResponseDto.cs` | Standard list response (`currentPage`, `pageSize`, `totalCount`, `totalPages`, `from`, `to`, `items`) + `Create(...)` page maths. | — |
| `Messaging/OutboxMessage.cs` | Outbox row model + `OutboxMessage.Create(payload, exchange, routingKey, tenantId)`. | mapped by `*/OutboxMessage/OutboxConfiguration` |
| `Messaging/DomainEventNotification.cs` | Wraps an `IDomainEvent` as a MediatR notification (`INotificationHandler<DomainEventNotification<TEvent>>`). | — |
| `Interfaces/IUnitOfWork.cs` | Begin/Commit/Rollback/SaveChanges/AddRange; base of the two units of work below. | `Infrastructure/Common/Database/UnitOfWorkBase` |
| `Interfaces/ITenantContext.cs` | Read the current tenant anywhere. | `TenantContextAccessor` |
| `Interfaces/ITenantContextResolver.cs` | `ResolveAsync`: validate the tenant from the JWT `tenant_id` claim (protected endpoints). `ActivateTenant`: make the company found by name the current tenant (public sign-in). Clients never send a tenant id. | `HttpTenantContextResolver` |
| `Interfaces/ITenantConnectionStringProvider.cs` | Connection string of the current tenant DB. | `TenantConnectionStringProvider` |
| `Interfaces/ITenantDatabaseProvisioner.cs` | Create / migrate / drop a tenant DB. | `TenantDatabaseProvisioner` |
| `Interfaces/ITenantMigrationRunner.cs` | Migrate all active tenants. | `TenantMigrationRunner` |
| `Interfaces/ICentralUnitOfWork.cs` | Transaction + SaveChanges + outbox for the central DB. | `CentralUnitOfWork` |
| `Interfaces/ITenantUnitOfWork.cs` | Transaction + SaveChanges + outbox for the tenant DB. | `TenantUnitOfWork` |
| `Interfaces/ICurrentUserAccessor.cs` | Current user id from the JWT (also used for audit fields). | `WebAPI/Services/CurrentUserAccessor` |
| `Interfaces/IOutboxPublisher.cs` | Queue events for one/many/all tenants or central. | `Infrastructure/Messaging/OutboxPublisher` |

### `Central/External/Tenant/` — tenants (companies)

There is no tenant administration API: companies register themselves, and tenant ids never leave the server.

| File | Role |
|---|---|
| `CreateTenant/` | Save a tenant **synced from the identity service** (Begin → Add → Save → Commit). Triggered by `CreateTenantConsumer`. |
| `RegisterCompany/` | **Public company self-registration**: unique company / database name (409), save as Pending → provision `<CompanyName>Db` → seed the admin user with a one-time password → email it → Active. Returns only `{ companyName, adminEmail, message }`. Validator checks name, email and locale. |
| `TenantRegistrationHelper.cs`, `TenantValidationRules.cs` | Uniqueness checks + Pending tenant creation; shared validation rules. |

### `MultiTenants/Order/` — **the sample feature to copy**

Convention: **one folder per use case** containing Command/Query + Handler (+ Validator).

| File | Role |
|---|---|
| `OrderDto.cs` | Response shape (never return entities). |
| `OrderDtoMapper.cs` | `entity.ToDto()` — the single mapping place. |
| `Events/OrderCreatedEvent.cs` | Integration-event contract + exchange/routing-key constants. |
| `CreateOrder/CreateOrderCommand.cs` | Input record, `IRequest<OrderDto>`. |
| `CreateOrder/CreateOrderCommandValidator.cs` | Required/length/range rules. Runs automatically before the handler. |
| `CreateOrder/CreateOrderCommandHandler.cs` | Unique check (409), `OrderEntity.Create`, **order + outbox row in one transaction**, returns DTO. Reference for every "create". |
| `UpdateOrder/UpdateOrderCommand.cs` / `…Validator.cs` / `…Handler.cs` | PATCH: only non-null fields change; status through `ChangeStatus`. |
| `DeleteOrder/DeleteOrderCommand.cs` / `…Validator.cs` / `…Handler.cs` | Soft delete (`MarkAsDeleted`) → 204. |
| `GetOrderById/GetOrderByIdQuery.cs` / `…Handler.cs` | Read one; `NotFoundException` → 404. |
| `ListOrders/ListOrdersQuery.cs` / `…Handler.cs` | Paged/search/filter; returns `PaginatedResponseDto<OrderDto>`; caps page size. |

---

## 6. `src/Infrastructure` — technical implementation

| File | What / Why |
|---|---|
| `Infrastructure.csproj` | References Application. EF Core + Npgsql, MassTransit + MassTransit.RabbitMQ, ASP.NET Core framework reference (`IHttpContextAccessor`). |
| `DependencyInjection.cs` | `AddInfrastructure()` = `AddCentralDb` + `AddTenantDb` + `AddRabbitMq` + `AddSecurity`. |
| `Properties/AssemblyInfo.cs` | `InternalsVisibleTo("WebApiTests")`. |
| `Common/Database/AuditableEntitySaveChangesInterceptor.cs` | Fills CreatedAt/By, UpdatedAt/By, DeletedBy on every save, protects creation fields. Attached to both DbContexts. |
| `Common/Database/UnitOfWorkBase.cs` | Shared transaction handling + **domain-event dispatch after commit** (discarded on rollback). Base of `CentralUnitOfWork` and `TenantUnitOfWork`. |

### `Central/`

| File | What / Why |
|---|---|
| `Database/CentralDbContext.cs` | EF context for the central DB (`Tenants`, `OutboxMessages`). Applies only configurations whose namespace contains `Central`. |
| `Database/CentralDbConfiguration.cs` | `AddCentralDb()`: Npgsql + interceptor, `ICentralUnitOfWork`, central repositories. Fails fast if the connection string is missing. |
| `Database/CentralUnitOfWork.cs` | `UnitOfWorkBase<CentralDbContext>` + `AddToOutboxAsync`. |
| `Database/Migrations/` | Generated by `make add-central-migration`. Owner-only commits. |
| `External/Tenant/TenantConfiguration.cs` | EF mapping of `TenantEntity` (key, column name `SharedDbServer`). |
| `External/Tenant/TenantRepository.cs` | EF implementation of `ITenantRepository`. |
| `External/Tenant/TenantCreatedEvent.cs` | Contract of the incoming `identity.tenant.created` event. Add fields, never rename/remove. |
| `External/Tenant/CreateTenantConsumer.cs` | Consumes `IntegrationEvent<TenantCreatedEvent>`: saves tenant via MediatR, then provisions its database. Idempotent. |
| `OutboxMessage/OutboxConfiguration.cs` | Maps the `OutboxMessages` table into the **central** DB. |

### `MultiTenants/`

| File | What / Why |
|---|---|
| `Database/TenantDbContext.cs` | EF context of one tenant DB. Applies `MultiTenants` configurations + global **soft-delete filter**. Add a `DbSet` per new aggregate. |
| `Database/TenantDbContextDesignTimeFactory.cs` | Lets `dotnet ef migrations add --context TenantDbContext` work without a request/tenant. |
| `Database/TenantUnitOfWork.cs` | Owns the request's lazily-created `TenantDbContext`, transactions, outbox write, disposal. Repositories receive this class → one shared context per request. |
| `Database/TenantDbConfiguration.cs` | `AddTenantDb()`: options, resolver, accessor, connection provider, factory, unit of work, provisioner, migration runner, **all tenant repositories** (add yours here). |
| `Database/Migrations/` | Generated by `make add-tenant-migration`; applied to every tenant by `make migrate-tenant-*`. |
| `Database/Services/TenantDbOptions.cs` | Typed `TenantDatabase` settings (shared server + DB name prefix). |
| `Database/Services/TenantConnectionStringHelper.cs` | Single builder for shared/dedicated tenant connection strings (+ admin `postgres` DB). |
| `Database/Services/HttpTenantContextResolver.cs` | Tenant from the JWT `tenant_id` claim only (query strings and headers are ignored), or the company activated by name at sign-in; validates the tenant is Active; caches it for the request. |
| `Database/Services/TenantContextAccessor.cs` | `ITenantContext` from `HttpContext.Items`, or `AsyncLocal` for background jobs/consumers. |
| `Database/Services/TenantConnectionStringProvider.cs` | Current tenant → connection string. |
| `Database/Services/TenantDbContextFactory.cs` | Builds a `TenantDbContext` (Npgsql + audit interceptor) for the current tenant. |
| `Database/Services/TenantDatabaseProvisioner.cs` | `CREATE DATABASE` if missing + migrate; `DROP DATABASE … WITH (FORCE)` on deprovision (PostgreSQL 13+). Extend with seeding if needed. |
| `Database/Services/TenantMigrationRunner.cs` | Loops over active tenants and migrates each; reports all failures together. |
| `Order/OrderConfiguration.cs` | Sample EF mapping: lengths, `decimal(18,2)`, enum as int, unique partial index on non-deleted `OrderNumber`. |
| `Order/OrderRepository.cs` | Sample repository: `AsNoTracking` reads, `ILIKE` search, paging, no SaveChanges. |
| `OutboxMessage/OutboxConfiguration.cs` | Maps the `OutboxMessages` table into each **tenant** DB. |

### `Messaging/`

| File | What / Why |
|---|---|
| `RabbitMqConfiguration.cs` | `AddRabbitMq()`: outbox services, MassTransit/RabbitMQ host, retry, enum JSON, **receive endpoints** (queue ← exchange + routing key → consumer), `OutboxProcessor`. Switches `RabbitMQ:Enabled` / `OutboxProcessor:Enabled` (the processor runs only when both are on). |
| `OutboxProcessor.cs` + `OutboxProcessorOptions.cs` | Background service: every `IntervalSeconds` reads pending rows (central + every active tenant DB, `BatchSize`), publishes, marks processed or increments `RetryCount` up to `MaxRetryCount`. At-least-once delivery. |
| `MassTransitOutboxMessagePublisher.cs` | Deserializes a row's payload, wraps it in `IntegrationEvent<T>` and sends it to the row's topic exchange with its routing key (`MessageId` = row id). |
| `IntegrationEvent.cs` | Envelope of every integration event: `Data`, `TenantId`, `IsCentral`, `EventId`, `OccurredAt`. Consumers implement `IConsumer<IntegrationEvent<T>>`. |
| `OutboxPublisher.cs` | `IOutboxPublisher`: write events to the central or tenant outbox(es). |
| `IOutboxStore.cs` / `OutboxStore.cs` | Add / pending batch / mark processed / retry for any connection string. |
| `IDatabaseConnectionResolver.cs` / `DatabaseConnectionResolver.cs` | Central + all active tenant connection strings for the outbox processor. |

### `Security/`

| File | What / Why |
|---|---|
| `SecurityConfiguration.cs` | `AddSecurity()`: validates `Encryption:Key` at startup and initialises `EncryptionService`. Place to add authorization services. |
| `EncryptionOptions.cs` | Typed `Encryption` section. |
| `EncryptionService.cs` | AES-256 encrypt/decrypt with random IV. |
| `EncryptedConverter.cs` | EF value converter for encrypting a column: `.HasConversion(new EncryptedConverter<string>())`. |

---

## 7. `src/WebAPI` — delivery

| File | What / Why |
|---|---|
| `WebAPI.csproj` | Runnable host; references Application + Infrastructure; Swagger, JwtBearer, EF Design (needed by `dotnet ef`). |
| `Program.cs` | Registers layers, builds the app, configures the pipeline (**Exception → Routing → CORS → AuthN → TenantContext → AuthZ**; the tenant is resolved before authorization because permission checks need it), Swagger (non-production), `/health`, controllers; `migrate-all-tenants` maintenance mode. |
| `WebAPIDependencyInjection.cs` | `AddWebAPI()`: controllers + string enums, ValidationBehavior, ProblemDetails + `GlobalExceptionHandler`, Swagger with JWT, JWT validation, CORS policy `AllowSpa` (`Cors:AllowedOrigins`), health checks, `ICurrentUserAccessor`. |
| `Central/Controllers/CentralApiRoutes.cs` | Route constants for central endpoints (`PublicTenants`, `PublicProducts`, `InternalTenants`); `ServicePrefix` is skipped by the tenant middleware. |
| `Central/Controllers/ProductsController.cs` | Anonymous `GET /central/public/api/v1/products` (subscribable products). |
| `Central/Controllers/PlatformTenantsController.cs` | Platform-operator API (`X-Api-Key`): list tenants, list / activate / cancel a tenant's product subscriptions. |
| `Central/Controllers/CompanyRegistrationController.cs` | Anonymous `POST /central/public/api/v1/tenants/register` → 201 `{ companyName, adminEmail, products, message }` (no Location header), 400, 409. Reuses the global account when the email already has one. |
| `Central/Contracts/Tenant/TenantRequests.cs` | `RegisterCompanyRequest` (`companyName`, `companyEmail`, optional `adminFullName`, `defaultLocale`, `products`) and `ActivateSubscriptionRequest` (`expiresAt`). |
| `Authorization/AuthorizationPolicies.cs` | Policy names: `TenantUser` (access token), `AccountSession` (access or workspace-selection token) and `PlatformOperator` (API key). None accepts a password-reset token. |
| `Authorization/PermissionAuthorization.cs` | `[HasPermission("platform.users.manage")]` + policy provider + handler: checks the caller's EFFECTIVE permissions (roles x subscriptions, live data) through `IAccessControlService`. |
| `Authorization/PlatformApiKeyAuthentication.cs` | `X-Api-Key` authentication for the internal platform-operator API (`PlatformOperator:ApiKey`). |
| `MultiTenants/Controllers/MultiTenantApiRoutes.cs` | Route registry for tenant endpoints: `user-management-service/tenant/{public,protected}/api/v1/...` (used as the controller's `[Route]`) + relative `ById`. No route carries a tenant id. **Never hard-code routes in controllers.** |
| `MultiTenants/Controllers/AuthController.cs` | Anonymous `POST .../auth/login` `{ email, password, companyName? }` and `POST .../auth/change-password` `{ email, currentPassword, newPassword }` for the global account. `[SkipTenantResolution]`: the handlers choose the company. |
| `MultiTenants/Controllers/AccountController.cs` | `GET .../account/workspaces` and `POST .../account/workspaces/select` (pick or switch company; workspace-selection or access token). |
| `MultiTenants/Controllers/AccessController.cs`, `RolesController.cs` | `GET /access/me`, `GET /access/permissions`; role CRUD (`platform.roles.read` / `platform.roles.manage`). |
| `MultiTenants/Controllers/UsersController.cs` | `GET/POST /users`, `GET /users/me`, `GET/PATCH/DELETE /users/{id}`, `POST /users/{id}/resend-otp` for the company in the caller's JWT; reads need `platform.users.read`, writes `platform.users.manage`. |
| `MultiTenants/Controllers/OrdersController.cs` | Sample thin controller: contract → command/query → `IMediator`, correct status codes, `ProducesResponseType` for Swagger. |
| `MultiTenants/Contracts/Order/CreateOrderRequest.cs`, `UpdateOrderRequest.cs` | HTTP request bodies (API contract, separate from commands). |
| `Middleware/TenantContextMiddleware.cs` | Resolves the tenant once per protected request from the JWT `tenant_id` claim and stores it in `HttpContext.Items` (no valid claim → 403); skips central, health, swagger, unmatched routes and `[SkipTenantResolution]` endpoints (public sign-in). |
| `Middleware/ValidationBehavior.cs` | MediatR pipeline step: runs all validators, throws `ValidationException` (property → messages). |
| `Middleware/GlobalExceptionHandler.cs` | `IExceptionHandler`: typed exceptions → RFC 7807 ProblemDetails with `errorCode`, `traceId` and (validation) `errors`; unknown exceptions → 500 with a generic message. |
| `Services/CurrentUserAccessor.cs` | Reads `user_id` (or NameIdentifier) from the JWT. |
| `appsettings.json` | Shared settings (logging, Swagger routes). |
| `appsettings.Development.json` / `.Test.json` / `.Staging.json` / `.Production.json` | Per-environment overrides. **Placeholders only** — real secrets via environment variables (`Section__Key`). Staging/Production secrets are intentionally empty so the app refuses to start without them. Test disables RabbitMQ/Outbox. |
| `Properties/launchSettings.json` | Local run profiles (ports + `ASPNETCORE_ENVIRONMENT`) used by `make run-*` and F5. |
| `WebAPI.http` | Clickable requests (REST Client / Visual Studio). |

---

## 8. `tests/`

### `ArchitecturalTests/` (no database, fast)

| File | Rule enforced |
|---|---|
| `ArchitecturalTests.csproj` | NetArchTest.Rules + Shouldly + xUnit; references all 4 layers. |
| `Rules/AssemblyResolver.cs` | Loads layer assemblies by name (shared helper). |
| `Rules/Domain_Should_Not_HaveDependencyOn_OtherProjects.cs` | Domain ↛ Application/Infrastructure/WebAPI/EF Core. |
| `Rules/Application_Should_Not_DependOn_WebOrInfrastructure.cs` | Application ↛ Infrastructure/WebAPI. |
| `Rules/Infrastructure_Should_Not_DependOn_WebAPI.cs` | Infrastructure ↛ WebAPI. |
| `Rules/Handlers_And_Validators_Should_Be_Sealed.cs` | `*Handler` / `*Validator` classes are sealed. |
| `Rules/Controllers_Should_Not_Use_EntityFramework.cs` | Controllers never touch EF Core/Infrastructure (thin controllers). |
| `Rules/Entities_Should_Have_Private_Setters.cs` | `BaseEntity` descendants expose no public setters. |

### `WebApiTests/`

| File | What / Why |
|---|---|
| `WebApiTests.csproj` | Mvc.Testing (in-memory server), Respawn, Shouldly, xUnit. |
| `AssemblyInfo.cs` | Disables parallel execution (shared databases). |
| `Infrastructure/TestWebApplicationFactory.cs` | Boots the real API in `Test` environment, removes background services, relaxes JWT issuer/audience. |
| `Infrastructure/TestDatabaseManager.cs` | Respawn reset of the central DB; drops test tenant DBs. |
| `Fixtures/DatabaseLifetimeFixture.cs` | Collection fixture: cleanup once after all DB tests. |
| `Fixtures/FunctionalTestBase.cs` | Base class: `Client`, `Factory`, `CreateTenantAsync()` (registers + provisions a tenant). |
| `Helpers/TenantHttpClientExtensions.cs` | `SendAsTenantAsync(...)` with a signed test JWT (`user_id`, `tenant_id`), `SendWithRolesAsync(...)` (token without `tenant_id`), `SendWithBearerAsync(...)` (token from `/auth/login`). |
| `Helpers/JsonTestOptions.cs` | Web JSON defaults + string enums for reading responses. |
| `Health/HealthEndpointTests.cs` | Smoke test: app boots, `/health` = 200 (no DB needed). |
| `Order/OrderEntityTests.cs` | Pure domain tests (no DB). |
| `User/UsersAndAuthFlowTests.cs` | Company registration → OTP email (company name, no tenant id) → OTP login → change-password → login → invite / CRUD / resend OTP; case-insensitive company name; generic 401 for unknown company/email/password; inactive company; company A token never reaches company B's users (even with `?tenantId=` / `X-Tenant-Id`); removed `/tenants/{id}/...` routes → 404; token without `tenant_id` and password-reset token → 403; duplicate company → 409. |
| `Common/BuildingBlocksTests.cs` | Exception → ProblemDetails mapping, pagination maths, outbox payload round-trip (no DB). |
| `Order/OrdersControllerTests.cs` | End-to-end create/get, validation, 409 duplicate, soft delete → 404, 401 without token. |

---

## 9. `deployments/` and `docs/`

| File | What / Why |
|---|---|
| `deployments/Dockerfile` | Multi-stage build; restore layer cached (nuget.org only, no secrets); runtime image with `/health` HEALTHCHECK. |
| `deployments/{dev,staging,production}-app-stack.yml` | Docker Swarm services per environment; image `${REGISTRY}/user-management-service:<env>`; secrets injected as `${VARIABLES}` → `Section__Key` env vars. Create the overlay network once; adjust ports. |
| `.github/workflows/ci.yml` | GitHub Actions on every push / PR: restore, zero-warning build, ALL tests against a PostgreSQL service container. Add a deploy job (SSH → `manual-deploy.sh`) when you have a server. |
| `deployments/manual-deploy.sh` | Build → push → `docker stack rm/deploy` → prune. Same steps for CI and manual hotfixes; production asks for confirmation unless `CONFIRM_PRODUCTION=yes`. |
| `docs/developer-guidelines.md` | Team workflow, checklists, migration ownership, commit types. |
| `docs/adding-a-new-feature.md` | Step-by-step recipe to add a module by copying Order. |
| `docs/postman/*.json` | Postman collection + local environment (`baseUrl`, `companyName`, `token`, `userId`). |

---

## 10. How a request flows (POST /orders)

```
1. Client  ── POST /user-management-service/tenant/protected/api/v1/orders  (Bearer JWT with tenant_id)
2. UseExceptionHandler + GlobalExceptionHandler  wraps everything → exceptions to ProblemDetails
3. Authentication / Authorization        JWT validated, [Authorize] satisfied
4. TenantContextMiddleware               HttpTenantContextResolver → tenant Active? → HttpContext.Items
5. OrdersController.Create               CreateOrderRequest → CreateOrderCommand → IMediator.Send
6. ValidationBehavior                    CreateOrderCommandValidator (400/422 on failure)
7. CreateOrderCommandHandler             duplicate check → OrderEntity.Create → transaction:
                                         OrderRepository.AddAsync + outbox row → SaveChanges → Commit
     └─ TenantUnitOfWork.DbContext       TenantDbContextFactory → TenantConnectionStringProvider → tenant DB
     └─ AuditableEntitySaveChangesInterceptor fills CreatedAt / CreatedBy
8. Controller                            201 Created + Location header + OrderDto
9. OutboxProcessor (background)          reads tenant outbox → publishes IntegrationEvent<T> → marks processed
```

## 11. How a new tenant appears

```
Identity service ── identity.tenant.created ──► RabbitMQ (central-identity-service-exchange)
   └─► queue tenant-created-central-user-management-service-queue
        └─► CreateTenantConsumer
              ├─ CreateTenantCommand → TenantEntity saved in Central DB
              └─ TenantDatabaseProvisioner.ProvisionAsync → CREATE DATABASE + migrations
```
Deploying new tenant migrations later: `make migrate-tenant-<env>` (or `dotnet WebAPI.dll migrate-all-tenants`).

---

## 12. Ideas for optional modules (not included)

Add them only when your service needs them:

| Module | Where it would live |
|---|---|
| Permission checks (policy-based `[Authorize(Policy = ...)]`, permissions from JWT claims) | `WebAPIDependencyInjection.cs`, `Infrastructure/Security` |
| Sub-tenant synchronisation (`identity.subtenant.*` consumers) | `*/Central/External/SubTenant` |
| Tenant reference-data seeding (`seed-all-tenants` command) | `Infrastructure/MultiTenants/Database/Seed`, `Program.cs` |
| Excel import/export (e.g. ClosedXML) | `Application/Common/Import`, `Infrastructure/Common/Import` |
| Outbox locking for multiple replicas (`FOR UPDATE SKIP LOCKED`) | `Infrastructure/Messaging/OutboxStore.cs` |

## 13. Design notes

* No private NuGet feed: every building block (BaseEntity, exceptions, unit of work, outbox, pagination) is source code in this repository.
* Errors follow RFC 7807 ProblemDetails, so any HTTP client understands them.
* No real hosts/passwords/keys in appsettings or stack files.
* One `TenantConnectionStringHelper` instead of several copies of connection-string code.
* `TenantUnitOfWork` disposes the tenant `DbContext` it creates.
* CORS policy `AllowSpa` registered in `AddWebAPI` with origins from configuration; `/health` endpoint mapped (used by Docker HEALTHCHECK).
* `TenantDbContextDesignTimeFactory` so tenant migrations can be generated without a running tenant.
