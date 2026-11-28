// =============================================================================
// FILE    : TestDatabaseManager.cs
// LAYER   : tests -> WebApiTests -> Infrastructure
// PURPOSE : Keeps test databases clean:
//             - InitializeAsync : creates/migrates the CENTRAL test DB once per
//                                 test run (no manual `dotnet ef` step needed)
//             - ResetAsync   : wipes CENTRAL DB rows after each test (Respawn,
//                              keeps schema + __EFMigrationsHistory)
//             - CleanupAsync : DROPs every tenant DB created by the tests
//                              (matched by TenantDatabase:DatabasePrefix)
// WHY     : Each test starts from a known empty state -> tests are repeatable
//           and independent of execution order.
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

    // Creates the central test DB if missing and applies pending migrations - once per test run.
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

            // Keep the migration history, otherwise the next run re-applies every migration.
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
    }

    // reset only central DB during tests
    public async Task ResetAsync()
    {
        await ResetCentralDatabaseAsync();
    }

    // run after tests to remove tenant DBs
    public async Task CleanupAsync()
    {
        await CleanupTenantDatabasesAsync();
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

    private async Task CleanupTenantDatabasesAsync()
    {
        string connectionString =
            $"Host={_tenantDbHost};Port={_tenantDbPort};Username={_tenantDbUsername};Password={_tenantDbPassword};Database=postgres";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        // get tenant DBs by prefix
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

        foreach (string db in databases)
        {
            // terminate active connections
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

            // drop database
#pragma warning disable CA2100 // Review SQL queries for security vulnerabilities
            var dropCmd = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{db}\";",
                conn);
#pragma warning restore CA2100 // Review SQL queries for security vulnerabilities

            await dropCmd.ExecuteNonQueryAsync();
        }
    }
}
