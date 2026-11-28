// =============================================================================
// FILE    : RegisterTenantCommand.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterTenant
// PURPOSE : Register a NEW tenant through this service's own API (instead of
//           waiting for an identity-service event): stores the tenant in the
//           central DB, creates + migrates its database, activates it.
// INPUT   : DisplayName (unique, case-insensitive), optional IANA/Windows
//           TimeZone (default "UTC") and culture DefaultLocale (default "en-US").
// =============================================================================
using MediatR;

namespace Application.Central.External.Tenant.RegisterTenant;

public sealed record RegisterTenantCommand(
    string DisplayName,
    string? TimeZone,
    string? DefaultLocale) : IRequest<TenantDto>;
