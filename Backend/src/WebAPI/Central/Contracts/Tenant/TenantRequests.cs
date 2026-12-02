// =============================================================================
// FILE    : TenantRequests.cs
// LAYER   : WebAPI -> Central -> Contracts -> Tenant
// PURPOSE : HTTP request bodies of the central endpoints:
//             RegisterCompanyRequest    - public company registration; Products
//                                         are product codes ("erp", "lms", "emr")
//             ActivateSubscriptionRequest - platform operator starts / renews a
//                                         subscription (null ExpiresAt = no end)
// =============================================================================
namespace WebAPI.Central.Contracts.Tenant;

public sealed class RegisterCompanyRequest
{
    public required string CompanyName { get; init; }

    public required string CompanyEmail { get; init; }

    public string? AdminFullName { get; init; }

    public string? DefaultLocale { get; init; }

    public IReadOnlyList<string>? Products { get; init; }
}

public sealed class ActivateSubscriptionRequest
{
    public DateTime? ExpiresAt { get; init; }
}
