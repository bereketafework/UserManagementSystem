// =============================================================================
// FILE    : ICurrentUserAccessor.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Gives handlers the id of the logged-in user (from the JWT).
// WHY     : Application must not read HttpContext directly (that is a WebAPI
//           concern). WebAPI/Services/CurrentUserAccessor.cs implements it.
//           Also used by AuditableEntitySaveChangesInterceptor to fill
//           CreatedBy / UpdatedBy / DeletedBy automatically.
// =============================================================================
namespace Application.Abstractions.Interfaces;

public interface ICurrentUserAccessor
{
    // Null when the request is anonymous or the claim is missing/malformed.
    Guid? GetUserId();

    // Throws UnauthorizedException when there is no valid user id.
    Guid GetRequiredUserId();
}
