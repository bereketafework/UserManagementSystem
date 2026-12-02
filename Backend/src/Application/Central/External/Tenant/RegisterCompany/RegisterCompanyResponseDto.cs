// =============================================================================
// FILE    : RegisterCompanyResponseDto.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Response returned after public company registration. Internal
//           details (tenant id, database name, status) stay on the server, and
//           the response is the same whether or not the email already had an
//           account (the email itself tells the person how to sign in).
// =============================================================================
namespace Application.Central.External.Tenant.RegisterCompany;

public sealed record RegisterCompanyResponseDto(
    string CompanyName,
    string AdminEmail,
    IReadOnlyList<string> Products,
    string Message);
