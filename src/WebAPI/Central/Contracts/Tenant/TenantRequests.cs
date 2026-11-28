// =============================================================================
// FILE    : TenantRequests.cs
// LAYER   : WebAPI -> Central -> Contracts -> Tenant
// PURPOSE : HTTP request bodies of the tenant administration endpoints (API
//           contract, kept separate from the Application commands).
// EXAMPLE : POST  .../tenants              { "displayName": "Acme", "timeZone": "Africa/Addis_Ababa", "defaultLocale": "en-US" }
//           PATCH .../tenants/{id}/status  { "status": "Suspended" }
// =============================================================================
using Domain.Central.External.Tenant;

namespace WebAPI.Central.Contracts.Tenant;

public sealed class RegisterTenantRequest
{
    public required string DisplayName { get; init; }

    public string? TimeZone { get; init; }

    public string? DefaultLocale { get; init; }
}

public sealed class ChangeTenantStatusRequest
{
    public required TenantStatus Status { get; init; }
}
