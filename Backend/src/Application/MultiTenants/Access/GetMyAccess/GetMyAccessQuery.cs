// =============================================================================
// FILE    : GetMyAccessQuery.cs
// LAYER   : Application -> MultiTenants -> Access -> GetMyAccess
// PURPOSE : The signed-in person's roles, effective permissions and products
//           in the current company (drives menus and the product launcher).
// =============================================================================
using MediatR;

namespace Application.MultiTenants.Access.GetMyAccess;

public sealed record GetMyAccessQuery : IRequest<MyAccessDto>;
