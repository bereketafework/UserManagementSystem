// =============================================================================
// FILE    : AssemblyInfo.cs
// LAYER   : tests -> WebApiTests
// PURPOSE : Runs test classes ONE AT A TIME (no parallelism).
// WHY     : Integration tests share the same PostgreSQL databases; running in
//           parallel would make them reset/overwrite each other's data.
// =============================================================================
[assembly: CollectionBehavior(DisableTestParallelization = true)]
