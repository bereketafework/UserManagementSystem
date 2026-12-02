// =============================================================================
// FILE    : SelectWorkspaceCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Auth -> SelectWorkspace
// PURPOSE : Validates the requested company name.
// =============================================================================
using Domain.Central.External.Tenant;
using FluentValidation;

namespace Application.MultiTenants.Auth.SelectWorkspace;

public sealed class SelectWorkspaceCommandValidator : AbstractValidator<SelectWorkspaceCommand>
{
    public SelectWorkspaceCommandValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required.")
            .MaximumLength(TenantEntity.DisplayNameMaxLength)
            .WithMessage($"Company name cannot exceed {TenantEntity.DisplayNameMaxLength} characters.");
    }
}
