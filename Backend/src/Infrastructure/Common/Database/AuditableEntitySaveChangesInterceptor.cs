// =============================================================================
// FILE    : AuditableEntitySaveChangesInterceptor.cs
// LAYER   : Infrastructure -> Common -> Database
// PURPOSE : EF Core interceptor that fills audit columns automatically on every
//           SaveChanges / SaveChangesAsync:
//             Added    -> CreatedAt (UTC) + CreatedBy (current user)
//             Modified -> UpdatedAt + UpdatedBy, CreatedAt/By protected
//             Soft-deleted (DeletedAt set) -> DeletedBy if missing
// WHY     : Developers never write `entity.UpdatedAt = DateTime.UtcNow` by
//           hand, and audit data is consistent across ALL entities.
//           Attached to both CentralDbContext and TenantDbContext.
// LIMITS  : Raw SQL, ExecuteUpdate and ExecuteDelete bypass interceptors.
// =============================================================================
using Application.Abstractions.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Infrastructure.Common.Database;

public sealed class AuditableEntitySaveChangesInterceptor(
    ICurrentUserAccessor? currentUserAccessor = null,
    TimeProvider? timeProvider = null) : SaveChangesInterceptor
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        UpdateAuditableEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        UpdateAuditableEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateAuditableEntities(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        context.ChangeTracker.DetectChanges();
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        Guid? userId = currentUserAccessor?.GetUserId();

        foreach (EntityEntry entry in context.ChangeTracker.Entries()
                     .Where(entry => entry.State is EntityState.Added or EntityState.Modified))
        {
            if (entry.State is EntityState.Added)
            {
                SetTimestamp(entry, "CreatedAt", utcNow, onlyWhenMissing: true);
                SetUserId(entry, "CreatedBy", userId, onlyWhenMissing: true);
            }
            else
            {
                SetTimestamp(entry, "UpdatedAt", utcNow, onlyWhenMissing: false);
                SetUserId(entry, "UpdatedBy", userId, onlyWhenMissing: false);
                ProtectCreationProperty(entry, "CreatedAt");
                ProtectCreationProperty(entry, "CreatedBy");

                if (entry.Metadata.FindProperty("DeletedAt") is not null
                    && entry.Property("DeletedAt").CurrentValue is not null)
                {
                    SetUserId(entry, "DeletedBy", userId, onlyWhenMissing: true);
                }
            }
        }
    }

    private static void SetTimestamp(
        EntityEntry entry,
        string propertyName,
        DateTimeOffset utcNow,
        bool onlyWhenMissing)
    {
        IProperty? metadata = entry.Metadata.FindProperty(propertyName);
        if (metadata is null)
        {
            return;
        }

        PropertyEntry property = entry.Property(propertyName);
        if (onlyWhenMissing && property.CurrentValue is not null
            && !Equals(property.CurrentValue, default(DateTime))
            && !Equals(property.CurrentValue, default(DateTimeOffset)))
        {
            return;
        }

        Type propertyType = Nullable.GetUnderlyingType(metadata.ClrType) ?? metadata.ClrType;
        if (propertyType == typeof(DateTime))
        {
            property.CurrentValue = utcNow.UtcDateTime;
        }
        else if (propertyType == typeof(DateTimeOffset))
        {
            property.CurrentValue = utcNow;
        }
    }

    private static void SetUserId(
        EntityEntry entry,
        string propertyName,
        Guid? userId,
        bool onlyWhenMissing)
    {
        IProperty? metadata = entry.Metadata.FindProperty(propertyName);
        if (!userId.HasValue || metadata is null
            || (Nullable.GetUnderlyingType(metadata.ClrType) ?? metadata.ClrType) != typeof(Guid))
        {
            return;
        }

        PropertyEntry property = entry.Property(propertyName);
        if (!onlyWhenMissing || property.CurrentValue is null
            || Equals(property.CurrentValue, Guid.Empty))
        {
            property.CurrentValue = userId.Value;
        }
    }

    private static void ProtectCreationProperty(EntityEntry entry, string propertyName)
    {
        if (entry.Metadata.FindProperty(propertyName) is not null)
        {
            entry.Property(propertyName).IsModified = false;
        }
    }
}
