// =============================================================================
// FILE    : CompanyBrandingController.cs
// LAYER   : WebAPI -> MultiTenants -> Controllers
// PURPOSE : Look & feel of the signed-in user's company. The tenant comes only
//           from the JWT `tenant_id` claim (TenantContextMiddleware), so a
//           company can never read or change another company's branding.
//           Every endpoint returns 200 with the full CompanyBrandingDto.
//             GET    /company/branding        read (any company user; defaults
//                                             when never customized)
//             PUT    /company/branding        replace all non-logo settings (admin)
//             PUT    /company/branding/logo   upload logo, multipart field
//                                             "file" (admin, max 512 KB)
//             DELETE /company/branding/logo   remove the logo (admin)
//             DELETE /company/branding        reset everything to defaults (admin)
// =============================================================================
using Application.MultiTenants.Branding;
using Application.MultiTenants.Branding.GetCompanyBranding;
using Application.MultiTenants.Branding.RemoveCompanyLogo;
using Application.MultiTenants.Branding.ResetCompanyBranding;
using Application.MultiTenants.Branding.UpdateCompanyBranding;
using Application.MultiTenants.Branding.UploadCompanyLogo;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.MultiTenants.Contracts.Branding;

namespace WebAPI.MultiTenants.Controllers;

[Authorize]
[ApiController]
[Produces("application/json")]
[Route(MultiTenantApiRoutes.CompanyBranding)]
public sealed class CompanyBrandingController(IMediator mediator) : ControllerBase
{
    // Whole multipart request (512 KB logo + form overhead). Larger bodies are refused
    // before they are buffered; the 512 KB logo rule itself is checked by the validator.
    private const long MaxLogoRequestBytes = 1024 * 1024;

    [Authorize(Policy = AuthorizationPolicies.TenantUser)]
    [HttpGet]
    [ProducesResponseType<CompanyBrandingDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken = default)
    {
        CompanyBrandingDto branding = await mediator.Send(new GetCompanyBrandingQuery(), cancellationToken);
        return Ok(branding);
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpPut]
    [ProducesResponseType<CompanyBrandingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateCompanyBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        CompanyBrandingDto branding = await mediator.Send(
            new UpdateCompanyBrandingCommand(
                request.DisplayName,
                request.Tagline,
                request.WelcomeMessage,
                request.PrimaryColor,
                request.SidebarStyle,
                request.CornerRadius,
                request.FontFamily,
                request.Density,
                request.DefaultThemeMode,
                request.SupportEmail,
                request.SupportUrl),
            cancellationToken);

        return Ok(branding);
    }

    // multipart/form-data with a single file field named "file".
    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpPut(MultiTenantApiRoutes.CompanyBrandingLogo)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxLogoRequestBytes)]
    [ProducesResponseType<CompanyBrandingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> UploadLogo(IFormFile? file, CancellationToken cancellationToken = default)
    {
        // A missing file is sent as empty content so the validator answers with the usual "File" error.
        byte[] content = file is null ? [] : await ReadAllBytesAsync(file, cancellationToken);

        CompanyBrandingDto branding = await mediator.Send(
            new UploadCompanyLogoCommand(content, file?.ContentType, file?.FileName),
            cancellationToken);

        return Ok(branding);
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpDelete(MultiTenantApiRoutes.CompanyBrandingLogo)]
    [ProducesResponseType<CompanyBrandingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveLogo(CancellationToken cancellationToken = default)
    {
        CompanyBrandingDto branding = await mediator.Send(new RemoveCompanyLogoCommand(), cancellationToken);
        return Ok(branding);
    }

    [Authorize(Policy = AuthorizationPolicies.CompanyAdministrator)]
    [HttpDelete]
    [ProducesResponseType<CompanyBrandingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Reset(CancellationToken cancellationToken = default)
    {
        CompanyBrandingDto branding = await mediator.Send(new ResetCompanyBrandingCommand(), cancellationToken);
        return Ok(branding);
    }

    private static async Task<byte[]> ReadAllBytesAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using Stream stream = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}
