// =============================================================================
// FILE    : TestWebApplicationFactory.cs
// LAYER   : tests -> WebApiTests -> Infrastructure
// PURPOSE : Boots the real WebAPI (Program.cs) in memory for tests, with:
//             - ASPNETCORE_ENVIRONMENT = Test (appsettings.Test.json)
//             - background services removed (no outbox processor in tests)
//             - JWT validation relaxed to "signed with the test key" so tests
//               can mint their own tokens (see TenantHttpClientExtensions)
// WHY     : Tests exercise the true middleware pipeline and DI graph instead
//           of mocks, catching wiring mistakes early.
// =============================================================================
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace WebApiTests.Infrastructure;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");

        builder.ConfigureServices((context, services) =>
        {
            services.RemoveAll<IHostedService>();

            string secretKey = context.Configuration["Jwt:SecretKey"]
                ?? throw new InvalidOperationException("Jwt:SecretKey not configured");

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
#pragma warning disable CA5404 // Do not disable token validation checks - test-only relaxation
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                };
#pragma warning restore CA5404
            });
        });
    }
}
