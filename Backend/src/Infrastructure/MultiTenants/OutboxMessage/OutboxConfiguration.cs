// =============================================================================
// FILE    : OutboxConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> OutboxMessage
// PURPOSE : Maps the OutboxMessage table into the TENANT database.
// WHY     : Outbox pattern - events are first INSERTED into this table in the
//           same transaction as the business data, then the
//           OutboxProcessor background service (Infrastructure/Messaging) publishes them to RabbitMQ.
//           Central and Tenant outboxes are separate tables in separate DBs
//           (an event is either Central or Tenant, never both).
//           There is one copy of this class per namespace so that
//           TenantDbContext picks up its own configuration.
// =============================================================================
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutboxMessageEntity = Application.Abstractions.Messaging.OutboxMessage;

namespace Infrastructure.MultiTenants.OutboxMessage;

public sealed class OutboxConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Type).IsRequired().HasMaxLength(500);
        builder.Property(t => t.Data).IsRequired();
        builder.Property(t => t.ExchangeName).IsRequired().HasMaxLength(200);
        builder.Property(t => t.RoutingKey).IsRequired().HasMaxLength(200);
        builder.HasIndex(t => new { t.ProcessedAt, t.OccurredAt });
    }
}
