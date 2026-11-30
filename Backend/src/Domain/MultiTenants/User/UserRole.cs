// =============================================================================
// FILE    : UserRole.cs
// LAYER   : Domain -> MultiTenants -> User
// PURPOSE : Role of a user within a tenant (company).
//           Values are explicit because they are stored as integers - never
//           renumber them, only append.
// =============================================================================
namespace Domain.MultiTenants.User;

public enum UserRole
{
    Admin = 1,
    Member = 2,
}
