// =============================================================================
// FILE    : Handlers_And_Validators_Should_Be_Sealed.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Every *Handler and *Validator class in Application must be sealed.
// WHY     : HST coding rule "sealed by default": handlers are not designed for
//           inheritance; sealing prevents accidental base-class coupling and
//           lets the JIT optimise calls.
// =============================================================================
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace ArchitectureTests.Rules;

public class HandlersAndValidatorsShouldBeSealed
{
    [Theory]
    [InlineData("Handler")]
    [InlineData("Validator")]
    public void ClassesEndingWithSuffixShouldBeSealed(string suffix)
    {
        TestResult result = Types
            .InAssembly(AssemblyResolver.Load(AssemblyResolver.Application))
            .That()
            .AreClasses()
            .And()
            .HaveNameEndingWith(suffix)
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
