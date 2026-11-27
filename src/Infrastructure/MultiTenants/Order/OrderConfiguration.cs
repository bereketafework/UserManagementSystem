// =============================================================================
// FILE    : OrderConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> Order   (SAMPLE FEATURE)
// PURPOSE : EF Core mapping of OrderEntity -> "Orders" table in each tenant DB:
//           key, required columns, lengths, enum-as-int, money precision,
//           unique index on OrderNumber.
// WHY     : Fluent configuration keeps Domain persistence-ignorant. Discovered
//           automatically by TenantDbContext (namespace contains "MultiTenants").
//           Length constants come from OrderEntity -> DB and validators agree.
// =============================================================================
using Domain.MultiTenants.Order;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.MultiTenants.Order;

public sealed class OrderConfiguration : IEntityTypeConfiguration<OrderEntity>
{
    public void Configure(EntityTypeBuilder<OrderEntity> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.OrderNumber)
            .IsRequired()
            .HasMaxLength(OrderEntity.OrderNumberMaxLength);

        builder.Property(e => e.CustomerName)
            .IsRequired()
            .HasMaxLength(OrderEntity.CustomerNameMaxLength);

        builder.Property(e => e.OrderDate)
            .IsRequired();

        builder.Property(e => e.TotalAmount)
            .HasPrecision(18, 2);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.Notes)
            .HasMaxLength(OrderEntity.NotesMaxLength);

        // Unique among non-deleted orders (PostgreSQL partial index).
        builder.HasIndex(e => e.OrderNumber)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        builder.HasIndex(e => e.Status);
    }
}
