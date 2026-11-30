// =============================================================================
// FILE    : UploadCompanyLogoCommandValidator.cs
// LAYER   : Application -> MultiTenants -> Branding -> UploadCompanyLogo
// PURPOSE : Applies CompanyLogoRules (type, size, magic bytes, safe SVG) and
//           reports a problem under the key "File" - the name of the
//           multipart field the client uploads - with a human message.
// =============================================================================
using Domain.MultiTenants.Branding;
using FluentValidation;

namespace Application.MultiTenants.Branding.UploadCompanyLogo;

public sealed class UploadCompanyLogoCommandValidator : AbstractValidator<UploadCompanyLogoCommand>
{
    public const string FilePropertyName = "File";

    public UploadCompanyLogoCommandValidator()
    {
        RuleFor(x => x).Custom((command, context) =>
        {
            string? error = CompanyLogoRules.GetValidationError(command.Content, command.ContentType);
            if (error is not null)
            {
                context.AddFailure(FilePropertyName, error);
            }
        });
    }
}
