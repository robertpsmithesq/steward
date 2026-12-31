using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;

namespace Steward.Api.Tests.Households;

[Collection(ApiCollection.Name)]
public sealed class HouseholdAuthorizationTests(
    ApiFixture fixture)
{
    [Fact]
    public async Task GetAll_MultipleHouseholds_ReturnsOnlyAccessibleHouseholds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var firstUser = await data.CreateUserAsync();
        var secondUser = await data.CreateUserAsync();

        var personal = await data.CreateHouseholdAsync(
            firstUser.Id, "Personal");

        var shared = await data.CreateHouseholdAsync(
            secondUser.Id, "Shared", firstUser.Id);

        var unrelated = await data.CreateHouseholdAsync(
            secondUser.Id, "Unrelated");

        using var client = fixture.CreateAuthenticatedClient(
            firstUser.Id);

        using var response = await client.GetAsync(
            "/api/households", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var households = await response.Content
            .ReadFromJsonAsync<HouseholdDto[]>(cancellationToken);

        Assert.NotNull(households);
        Assert.Equal(2, households.Length);

        Assert.Contains(households, item => item.Id == personal.Id);
        Assert.Contains(households, item => item.Id == shared.Id);
        Assert.DoesNotContain(households, item => item.Id == unrelated.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetById_HouseholdMember_ReturnsHousehold(
        bool isOwner)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var member = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id, "Shared", member.Id);

        var callerId = isOwner ? owner.Id : member.Id;

        using var client = fixture.CreateAuthenticatedClient(callerId);

        using var response = await client.GetAsync(
            $"/api/households/{household.Id}",
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<HouseholdDto>(cancellationToken);

        Assert.NotNull(result);
        Assert.Equal(household.Id, result.Id);
    }

    [Fact]
    public async Task GetById_Outsider_ReturnsNotFound()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var outsider = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(
            outsider.Id);

        using var response = await client.GetAsync(
            $"/api/households/{household.Id}",
            TestContext.Current.CancellationToken);

        await AssertProblemAsync(
            response,
            HttpStatusCode.NotFound,
            "household.not_found");
    }

    [Fact]
    public async Task Rename_Owner_UpdatesHousehold()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.PatchAsJsonAsync(
            $"/api/households/{household.Id}",
            new { Name = "Renamed Household" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal("Renamed Household", persisted.Name);
        Assert.Equal(household.Version + 1, persisted.Version);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Rename_NonOwner_RejectsOperation(
        bool isMember)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var caller = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id,
            "Original Name",
            isMember ? [caller.Id] : []);

        using var client = fixture.CreateAuthenticatedClient(
            caller.Id);

        using var response = await client.PatchAsJsonAsync(
            $"/api/households/{household.Id}",
            new { Name = "Unauthorized Name" },
            cancellationToken);

        await AssertAccessDeniedAsync(response, isMember);

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal("Original Name", persisted.Name);
        Assert.Equal(household.Version, persisted.Version);
    }

    private static Task AssertAccessDeniedAsync(
        HttpResponseMessage response,
        bool isMember)
    {
        return isMember
            ? AssertProblemAsync(
                response,
                HttpStatusCode.Forbidden,
                "household.owner_required")
            : AssertProblemAsync(
                response,
                HttpStatusCode.NotFound,
                "household.not_found");
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string errorCode)
    {
        Assert.Equal(statusCode, response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var content = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(content);

        Assert.Equal(
            (int)statusCode,
            document.RootElement.GetProperty("status").GetInt32());

        Assert.Equal(
            errorCode,
            document.RootElement.GetProperty("code").GetString());
    }
}
