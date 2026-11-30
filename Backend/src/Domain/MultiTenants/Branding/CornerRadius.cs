// =============================================================================
// FILE    : CornerRadius.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Corner rounding applied to cards, buttons and inputs in the app.
//           Stored as a string column and serialised as a string in JSON, so
//           the names are the contract - never rename them, only append.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public enum CornerRadius
{
    Sharp = 1,
    Small = 2,
    Medium = 3,
    Large = 4,
}
