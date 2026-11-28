<!--
  FILE    : docs/adding-a-new-feature.md
  PURPOSE : Step-by-step recipe for adding a new tenant feature (CRUD module)
            by copying the sample "Order" feature.
  WHY     : Every module in every service has the same shape, so reviews
            are fast and anyone can find anything.
-->

# Adding a new feature (example: `Product`)

Copy the **Order** sample and rename `Order` → `Product` everywhere. Work from the inside out:
**Domain → Application → Infrastructure → WebAPI → Tests → Migration**.

## 1. Domain — `src/Domain/MultiTenants/Product/`

| File | What to write |
|---|---|
| `ProductEntity.cs` | `sealed class ProductEntity : BaseEntity`, private setters, private EF constructor, `static Create(...)` factory with validation, behaviour methods (`Update`, `Activate`...), public max-length constants. |
| `ProductStatus.cs` (optional) | Enums with explicit numeric values. |
| `IProductRepository.cs` | Only the queries/commands the use cases need. No `SaveChanges`. |

## 2. Application — `src/Application/MultiTenants/Product/`

| File | What to write |
|---|---|
| `ProductDto.cs` | `sealed record` returned to the API. |
| `ProductDtoMapper.cs` | `internal static ToDto(this ProductEntity)` extension. |
| `CreateProduct/CreateProductCommand.cs` | `sealed record ... : IRequest<ProductDto>` |
| `CreateProduct/CreateProductCommandValidator.cs` | FluentValidation rules (reuse entity length constants). |
| `CreateProduct/CreateProductCommandHandler.cs` | Primary-constructor DI, `ITenantUnitOfWork` transaction, optional outbox event. |
| `UpdateProduct/`, `DeleteProduct/`, `GetProductById/`, `ListProducts/` | Same pattern, one folder per use case. |
| `Events/ProductCreatedEvent.cs` (optional) | Integration-event contract + routing constants. |

Handlers and validators are discovered automatically (MediatR / FluentValidation assembly scanning) – nothing to register.

## 3. Infrastructure — `src/Infrastructure/MultiTenants/Product/`

| File | What to write |
|---|---|
| `ProductConfiguration.cs` | `IEntityTypeConfiguration<ProductEntity>`: table, lengths, indexes, enum conversions, relations. Namespace **must contain `MultiTenants`** so `TenantDbContext` picks it up. |
| `ProductRepository.cs` | Inject `TenantUnitOfWork`, use `unitOfWork.DbContext.Set<ProductEntity>()`, `AsNoTracking()` for reads. |

Then:

1. Add `public DbSet<ProductEntity> Products => Set<ProductEntity>();` to `TenantDbContext.cs`.
2. Register the repository in `TenantDbConfiguration.cs`:
   `services.AddScoped<IProductRepository, ProductRepository>();`

## 4. WebAPI

| File | What to write |
|---|---|
| `MultiTenants/Controllers/MultiTenantApiRoutes.cs` | `public const string Products = ProtectedBaseV1 + "/products";` - put it on the controller as `[Route(MultiTenantApiRoutes.Products)]` and use `[HttpGet(MultiTenantApiRoutes.ById)]` etc. on actions. |
| `MultiTenants/Contracts/Product/CreateProductRequest.cs`, `UpdateProductRequest.cs` | HTTP bodies – field names exactly as in the SDD / endpoint document. |
| `MultiTenants/Controllers/ProductsController.cs` | Thin controller: map request → command → `mediator.Send`. Add the UI screen name in the header comment. |

## 5. Tests — `tests/WebApiTests/Product/`

* `ProductEntityTests.cs` – domain rules (no database).
* `ProductsControllerTests.cs` – inherit `FunctionalTestBase`, call `CreateTenantAsync()`, use `Client.SendAsTenantAsync(...)`.

## 6. Migration (DB migration owner only)

```bash
make add-tenant-migration NAME=AddProducts
make migrate-tenant-dev
```

## 7. Before you commit

```bash
make format
make build-strict
make test
```

Commit message: `feat(product): add product CRUD endpoints`.
