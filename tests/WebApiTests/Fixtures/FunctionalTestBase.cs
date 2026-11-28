// =============================================================================
// FILE    : FunctionalTestBase.cs
// LAYER   : tests -> WebApiTests -> Fixtures
// PURPOSE : Base class for every API test class:
//             - gives an HttpClient to the in-memory API (Client)
//             - CreateTenantAsync(): registers an Active tenant in the central
//               DB and provisions its database (create + migrate)
//             - resets the central DB after each test
// WHY     : New test classes only inherit this and write the test logic.
// USAGE   : public sealed class MyTests(TestWebApplicationFactory f) : FunctionalTestBase(f)
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.External.Tenant;
using Infrastructure.Central.Database;
using Infrastructure.MultiTenants.Database.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebApiTests.Infrastructure;

namespace WebApiTests.Fixtures;

[Collection(DatabaseCollection.Name)]
public abstract class FunctionalTestBase : IClassFixture<TestWebApplicationFactory>, IAsyncLifetime
{
    private readonly TestDatabaseManager _dbManager;

    protected FunctionalTestBase(TestWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();

        IConfigurationRoot config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.Test.json")
            .AddEnvironmentVariables()
            .Build();

        _dbManager = new TestDatabaseManager(config);
    }

    protected TestWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }

    public Task InitializeAsync() => _dbManager.InitializeAsync();

    public Task DisposeAsync() => _dbManager.ResetAsync();

    protected async Task<Guid> CreateTenantAsync()
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();
        TenantDbOptions options = scope.ServiceProvider.GetRequiredService<TenantDbOptions>();

        // Unique numeric identifier derived from a Guid (no insecure Random needed).
        int identifier = (int)(BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) % 900_000) + 100_000;
        var tenant = new TenantEntity
        {
            TenantId = Guid.NewGuid(),
            Identifier = identifier,
            Name = $"{options.DatabasePrefix}{identifier}",
            Status = TenantStatus.Active,
            SharedDatabaseServer = true,
            LastSyncedAt = DateTime.UtcNow,
        };

        await centralDb.Tenants.AddAsync(tenant);
        await centralDb.SaveChangesAsync();

        ITenantDatabaseProvisioner provisioner = scope.ServiceProvider.GetRequiredService<ITenantDatabaseProvisioner>();
        await provisioner.ProvisionAsync(tenant.TenantId, CancellationToken.None);

        return tenant.TenantId;
    }
}
