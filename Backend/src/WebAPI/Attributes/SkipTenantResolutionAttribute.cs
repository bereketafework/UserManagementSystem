// =============================================================================
// FILE    : SkipTenantResolutionAttribute.cs
// LAYER   : WebAPI -> Attributes
// PURPOSE : Marks an endpoint that explicitly opts out of TenantContextMiddleware.
// =============================================================================
namespace WebAPI.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SkipTenantResolutionAttribute : Attribute;
