// =============================================================================
// FILE    : DeleteUserCommandValidator.cs
// LAYER   : Application -> MultiTenants -> User -> DeleteUser
// PURPOSE : Validates DeleteUserCommand input.
// =============================================================================
using FluentValidation;

namespace Application.MultiTenants.User.DeleteUser;

public sealed class DeleteUserCommandValidator : AbstractValidator<DeleteUserCommand>
{
    public DeleteUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
