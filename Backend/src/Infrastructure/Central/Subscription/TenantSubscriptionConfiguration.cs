// =============================================================================
// FILE    : TenantSubscriptionConfiguration.cs
// LAYER   : Infrastructure -> Central -> Subscription
// PURPOSE : EF Core mapping of company product subscriptions (CENTRAL DB):
//           one row per (tenant, product), removed with the tenant (cascade).
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Central.Subscription;

internal sealed class TenantSubscriptionConfiguration : IEntityTypeConfiguration<TenantSubscriptionEntity>
{
    public void Configure(EntityTypeBuilder<TenantSubscriptionEntity> builder)
    {
        builder.ToTable("TenantSubscriptions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ProductCode).IsRequired().HasMaxLength(ProductCatalog.CodeMaxLength);
        builder.Property(e => e.Status).IsRequired().HasConversion<int>();
        builder.Property(e => e.StartedAt).IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.ProductCode }).IsUnique();

        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(e => e.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
