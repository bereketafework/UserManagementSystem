// =============================================================================
// FILE    : DatabaseLifetimeFixture.cs
// LAYER   : tests -> WebApiTests -> Fixtures
// PURPOSE : xUnit COLLECTION fixture - created once before all tests in the
//           "Database collection" and disposed after the last one, where it
//           drops all tenant databases created during the run.
// WHY     : Creating/dropping databases is slow; doing it once per run (not per
//           test) keeps the suite fast.
// =============================================================================
using Microsoft.Extensions.Configuration;
using WebApiTests.Infrastructure;

namespace WebApiTests.Fixtures;

public sealed class DatabaseLifetimeFixture : IAsyncLifetime
{
    public DatabaseLifetimeFixture()
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.Test.json")
            .AddEnvironmentVariables()
            .Build();

        DbManager = new TestDatabaseManager(config);
    }

    public TestDatabaseManager DbManager { get; }

    public Task InitializeAsync() => DbManager.InitializeAsync();

    public Task DisposeAsync() => DbManager.CleanupAsync();
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseLifetimeFixture>
{
    public const string Name = "Database collection";
}
