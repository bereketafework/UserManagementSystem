// =============================================================================
// FILE    : UpdateOrderCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Order -> UpdateOrder
// PURPOSE : Validation for PATCH: Id required; other rules apply only when the
//           field was sent (`.When(x => x.Field is not null)`).
// WHY     : Same automatic pipeline as CreateOrderCommandValidator.
// =============================================================================
using Domain.MultiTenants.Order;
using FluentValidation;

namespace Application.MultiTenants.Order.UpdateOrder;

public sealed class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Order id is required.");

        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Customer name cannot be empty.")
            .MaximumLength(OrderEntity.CustomerNameMaxLength)
            .WithMessage($"Customer name cannot exceed {OrderEntity.CustomerNameMaxLength} characters.")
            .When(x => x.CustomerName is not null);

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Total amount cannot be negative.")
            .When(x => x.TotalAmount.HasValue);

        RuleFor(x => x.Notes)
            .MaximumLength(OrderEntity.NotesMaxLength)
            .WithMessage($"Notes cannot exceed {OrderEntity.NotesMaxLength} characters.")
            .When(x => x.Notes is not null);

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status is not a valid order status.")
            .When(x => x.Status.HasValue);
    }
}
