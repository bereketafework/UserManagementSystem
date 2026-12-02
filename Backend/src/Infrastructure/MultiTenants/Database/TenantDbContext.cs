// =============================================================================
// FILE    : TenantDbContext.cs
// LAYER   : Infrastructure -> MultiTenants -> Database
// PURPOSE : EF Core context for ONE TENANT's database. Every tenant database
//           has the same schema (same migrations) but different data.
// WHY / HOW
//   - Not registered with AddDbContext: TenantDbContextFactory creates it per
//     request with the connection string of the current tenant.
//   - OnModelCreating applies only configurations whose namespace contains
//     "MultiTenants" (central tables stay out).
//   - Global SOFT-DELETE filter: every entity with a DeletedAt column is
//     filtered with `DeletedAt == null`, so soft-deleted rows are invisible to
//     normal queries. Use `.IgnoreQueryFilters()` when you really need them.
// ADD A TABLE: add a DbSet below + an IEntityTypeConfiguration in
//              Infrastructure/MultiTenants/<Feature>/ + a tenant migration.
// =============================================================================
using System.Linq.Expressions;
using Domain.MultiTenants.Branding;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OutboxMessageEntity = Application.Abstractions.Messaging.OutboxMessage;

namespace Infrastructure.MultiTenants.Database;

public sealed class TenantDbContext : DbContext
{
    private const string SoftDeleteFilterName = "SoftDelete";

    public TenantDbContext(DbContextOptions<TenantDbContext> options)
        : base(options)
    {
    }

    // Infrastructure tables
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();

    // Feature tables (one line per aggregate)
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<RoleEntity> Roles => Set<RoleEntity>();

    public DbSet<CompanyBrandingEntity> CompanyBranding => Set<CompanyBrandingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TenantDbContext).Assembly,
            type => type.Namespace?.Contains("MultiTenants", StringComparison.Ordinal) == true);

        ApplySoftDeleteQueryFilters(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned() || entityType.BaseType is not null
                || entityType.ClrType.GetProperty("DeletedAt") is null)
            {
                continue;
            }

            ParameterExpression parameter = Expression.Parameter(entityType.ClrType, "e");

            MethodCallExpression deletedAtProperty = Expression.Call(
                typeof(EF),
                nameof(EF.Property),
                [typeof(DateTime?)],
                parameter,
                Expression.Constant("DeletedAt"));

            BinaryExpression notDeleted = Expression.Equal(
                deletedAtProperty,
                Expression.Constant(null, typeof(DateTime?)));

            entityType.SetQueryFilter(SoftDeleteFilterName, Expression.Lambda(notDeleted, parameter));
        }
    }
}
