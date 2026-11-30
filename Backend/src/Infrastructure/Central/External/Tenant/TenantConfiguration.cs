// =============================================================================
// FILE    : TenantConfiguration.cs
// LAYER   : Infrastructure -> Central -> External -> Tenant
// PURPOSE : EF Core mapping for TenantEntity (table, key, column names).
// WHY     : Mapping lives in Infrastructure (IEntityTypeConfiguration) so the
//           Domain entity stays free of EF attributes. Picked up automatically
//           by CentralDbContext because the namespace contains "Central".
// =============================================================================
using Domain.Central.External.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Central.External.Tenant;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<TenantEntity>
{
    // PostgreSQL sequence that hands out tenant identifiers (see CentralDbContext).
    public const string IdentifierSequence = "TenantIdentifiers";

    public void Configure(EntityTypeBuilder<TenantEntity> builder)
    {
        builder.HasKey(e => e.TenantId);
        builder.Property(e => e.TenantId).ValueGeneratedNever();

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.DisplayName).IsRequired().HasMaxLength(TenantEntity.DisplayNameMaxLength);
        builder.Property(e => e.CompanyEmail).HasMaxLength(TenantEntity.CompanyEmailMaxLength);
        builder.Property(e => e.DefaultLocale).HasMaxLength(TenantEntity.DefaultLocaleMaxLength);

        // The identifier and database name must never be shared by two tenants.
        builder.HasIndex(e => e.Identifier).IsUnique();
        builder.HasIndex(e => e.Name).IsUnique();
        builder.HasIndex(e => e.Status);

        builder.Property(e => e.SharedDatabaseServer)
            .HasColumnName("SharedDbServer");
    }
}
