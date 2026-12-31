using System.Net;
using Steward.Api.Tests.Fixtures;

namespace Steward.Api.Tests.Authentication;

[Collection(ApiCollection.Name)]
public sealed class AnonymousAccessTests(
    ApiFixture fixture)
{
    [Theory]
    [InlineData("/api/users/me")]
    [InlineData("/api/households")]
    public async Task Get_WithoutAccessToken_ReturnsUnauthorized(
        string path)
    {
        using var client = fixture.CreateClient();

        using var response = await client.GetAsync(
            path,
            TestContext.Current.CancellationToken);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Get_WithInvalidAccessToken_ReturnsUnauthorized()
    {
        using var client = fixture.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", "invalid-access-token");

        using var response = await client.GetAsync(
            "/api/households",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
