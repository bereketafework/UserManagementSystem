// =============================================================================
// FILE    : TenantSubscriptionEntity.cs
// LAYER   : Domain -> Central -> Subscription
// PURPOSE : A company's subscription to one product (ERP, LMS, EMR), stored in
//           the CENTRAL database. One row per (company, product); renewing or
//           cancelling updates the row.
// RULE    : A subscription counts only while Status = Active and it has not
//           expired (IsActiveAt). Permissions of products without an active
//           subscription are never effective (Domain/Common/Access/AccessEvaluator).
// =============================================================================
using Domain.Common;
using Domain.Common.Access;
using Domain.Common.Exceptions;

namespace Domain.Central.Subscription;

public sealed class TenantSubscriptionEntity : BaseEntity
{
    // Used by EF Core when hydrating rows from the database.
    private TenantSubscriptionEntity()
    {
        ProductCode = string.Empty;
    }

    private TenantSubscriptionEntity(Guid tenantId, string productCode)
    {
        TenantId = tenantId;
        ProductCode = productCode;
    }

    public Guid TenantId { get; private set; }

    public string ProductCode { get; private set; }

    public SubscriptionStatus Status { get; private set; }

    public DateTime StartedAt { get; private set; }

    public DateTime? ExpiresAt { get; private set; }

    public static TenantSubscriptionEntity Create(Guid tenantId, string productCode, DateTime utcNow, DateTime? expiresAt)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("A tenant id is required.", nameof(tenantId));
        }

        ProductDefinition product = ProductCatalog.Find(productCode) is { IsCore: false } found
            ? found
            : throw new BadRequestException($"'{productCode}' is not a product a company can subscribe to.");

        var subscription = new TenantSubscriptionEntity(tenantId, product.Code);
        subscription.Activate(utcNow, expiresAt);
        return subscription;
    }

    // Starts a new period when the subscription is not currently running,
    // otherwise only moves the expiry date (renewal).
    public void Activate(DateTime utcNow, DateTime? expiresAt)
    {
        DateTime now = DomainGuard.ToUtc(utcNow);
        DateTime? expiry = expiresAt is null ? null : DomainGuard.ToUtc(expiresAt.Value);
        if (expiry <= now)
        {
            throw new BadRequestException("The expiry date must be in the future.");
        }

        if (!IsActiveAt(now))
        {
            StartedAt = now;
        }

        Status = SubscriptionStatus.Active;
        ExpiresAt = expiry;
    }

    public void Cancel(DateTime utcNow)
    {
        Status = SubscriptionStatus.Cancelled;
        ExpiresAt = DomainGuard.ToUtc(utcNow);
    }

    public bool IsActiveAt(DateTime utcNow) =>
        Status == SubscriptionStatus.Active
        && (ExpiresAt is null || ExpiresAt.Value > DomainGuard.ToUtc(utcNow));
}
