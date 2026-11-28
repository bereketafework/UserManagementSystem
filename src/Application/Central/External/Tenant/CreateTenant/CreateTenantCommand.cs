// =============================================================================
// FILE    : CreateTenantCommand.cs
// LAYER   : Application -> Central -> External -> Tenant -> CreateTenant
// PURPOSE : Command (CQRS "write") that stores a local copy of a tenant created
//           by the identity service.
// WHY     : Sent by Infrastructure/Central/External/Tenant/CreateTenantConsumer
//           when the `identity.tenant.created` event arrives from RabbitMQ.
//           Folder naming = <Feature>/<UseCase>/ : one folder per use case
//           holding Command + Handler (+ Validator).
// =============================================================================
using Domain.Central.External.Tenant;
using MediatR;

namespace Application.Central.External.Tenant.CreateTenant;

public sealed record CreateTenantCommand(
    Guid TenantId,
    int Identifier,
    string DisplayName,
    string Name,
    TenantStatus Status,
    DateTime CreatedAt,
    bool SharedDatabaseServer,
    string? DbHostHash,
    string? DbPortHash,
    string? DbUsernameHash,
    string? DbPasswordHash,
    string TimeZone = "",
    string DefaultLocale = "") : IRequest<Guid>;
