// =============================================================================
// FILE    : RegisterCompanyResponseDto.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Response returned after public company registration. Internal
//           details (tenant id, database name, status) stay on the server.
// =============================================================================
namespace Application.Central.External.Tenant.RegisterCompany;

public sealed record RegisterCompanyResponseDto(
    string CompanyName,
    string AdminEmail,
    string Message);
