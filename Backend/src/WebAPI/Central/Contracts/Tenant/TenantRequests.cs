// =============================================================================
// FILE    : TenantRequests.cs
// LAYER   : WebAPI -> Central -> Contracts -> Tenant
// PURPOSE : HTTP request body for public company registration.
// =============================================================================
namespace WebAPI.Central.Contracts.Tenant;

public sealed class RegisterCompanyRequest
{
    public required string CompanyName { get; init; }

    public required string CompanyEmail { get; init; }

    public string? AdminFullName { get; init; }

    public string? DefaultLocale { get; init; }
}
