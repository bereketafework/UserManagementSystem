// =============================================================================
// FILE    : CreateRoleCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Role -> CreateRole
// PURPOSE : Validates name, description and permission codes.
// =============================================================================
using FluentValidation;

namespace Application.MultiTenants.Role.CreateRole;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        this.AddRoleRules(x => x.Name, x => x.Description, x => x.Permissions);
    }
}
