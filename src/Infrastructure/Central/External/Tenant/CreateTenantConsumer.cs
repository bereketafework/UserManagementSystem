// =============================================================================
// FILE    : CreateTenantConsumer.cs
// LAYER   : Infrastructure -> Central -> External -> Tenant
// PURPOSE : MassTransit consumer for the identity service's `identity.tenant.created`
//           event. It:
//             1. saves a local TenantEntity via CreateTenantCommand (MediatR)
//             2. provisions the tenant database (create DB + run migrations)
// WHY     : This is how a NEW TENANT becomes usable in this service without
//           any manual step. Consumers are thin: they translate the message
//           into a command and let Application do the work.
//           Idempotent: re-delivered messages do not create duplicates.
// WIRING  : queue/exchange binding is in Messaging/RabbitMqConfiguration.cs
// =============================================================================
using Application.Abstractions.Interfaces;
using Application.Central.External.Tenant.CreateTenant;
using Domain.Central.External.Tenant;
using Infrastructure.Messaging;
using MassTransit;
using MediatR;

namespace Infrastructure.Central.External.Tenant;

public sealed class CreateTenantConsumer(
    IMediator mediator,
    ITenantRepository tenantRepository,
    ITenantDatabaseProvisioner tenantDatabaseProvisioner) : IConsumer<IntegrationEvent<TenantCreatedEvent>>
{
    public async Task Consume(ConsumeContext<IntegrationEvent<TenantCreatedEvent>> context)
    {
        ArgumentNullException.ThrowIfNull(context);

        TenantCreatedEvent evt = context.Message.Data;

        TenantEntity? existingTenant = await tenantRepository.GetByIdAsync(evt.TenantId, context.CancellationToken);
        if (existingTenant is null)
        {
            string tenantDatabaseName = tenantDatabaseProvisioner.BuildDatabaseName(evt.Identifier);
            var command = new CreateTenantCommand(
                evt.TenantId,
                evt.Identifier,
                evt.Name,
                tenantDatabaseName,
                evt.Status,
                evt.CreatedAt,
                evt.SharedDatabaseServer,
                evt.DbHostHash,
                evt.DbPortHash,
                evt.DbUsernameHash,
                evt.DbPasswordHash,
                evt.TimeZone ?? string.Empty,
                evt.DefaultLocale ?? string.Empty);

            await mediator.Send(command, context.CancellationToken);
        }

        await tenantDatabaseProvisioner.ProvisionAsync(evt.TenantId, context.CancellationToken);
    }
}
