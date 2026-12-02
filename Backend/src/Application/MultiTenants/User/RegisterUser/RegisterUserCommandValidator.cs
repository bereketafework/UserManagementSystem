// =============================================================================
// FILE    : RegisterUserCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Validates inputs for inviting a person to the company.
// =============================================================================
using Domain.MultiTenants.User;
using FluentValidation;

namespace Application.MultiTenants.User.RegisterUser;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(UserEntity.EmailMaxLength)
            .WithMessage($"Email cannot exceed {UserEntity.EmailMaxLength} characters.")
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(UserEntity.FullNameMaxLength)
            .WithMessage($"Full name cannot exceed {UserEntity.FullNameMaxLength} characters.");

        RuleForEach(x => x.RoleIds)
            .NotEmpty().WithMessage("Role ids cannot be empty.");
    }
}
