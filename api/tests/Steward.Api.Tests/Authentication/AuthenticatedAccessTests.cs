using System.Net;
using System.Net.Http.Json;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;

namespace Steward.Api.Tests.Authentication;

[Collection(ApiCollection.Name)]
public sealed class AuthenticatedAccessTests(
    ApiFixture fixture)
{
    [Fact]
    public async Task GetCurrentUser_AuthenticatedUser_ReturnsProfile()
    {
        var user = await new ApiTestData(fixture)
            .CreateUserAsync("Test User");

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<UserDto>(
                TestContext.Current.CancellationToken);

        Assert.NotNull(profile);
        Assert.Equal(user.Id, profile.Id);
        Assert.Equal(user.Email, profile.Email);
        Assert.Equal(user.DisplayName, profile.DisplayName);
    }

    [Fact]
    public async Task GetCurrentUser_UnknownUser_ReturnsNotFound()
    {
        using var client = fixture.CreateAuthenticatedClient(
            Guid.CreateVersion7());

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WrongScope_ReturnsForbidden()
    {
        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id, "unrelated_scope");

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_InvalidSubject_ReturnsUnauthorized()
    {
        using var client = fixture.CreateAuthenticatedClient(
            Guid.Empty);

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_TestHeadersWithoutTestScheme_ReturnsUnauthorized()
    {
        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            user.Id.ToString());

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.ScopeHeader,
            "steward_api");

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
