using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;

namespace Steward.Api.Tests.Households;

[Collection(ApiCollection.Name)]
public sealed class HouseholdEndpointTests(
    ApiFixture fixture)
{
    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedHousehold()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/households",
            new { Name = "Personal" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var household = await response.Content
            .ReadFromJsonAsync<HouseholdDto>(cancellationToken);

        Assert.NotNull(household);
        Assert.NotEqual(Guid.Empty, household.Id);
        Assert.Equal("Personal", household.Name);

        Assert.NotNull(response.Headers.Location);

        using var getResponse = await client.GetAsync(
            response.Headers.Location,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var persisted = await getResponse.Content
            .ReadFromJsonAsync<HouseholdDto>(cancellationToken);

        Assert.NotNull(persisted);
        Assert.Equal(household.Id, persisted.Id);
        Assert.Equal(household.Name, persisted.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Create_InvalidName_ReturnsBadRequest(
        string? name)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/households",
            new { Name = name },
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_NameTooLong_ReturnsBadRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/households",
            new { Name = new string('a', 201) },
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_NoMemberships_ReturnsEmptyArray()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.GetAsync(
            "/api/households", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var households = await response.Content
            .ReadFromJsonAsync<HouseholdDto[]>(cancellationToken);

        Assert.NotNull(households);
        Assert.Empty(households);
    }

    [Fact]
    public async Task GetById_UnknownHousehold_ReturnsProblemDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = await new ApiTestData(fixture)
            .CreateUserAsync();

        using var client = fixture.CreateAuthenticatedClient(
            user.Id);

        using var response = await client.GetAsync(
            $"/api/households/{Guid.CreateVersion7()}",
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var content = await response.Content
            .ReadAsStringAsync(cancellationToken);

        using var document = JsonDocument.Parse(content);

        Assert.Equal(
            404,
            document.RootElement
                .GetProperty("status").GetInt32());

        Assert.Equal(
            "household.not_found",
            document.RootElement
                .GetProperty("code").GetString());
    }
}
