// =============================================================================
// FILE    : CreateTenantCommand.cs
// LAYER   : Application -> Central -> External -> Tenant -> CreateTenant
// PURPOSE : Command (CQRS "write") that stores a local copy of a tenant created
//           by Identity Service.
// WHY     : Sent by Infrastructure/Central/External/Tenant/CreateTenantConsumer
//           when the `identity.tenant.created` event arrives from RabbitMQ.
//           Folder naming = <Feature>/<UseCase>/ : one folder per use case
//           holding Command + Handler (+ Validator).
// =============================================================================
using HST.Common.Identity.Enums;
using MediatR;

namespace Application.Central.External.Tenant.CreateTenant;

public sealed record CreateTenantCommand(
    Guid TenantId,
    int Identifier,
    string Name,
    TenantStatusType Status,
    DateTime CreatedAt,
    bool SharedDatabaseServer,
    bool SharedFileServer,
    InfrastructureAIModeType AiMode,
    string? DbHostHash,
    string? DbPortHash,
    string? DbUsernameHash,
    string? DbPasswordHash,
    string TimeZone = "",
    string DefaultLocale = "") : IRequest<Guid>;
