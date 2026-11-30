// =============================================================================
// FILE    : Infrastructure_Should_Not_DependOn_WebAPI.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Infrastructure must not reference the WebAPI project.
// WHY     : Dependencies flow inward only. WebAPI is the composition root that
//           references Infrastructure - never the other way round.
// =============================================================================
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class InfrastructureShouldNotDependOnWebApi
{
    [Fact]
    public void ShouldNotHaveDependencyOnWebApi()
    {
        TestResult result = Types
            .InAssembly(AssemblyResolver.Load(AssemblyResolver.Infrastructure))
            .ShouldNot()
            .HaveDependencyOn(AssemblyResolver.WebApi)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
