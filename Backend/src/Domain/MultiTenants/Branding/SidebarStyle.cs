// =============================================================================
// FILE    : SidebarStyle.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : How the app sidebar is painted for a company:
//             Default - neutral surface colours
//             Tinted  - surface lightly tinted with the primary colour
//             Brand   - solid primary colour background
//           Stored as a string column and serialised as a string in JSON, so
//           the names are the contract - never rename them, only append.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public enum SidebarStyle
{
    Default = 1,
    Tinted = 2,
    Brand = 3,
}
