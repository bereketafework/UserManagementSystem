// =============================================================================
// FILE    : HealthEndpointTests.cs
// LAYER   : tests -> WebApiTests -> Health
// PURPOSE : Smoke test - the API boots with the Test configuration and
//           GET /health answers 200 (no auth, no tenant, no DB query).
// WHY     : Catches broken DI registrations / startup configuration in seconds.
//           Same endpoint the Docker HEALTHCHECK calls.
// =============================================================================
using System.Net;
using Shouldly;
using WebApiTests.Infrastructure;

namespace WebApiTests.Health;

public sealed class HealthEndpointTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
