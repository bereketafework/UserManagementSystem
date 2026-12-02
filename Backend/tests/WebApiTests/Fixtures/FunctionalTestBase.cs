// =============================================================================
// FILE    : FunctionalTestBase.cs
// LAYER   : tests -> WebApiTests -> Fixtures
// PURPOSE : Base class for API integration tests with automatic DB reset and
//           FakeEmailSender isolation between tests.
// =============================================================================
using Application.Abstractions.Interfaces;
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Domain.Central.Subscription;
using Domain.Common;
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using Infrastructure.Central.Database;
using Infrastructure.MultiTenants.Database.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WebApiTests.Helpers;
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

    // Creates an active company with its database, subscribed to `products`, and seeds the two
    // test personas used by TenantHttpClientExtensions.SendAsTenantAsync: an Administrator
    // (TestUserId) and a Member (TestMemberUserId) - real accounts, memberships and tenant users,
    // because permissions are checked against live data.
    protected async Task<Guid> CreateTenantAsync(params string[] products)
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

        foreach (string product in products)
        {
            await centralDb.TenantSubscriptions.AddAsync(
                TenantSubscriptionEntity.Create(tenant.TenantId, product, DateTime.UtcNow, expiresAt: null));
        }

        (Guid Id, string Email, string Name, Guid RoleId)[] personas =
        [
            (TenantHttpClientExtensions.TestUserId, TenantHttpClientExtensions.TestUserEmail, "Test Administrator", SystemRoles.AdministratorId),
            (TenantHttpClientExtensions.TestMemberUserId, TenantHttpClientExtensions.TestMemberEmail, "Test Member", SystemRoles.MemberId),
        ];

        foreach ((Guid id, string email, string name, Guid _) in personas)
        {
            if (!await centralDb.UserAccounts.AnyAsync(a => a.Id == id))
            {
                await centralDb.UserAccounts.AddAsync(NewPersonaAccount(id, email, name));
            }

            await centralDb.TenantMemberships.AddAsync(TenantMembershipEntity.Create(id, tenant.TenantId));
        }

        await centralDb.SaveChangesAsync();

        ITenantExecutionContext tenantExecution = scope.ServiceProvider.GetRequiredService<ITenantExecutionContext>();
        await tenantExecution.ExecuteInTenantAsync(tenant.TenantId, async ct =>
        {
            IRoleRepository roles = scope.ServiceProvider.GetRequiredService<IRoleRepository>();
            IUserRepository users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            foreach ((Guid id, string email, string name, Guid roleId) in personas)
            {
                RoleEntity role = (await roles.GetByIdAsync(roleId, ct)).ShouldNotBeNull();
                await users.AddAsync(UserEntity.Create(id, email, name, [role]), ct);
            }

            await scope.ServiceProvider.GetRequiredService<ITenantUnitOfWork>().SaveChangesAsync(ct);
        });

        return tenant.TenantId;
    }

    // The personas have a fixed id so the hand-made test tokens can name them.
    private static UserAccountEntity NewPersonaAccount(Guid id, string email, string fullName)
    {
        var account = UserAccountEntity.Create(email, fullName, "unused-one-time-password-hash", DateTime.UtcNow.AddDays(1));
        typeof(BaseEntity).GetProperty(nameof(BaseEntity.Id))!.SetValue(account, id);
        return account;
    }
}
