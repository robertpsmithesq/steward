using System.Net;
using Steward.Api.Tests.Fixtures;

namespace Steward.Api.Tests.Health;

[Collection(ApiCollection.Name)]
public sealed class HealthEndpointTests(
    ApiFixture fixture)
{
    [Fact]
    public async Task GetHealth_ReturnsOk()
    {
        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(
            "/health",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetReadiness_DatabaseAvailable_ReturnsOk()
    {
        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(
            "/health/ready",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
