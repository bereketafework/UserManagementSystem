// =============================================================================
// FILE    : Controllers_Should_Not_Use_EntityFramework.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Controllers must not depend on EF Core, Infrastructure or Domain
//           repositories.
// WHY     : Enforces THIN controllers: HTTP -> MediatR -> handler. Data access
//           from a controller skips validation, transactions and tests.
// =============================================================================
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class ControllersShouldNotUseEntityFramework
{
    [Fact]
    public void ControllersShouldOnlyTalkToMediatR()
    {
        TestResult result = Types
            .InAssembly(AssemblyResolver.Load(AssemblyResolver.WebApi))
            .That()
            .HaveNameEndingWith("Controller")
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", AssemblyResolver.Infrastructure)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
