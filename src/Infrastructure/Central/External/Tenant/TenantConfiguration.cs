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
    public void Configure(EntityTypeBuilder<TenantEntity> builder)
    {
        builder.HasKey(e => e.TenantId);
        builder.Property(e => e.TenantId).ValueGeneratedNever();

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);

        builder.Property(e => e.SharedDatabaseServer)
            .HasColumnName("SharedDbServer");
    }
}
