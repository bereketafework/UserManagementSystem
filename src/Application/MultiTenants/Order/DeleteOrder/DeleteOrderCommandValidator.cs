// =============================================================================
// FILE    : DeleteOrderCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Order -> DeleteOrder
// PURPOSE : Rejects an empty Guid before touching the database.
// =============================================================================
using FluentValidation;

namespace Application.MultiTenants.Order.DeleteOrder;

public sealed class DeleteOrderCommandValidator : AbstractValidator<DeleteOrderCommand>
{
    public DeleteOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Order id is required.");
    }
}
