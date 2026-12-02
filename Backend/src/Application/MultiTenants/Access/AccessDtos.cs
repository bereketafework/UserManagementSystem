// =============================================================================
// FILE    : AccessDtos.cs
// LAYER   : Application -> MultiTenants -> Access
// PURPOSE : Response DTOs of the access endpoints.
//             MyAccessDto        - what the signed-in person can do here
//             ProductAccessDto   - per product: bought by the company?
//                                  usable by this person?
//             PermissionGroupDto - permission catalog grouped by product
// =============================================================================
using Application.MultiTenants.Role;

namespace Application.MultiTenants.Access;

public sealed record ProductAccessDto(
    string Code,
    string Name,
    string Description,
    bool Subscribed,
    bool Accessible,
    DateTime? ExpiresAt);

public sealed record MyAccessDto(
    Guid UserId,
    string CompanyName,
    IReadOnlyList<RoleSummaryDto> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<ProductAccessDto> Products);

public sealed record PermissionDto(string Code, string Name, string Description);

public sealed record PermissionGroupDto(
    string ProductCode,
    string ProductName,
    bool Subscribed,
    IReadOnlyList<PermissionDto> Permissions);
