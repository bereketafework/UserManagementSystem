// =============================================================================
// FILE    : Domain_Should_Not_HaveDependencyOn_OtherProjects.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Domain must not reference Application, Infrastructure, WebAPI or
//           EF Core.
// WHY     : Domain is the stable core; if it depended on outer layers, a
//           database or HTTP change could break business rules.
// =============================================================================
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class DomainShouldNotHaveDependencyOnOtherProjects
{
    [Fact]
    public void ShouldNotHaveDependencyOnApplicationInfrastructureWeb()
    {
        TestResult result = Types
            .InAssembly(AssemblyResolver.Load(AssemblyResolver.Domain))
            .ShouldNot()
            .HaveDependencyOnAny(
                AssemblyResolver.Application,
                AssemblyResolver.Infrastructure,
                AssemblyResolver.WebApi,
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(FailingTypes(result));
    }

    private static string FailingTypes(TestResult result) =>
        string.Join(", ", result.FailingTypeNames ?? []);
}
