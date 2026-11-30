// =============================================================================
// FILE    : RegisterCompanyCommand.cs
// LAYER   : Application -> Central -> External -> Tenant -> RegisterCompany
// PURPOSE : Public command to register a new company (tenant), create its
//           isolated <CompanyName>Db database, seed the initial company admin
//           user, and email a one-time password to the company email.
// =============================================================================
using MediatR;

namespace Application.Central.External.Tenant.RegisterCompany;

public sealed record RegisterCompanyCommand(
    string CompanyName,
    string CompanyEmail,
    string? AdminFullName,
    string? DefaultLocale) : IRequest<RegisterCompanyResponseDto>;
