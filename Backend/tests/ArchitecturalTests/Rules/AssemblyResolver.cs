// =============================================================================
// FILE    : AssemblyResolver.cs
// LAYER   : tests -> ArchitecturalTests -> Rules
// PURPOSE : Loads a layer assembly (Domain.dll, Application.dll ...) from the
//           test output folder by project name.
// WHY     : Shared by every rule so the loading logic is written once.
// =============================================================================
using System.Reflection;

namespace ArchitectureTests.Rules;

internal static class AssemblyResolver
{
    public const string Domain = "Domain";
    public const string Application = "Application";
    public const string Infrastructure = "Infrastructure";
    public const string WebApi = "WebAPI";

    public static Assembly Load(string projectName)
    {
        string assemblyPath = Path.Combine(AppContext.BaseDirectory, $"{projectName}.dll");
        if (!File.Exists(assemblyPath))
        {
            throw new FileNotFoundException($"Assembly '{projectName}.dll' not found at {assemblyPath}");
        }

        return Assembly.Load(AssemblyName.GetAssemblyName(assemblyPath));
    }
}
