// =============================================================================
// FILE    : CreateOrderCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Order -> CreateOrder
// PURPOSE : Input validation rules for CreateOrderCommand (FluentValidation).
// WHY     : Runs AUTOMATICALLY before the handler via ValidationBehavior
//           (MediatR pipeline). On failure the global exception handler
//           returns a clean 400/422 problem response - the handler never runs.
//           Validators check SHAPE (required, length, range); the entity still
//           protects business invariants (defence in depth).
// =============================================================================
using Domain.MultiTenants.Order;
using FluentValidation;

namespace Application.MultiTenants.Order.CreateOrder;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.OrderNumber)
            .NotEmpty().WithMessage("Order number is required.")
            .MaximumLength(OrderEntity.OrderNumberMaxLength)
            .WithMessage($"Order number cannot exceed {OrderEntity.OrderNumberMaxLength} characters.");

        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Customer name is required.")
            .MaximumLength(OrderEntity.CustomerNameMaxLength)
            .WithMessage($"Customer name cannot exceed {OrderEntity.CustomerNameMaxLength} characters.");

        RuleFor(x => x.OrderDate)
            .NotEmpty().WithMessage("Order date is required.");

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Total amount cannot be negative.");

        RuleFor(x => x.Notes)
            .MaximumLength(OrderEntity.NotesMaxLength)
            .WithMessage($"Notes cannot exceed {OrderEntity.NotesMaxLength} characters.");
    }
}
