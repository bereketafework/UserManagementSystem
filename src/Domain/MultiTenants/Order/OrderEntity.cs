// =============================================================================
// FILE    : OrderEntity.cs
// LAYER   : Domain -> MultiTenants -> Order   (SAMPLE FEATURE - copy & rename)
// PURPOSE : The Order business object. Stored in every TENANT database.
// WHY / RULES (HST Clean Architecture):
//   - Inherits BaseEntity (HST.Shared.Base): Id (Guid), CreatedAt/By,
//     UpdatedAt/By, DeletedAt/By (soft delete), ScopeId, domain events.
//     Audit fields are filled automatically by
//     AuditableEntitySaveChangesInterceptor - never set them by hand.
//   - PRIVATE setters: state changes only through methods (Create, Update,
//     ChangeStatus) so business rules (invariants) can never be bypassed.
//   - Static factory `Create(...)` validates input before an object exists.
//   - Private parameterless constructor exists ONLY for EF Core.
//   - No EF attributes ([Key], [MaxLength]...) - mapping is in
//     Infrastructure/MultiTenants/Order/OrderConfiguration.cs.
//   - Max-length constants are public so validators and EF config reuse them
//     (single source of truth).
// =============================================================================
using HST.Common.Base;
using Shared.ExceptionHandler.Exceptions;

namespace Domain.MultiTenants.Order;

public sealed class OrderEntity : BaseEntity
{
    public const int OrderNumberMaxLength = 50;
    public const int CustomerNameMaxLength = 200;
    public const int NotesMaxLength = 1000;

    public string OrderNumber { get; private set; }

    public string CustomerName { get; private set; }

    public DateTime OrderDate { get; private set; }

    public decimal TotalAmount { get; private set; }

    public OrderStatus Status { get; private set; }

    public string? Notes { get; private set; }

    // Used by EF Core when reading rows from the database. Do not call.
    private OrderEntity()
    {
        OrderNumber = string.Empty;
        CustomerName = string.Empty;
    }

    private OrderEntity(string orderNumber, string customerName, DateTime orderDate, decimal totalAmount, string? notes)
    {
        OrderNumber = orderNumber;
        CustomerName = customerName;
        OrderDate = ToUtc(orderDate);
        TotalAmount = totalAmount;
        Notes = notes;
        Status = OrderStatus.Draft;
    }

    public static OrderEntity Create(
        string orderNumber,
        string customerName,
        DateTime orderDate,
        decimal totalAmount,
        string? notes)
    {
        ValidateRequiredText(orderNumber, nameof(OrderNumber), OrderNumberMaxLength);
        ValidateRequiredText(customerName, nameof(CustomerName), CustomerNameMaxLength);
        ValidateAmount(totalAmount);
        ValidateNotes(notes);

        return new OrderEntity(orderNumber.Trim(), customerName.Trim(), orderDate, totalAmount, notes?.Trim());
    }

    // PATCH-style update: null means "leave unchanged".
    public void Update(string? customerName, DateTime? orderDate, decimal? totalAmount, string? notes)
    {
        EnsureEditable();

        if (customerName is not null)
        {
            ValidateRequiredText(customerName, nameof(CustomerName), CustomerNameMaxLength);
            CustomerName = customerName.Trim();
        }

        if (orderDate.HasValue)
        {
            OrderDate = ToUtc(orderDate.Value);
        }

        if (totalAmount.HasValue)
        {
            ValidateAmount(totalAmount.Value);
            TotalAmount = totalAmount.Value;
        }

        if (notes is not null)
        {
            ValidateNotes(notes);
            Notes = notes.Trim();
        }
    }

    // Allowed transitions: Draft -> Submitted -> Completed, and any open order -> Cancelled.
    public void ChangeStatus(OrderStatus newStatus)
    {
        if (newStatus == Status)
        {
            return;
        }

        bool isAllowed = (Status, newStatus) switch
        {
            (OrderStatus.Draft, OrderStatus.Submitted) => true,
            (OrderStatus.Submitted, OrderStatus.Completed) => true,
            (OrderStatus.Draft or OrderStatus.Submitted, OrderStatus.Cancelled) => true,
            _ => false,
        };

        if (!isAllowed)
        {
            throw new BadRequestException($"Order status cannot change from {Status} to {newStatus}.");
        }

        Status = newStatus;
    }

    private void EnsureEditable()
    {
        if (Status is OrderStatus.Completed or OrderStatus.Cancelled)
        {
            throw new BadRequestException($"A {Status} order cannot be modified.");
        }
    }

    private static void ValidateRequiredText(string value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException($"{fieldName} is required.");
        }

        if (value.Trim().Length > maxLength)
        {
            throw new BadRequestException($"{fieldName} cannot exceed {maxLength} characters.");
        }
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount < 0)
        {
            throw new BadRequestException("TotalAmount cannot be negative.");
        }
    }

    private static void ValidateNotes(string? notes)
    {
        if (notes is not null && notes.Trim().Length > NotesMaxLength)
        {
            throw new BadRequestException($"Notes cannot exceed {NotesMaxLength} characters.");
        }
    }

    // PostgreSQL `timestamp with time zone` requires UTC DateTime values.
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
