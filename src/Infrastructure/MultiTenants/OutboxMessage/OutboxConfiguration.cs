// =============================================================================
// FILE    : OutboxConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> OutboxMessage
// PURPOSE : Maps the HST OutboxMessage table into the TENANT database.
// WHY     : Outbox pattern - events are first INSERTED into this table in the
//           same transaction as the business data, then the HST
//           OutboxProcessor background service publishes them to RabbitMQ.
//           Central and Tenant outboxes are separate tables in separate DBs
//           (an event is either Central or Tenant, never both).
//           There is one copy of this class per namespace so that
//           TenantDbContext picks up its own configuration.
// =============================================================================
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutboxMessageEntity = HST.Common.Messaging.Models.OutboxMessage;

namespace Infrastructure.MultiTenants.OutboxMessage;

public sealed class OutboxConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> builder)
    {
        builder.HasKey(t => t.Id);
        builder.HasIndex(t => new { t.ProcessedAt, t.OccurredAt });
    }
}
