// =============================================================================
// FILE    : TenantDbOptions.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Strongly-typed settings bound from appsettings "TenantDatabase":
//           Host, Port, Username, Password of the SHARED Postgres server and
//           DatabasePrefix used to name tenant DBs (prefix + identifier).
// WHY     : IOptions pattern (HST rule) instead of reading raw strings from
//           IConfiguration all over the code.
// =============================================================================
namespace Infrastructure.MultiTenants.Database.Services;

public sealed class TenantDbOptions
{
    public const string SectionName = "TenantDatabase";

    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 5432;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string DatabasePrefix { get; init; } = string.Empty;
}
