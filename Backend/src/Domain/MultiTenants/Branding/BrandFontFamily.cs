// =============================================================================
// FILE    : BrandFontFamily.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : Font family the app uses for a company (the front-end maps each
//           value to a concrete font stack).
//           Stored as a string column and serialised as a string in JSON, so
//           the names are the contract - never rename them, only append.
// =============================================================================
namespace Domain.MultiTenants.Branding;

public enum BrandFontFamily
{
    Inter = 1,
    System = 2,
    Serif = 3,
    Rounded = 4,
}
