// =============================================================================
// FILE    : TestDatabaseManager.cs
// LAYER   : tests -> WebApiTests -> Infrastructure
// PURPOSE : Keeps test databases clean:
//             - InitializeAsync : creates/migrates CENTRAL test DB once
//             - ResetAsync      : drops test tenant DBs registered in Tenants
//                                 and wipes CENTRAL DB rows via Respawn
//             - CleanupAsync    : drops any leftover test tenant DBs
// =============================================================================
using System.Globalization;
using Infrastructure.Central.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Respawn;

namespace WebApiTests.Infrastructure;

public class TestDatabaseManager
{
    private readonly string _centralConnectionString;
    private readonly string _tenantDbHost;
    private readonly int _tenantDbPort;
    private readonly string _tenantDbUsername;
    private readonly string _tenantDbPassword;
    private readonly string _tenantDbPrefix;

    private static readonly SemaphoreSlim MigrationLock = new(1, 1);
    private static bool _centralMigrated;

    private Respawner? _respawner;

    private static readonly string[] Schemas = ["public"];

    private static async Task EnsureCentralDatabaseMigratedAsync(string connectionString)
    {
        await MigrationLock.WaitAsync();
        try
        {
            if (_centralMigrated)
            {
                return;
            }

            DbContextOptions<CentralDbContext> options = new DbContextOptionsBuilder<CentralDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var centralDb = new CentralDbContext(options);
            await centralDb.Database.MigrateAsync();
            _centralMigrated = true;
        }
        finally
        {
            MigrationLock.Release();
        }
    }

    public TestDatabaseManager(IConfiguration config)
    {
        _centralConnectionString = config.GetConnectionString("CentralDatabase")!;

        IConfigurationSection tenantConfig = config.GetSection("TenantDatabase");
        _tenantDbHost = tenantConfig["Host"]!;
        _tenantDbPort = int.Parse(tenantConfig["Port"]!, CultureInfo.InvariantCulture);
        _tenantDbUsername = tenantConfig["Username"]!;
        _tenantDbPassword = tenantConfig["Password"]!;
        _tenantDbPrefix = tenantConfig["DatabasePrefix"] ?? "tenant_";
    }

    public async Task InitializeAsync()
    {
        await EnsureCentralDatabaseMigratedAsync(_centralConnectionString);

        await using var conn = new NpgsqlConnection(_centralConnectionString);
        await conn.OpenAsync();

        _respawner = await Respawner.CreateAsync(conn, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = Schemas,
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
    }

    public async Task ResetAsync()
    {
        await DropTrackedTenantDatabasesAsync();
        await ResetCentralDatabaseAsync();
    }

    public async Task CleanupAsync()
    {
        await DropTrackedTenantDatabasesAsync();
        await CleanupTenantDatabasesByPrefixAsync();
    }

    private async Task ResetCentralDatabaseAsync()
    {
        if (_respawner == null)
        {
            throw new InvalidOperationException("InitializeAsync must be called first.");
        }

        await using var conn = new NpgsqlConnection(_centralConnectionString);
        await conn.OpenAsync();

        await _respawner.ResetAsync(conn);
    }

    private async Task DropTrackedTenantDatabasesAsync()
    {
        var tenantDatabaseNames = new List<string>();

        await using (var centralConn = new NpgsqlConnection(_centralConnectionString))
        {
            await centralConn.OpenAsync();

            using var cmd = new NpgsqlCommand("""SELECT "Name" FROM "Tenants" """, centralConn);
            await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string name = reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    tenantDatabaseNames.Add(name);
                }
            }
        }

        if (tenantDatabaseNames.Count > 0)
        {
            await DropDatabasesAsync(tenantDatabaseNames);
        }
    }

    private async Task CleanupTenantDatabasesByPrefixAsync()
    {
        string connectionString =
            $"Host={_tenantDbHost};Port={_tenantDbPort};Username={_tenantDbUsername};Password={_tenantDbPassword};Database=postgres";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var getDbCmd = new NpgsqlCommand(
        """
        SELECT datname
        FROM pg_database
        WHERE datname LIKE @prefix
        """, conn);

        getDbCmd.Parameters.AddWithValue("prefix", $"{_tenantDbPrefix}%");

        var databases = new List<string>();

        await using NpgsqlDataReader reader = await getDbCmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            databases.Add(reader.GetString(0));
        }

        await reader.CloseAsync();

        await DropDatabasesAsync(databases);
    }

    private async Task DropDatabasesAsync(IEnumerable<string> databases)
    {
        string connectionString =
            $"Host={_tenantDbHost};Port={_tenantDbPort};Username={_tenantDbUsername};Password={_tenantDbPassword};Database=postgres";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        foreach (string db in databases.Distinct(StringComparer.Ordinal))
        {
            var terminateCmd = new NpgsqlCommand(
            """
            SELECT pg_terminate_backend(pid)
            FROM pg_stat_activity
            WHERE datname = @db
            AND pid <> pg_backend_pid();
            """,
            conn);

            terminateCmd.Parameters.AddWithValue("db", db);
            await terminateCmd.ExecuteNonQueryAsync();

#pragma warning disable CA2100 // Identifiers cannot be parameterised in DDL; escaped quotes applied.
            string escaped = db.Replace("\"", "\"\"", StringComparison.Ordinal);
            var dropCmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{escaped}\";", conn);
#pragma warning restore CA2100
            await dropCmd.ExecuteNonQueryAsync();
        }
    }
}
