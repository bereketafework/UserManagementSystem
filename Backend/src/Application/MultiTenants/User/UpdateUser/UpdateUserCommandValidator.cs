// =============================================================================
// FILE    : UpdateUserCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> UpdateUser
// PURPOSE : Validates partial user updates.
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

        RuleFor(x => x.RoleIds)
            .NotEmpty().WithMessage("A user needs at least one role.")
            .When(x => x.RoleIds is not null);

        RuleForEach(x => x.RoleIds)
            .NotEmpty().WithMessage("Role ids cannot be empty.");
    }
}
