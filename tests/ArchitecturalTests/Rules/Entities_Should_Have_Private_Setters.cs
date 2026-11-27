// =============================================================================
// FILE    : Entities_Should_Have_Private_Setters.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Every Domain entity deriving from BaseEntity must expose NO public
//           setters on its own properties.
// WHY     : State must change only through entity methods (Create, Update,
//           ChangeStatus...) so business invariants cannot be bypassed.
//           (Synced "External" copies such as TenantEntity are not BaseEntity
//           and are intentionally excluded.)
// =============================================================================
using System.Reflection;
using HST.Common.Base;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class EntitiesShouldHavePrivateSetters
{
    [Fact]
    public void BaseEntityDescendantsShouldNotHavePublicSetters()
    {
        Assembly domain = AssemblyResolver.Load(AssemblyResolver.Domain);

        List<string> violations = domain.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(BaseEntity).IsAssignableFrom(t))
            .SelectMany(t => t
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.SetMethod is { IsPublic: true })
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();

        violations.ShouldBeEmpty();
    }
}
