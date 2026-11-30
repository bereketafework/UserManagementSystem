// =============================================================================
// FILE    : UpdateUserCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : Validates user update inputs.
// =============================================================================
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.MultiTenants.User.UpdateUser;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name cannot be empty when supplied.")
            .MaximumLength(UserEntity.FullNameMaxLength)
            .WithMessage($"Full name cannot exceed {UserEntity.FullNameMaxLength} characters.")
            .When(x => x.FullName is not null);

        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("A valid user role is required.")
            .When(x => x.Role.HasValue);
    }
}
