// =============================================================================
// FILE    : RegisterCompanyCommand.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Public command to register a new company (tenant), create its
//           isolated database, make the company email its Administrator and
//           subscribe it to the chosen products. The same email may register
//           several companies - it is one account with several memberships.
// =============================================================================
using MediatR;

namespace Application.Central.External.Tenant.RegisterCompany;

public sealed record RegisterCompanyCommand(
    string CompanyName,
    string CompanyEmail,
    string? AdminFullName,
    string? DefaultLocale,
    IReadOnlyList<string>? Products = null) : IRequest<RegisterCompanyResponseDto>;
