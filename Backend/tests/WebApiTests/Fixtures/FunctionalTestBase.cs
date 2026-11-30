// =============================================================================
// FILE    : FunctionalTestBase.cs
// LAYER   : tests -> WebApiTests -> Fixtures
// PURPOSE : Base class for API integration tests with automatic DB reset and
//           FakeEmailSender isolation between tests.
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

    public async Task InitializeAsync()
    {
        Factory.EmailSender.Clear();
        await _dbManager.InitializeAsync();
    }

    public Task DisposeAsync() => _dbManager.ResetAsync();

    protected async Task<Guid> CreateTenantAsync()
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        CentralDbContext centralDb = scope.ServiceProvider.GetRequiredService<CentralDbContext>();

        int identifier = (int)(BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0) % 900_000) + 100_000;
        string displayName = $"TestCompany{identifier}";
        var tenant = new TenantEntity
        {
            TenantId = Guid.NewGuid(),
            Identifier = identifier,
            DisplayName = displayName,
            Name = TenantDatabaseNameBuilder.Build(displayName),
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
