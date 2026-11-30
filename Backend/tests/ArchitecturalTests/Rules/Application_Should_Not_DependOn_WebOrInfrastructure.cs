// =============================================================================
// FILE    : Application_Should_Not_DependOn_WebOrInfrastructure.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Application must not reference Infrastructure or WebAPI.
// WHY     : Use cases talk to the outside world only through interfaces
//           (Abstractions/Interfaces, repository interfaces), so the database
//           or broker can change without touching business orchestration.
// =============================================================================
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class ApplicationShouldNotDependOnWebOrInfrastructure
{
    [Fact]
    public void ShouldNotHaveDependencyOnWebOrInfrastructure()
    {
        TestResult result = Types
            .InAssembly(AssemblyResolver.Load(AssemblyResolver.Application))
            .ShouldNot()
            .HaveDependencyOnAny(AssemblyResolver.WebApi, AssemblyResolver.Infrastructure)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
