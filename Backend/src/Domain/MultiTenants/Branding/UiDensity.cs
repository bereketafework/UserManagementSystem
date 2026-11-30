// =============================================================================
// FILE    : UiDensity.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Spacing density of tables, lists and forms in the app.
//           Stored as a string column and serialised as a string in JSON, so
//           the names are the contract - never rename them, only append.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public enum UiDensity
{
    Comfortable = 1,
    Compact = 2,
}
