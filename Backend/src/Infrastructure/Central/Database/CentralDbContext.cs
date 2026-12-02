// =============================================================================
// FILE    : CentralDbContext.cs
// LAYER   : Infrastructure -> Central -> Database
// PURPOSE : EF Core context for the service's single CENTRAL database.
// WHAT LIVES IN CENTRAL DB
//   - Tenants             : local copy of tenants (from identity service events)
//   - UserAccounts        : global identities (one per email, one password)
//   - TenantMemberships   : which accounts belong to which tenants
//   - TenantSubscriptions : which products (ERP/LMS/EMR) each tenant bought
//   - OutboxMessages      : CENTRAL integration events waiting to be published
//   (add here anything that is shared by all tenants, never tenant data)
// WHY     : Per-database multi-tenancy = 1 central DB + 1 DB per tenant.
//           OnModelCreating only applies IEntityTypeConfiguration classes whose
//           namespace contains "Central", so tenant tables never leak in here.
// MIGRATIONS: make add-central-migration NAME=xxx -> Central/Database/Migrations
// =============================================================================
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Infrastructure.Central.External.Tenant;
using Microsoft.EntityFrameworkCore;
using OutboxMessageEntity = Application.Abstractions.Messaging.OutboxMessage;

namespace Infrastructure.Central.Database;

public sealed class CentralDbContext : DbContext
{
    public CentralDbContext(DbContextOptions<CentralDbContext> options)
        : base(options)
    {
    }

    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();

    public DbSet<UserAccountEntity> UserAccounts => Set<UserAccountEntity>();

    public DbSet<TenantMembershipEntity> TenantMemberships => Set<TenantMembershipEntity>();

    public DbSet<TenantSubscriptionEntity> TenantSubscriptions => Set<TenantSubscriptionEntity>();

    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CentralDbContext).Assembly,
            type => type.Namespace?.Contains("Central", StringComparison.Ordinal) == true);

        // Tenant identifiers for self-registered tenants start at 1000.
        modelBuilder.HasSequence<int>(TenantConfiguration.IdentifierSequence).StartsAt(1000);

        base.OnModelCreating(modelBuilder);
    }
}
