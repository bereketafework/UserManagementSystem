// =============================================================================
// FILE    : ThemeMode.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Colour scheme a user sees until they pick their own
//           (System = follow the operating system setting).
//           Stored as a string column and serialised as a string in JSON, so
//           the names are the contract - never rename them, only append.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public enum ThemeMode
{
    System = 1,
    Light = 2,
    Dark = 3,
}
