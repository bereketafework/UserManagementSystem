// =============================================================================
// FILE    : RegisterUserCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> RegisterUser
// PURPOSE : Validates inputs for registering a company user.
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

        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("A valid user role (Admin or Member) is required.");
    }
}
