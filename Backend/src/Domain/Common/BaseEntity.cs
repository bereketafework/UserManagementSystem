// =============================================================================
// FILE    : BaseEntity.cs
// LAYER   : Domain -> Common
// PURPOSE : Base class for every aggregate / entity owned by this service.
//           Provides:
//             - Id            : Guid (time-ordered v7, so B-tree inserts stay
//                               sequential and rows sort by creation order)
//             - Audit fields  : CreatedAt/By, UpdatedAt/By - filled
//                               automatically by
//                               AuditableEntitySaveChangesInterceptor.
//             - Soft delete   : DeletedAt/By + MarkAsDeleted(); TenantDbContext
//                               hides soft-deleted rows with a query filter.
//             - Domain events : RaiseDomainEvent() inside entity methods; the
//                               unit of work publishes them after commit.
// WHY     : Every entity gets the same identity, audit and delete semantics
//           without repeating code. Setters are private/protected so outside
//           code cannot fake audit data (EF Core writes through backing fields).
// =============================================================================
namespace Domain.Common;

public abstract class BaseEntity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected BaseEntity()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid Id { get; protected set; }

    public DateTime CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public Guid? DeletedBy { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    // Soft delete. The audit interceptor fills DeletedBy if it is not given here.
    public virtual void MarkAsDeleted(Guid? deletedBy = null)
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;
    }

    // Undo a soft delete (e.g. a person removed from a company is invited again).
    protected void Restore()
    {
        DeletedAt = null;
        DeletedBy = null;
    }

    // Methods (not a property) so EF Core never tries to map the collection.
    public IReadOnlyList<IDomainEvent> GetDomainEvents() => _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }
}
