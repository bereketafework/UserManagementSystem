// =============================================================================
// FILE    : UpdateRoleCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Role -> UpdateRole
// PURPOSE : Validates name, description and permission codes.
// =============================================================================
using FluentValidation;

namespace Application.MultiTenants.Role.UpdateRole;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        this.AddRoleRules(x => x.Name, x => x.Description, x => x.Permissions);
    }
}
