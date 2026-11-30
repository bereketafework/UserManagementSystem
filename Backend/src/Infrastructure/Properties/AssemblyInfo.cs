// =============================================================================
// FILE    : Properties/AssemblyInfo.cs
// LAYER   : Infrastructure
// PURPOSE : Lets the WebApiTests project see `internal` types of this assembly.
// WHY     : Keeps implementation classes internal for production code while
//           tests can still replace or inspect them.
// =============================================================================
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("WebApiTests")]
