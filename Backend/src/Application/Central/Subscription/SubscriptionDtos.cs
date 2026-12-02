// =============================================================================
// FILE    : SubscriptionDtos.cs
// LAYER   : Application -> Central -> Subscription
// PURPOSE : DTOs for products and company subscriptions (public product list
//           and the platform-operator API).
// =============================================================================
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common.Access;

namespace Application.Central.Subscription;

public sealed record ProductDto(string Code, string Name, string Description);

public sealed record SubscriptionDto(
    string ProductCode,
    string ProductName,
    SubscriptionStatus Status,
    DateTime StartedAt,
    DateTime? ExpiresAt,
    bool IsActive);

public sealed record TenantSummaryDto(
    Guid TenantId,
    string CompanyName,
    TenantStatus Status,
    IReadOnlyList<string> Products);

internal static class SubscriptionDtoMapper
{
    public static ProductDto ToDto(this ProductDefinition product) => new(product.Code, product.Name, product.Description);

    public static SubscriptionDto ToDto(this TenantSubscriptionEntity entity, DateTime utcNow) => new(
        entity.ProductCode,
        ProductCatalog.Find(entity.ProductCode)?.Name ?? entity.ProductCode,
        entity.Status,
        entity.StartedAt,
        entity.ExpiresAt,
        entity.IsActiveAt(utcNow));
}
