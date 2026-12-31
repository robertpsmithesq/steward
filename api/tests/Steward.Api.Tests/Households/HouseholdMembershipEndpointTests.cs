using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Api.Tests.Households;

[Collection(ApiCollection.Name)]
public sealed class HouseholdMembershipEndpointTests(
    ApiFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetMembers_HouseholdMember_ReturnsMemberships(
        bool isOwner)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var member = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id, "Shared", member.Id);

        using var client = fixture.CreateAuthenticatedClient(
            isOwner ? owner.Id : member.Id);

        using var response = await client.GetAsync(
            $"/api/households/{household.Id}/members",
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var members = await response.Content
            .ReadFromJsonAsync<HouseholdMemberDto[]>(cancellationToken);

        Assert.NotNull(members);
        Assert.Equal(2, members.Length);

        Assert.Contains(members, item =>
            item.UserId == owner.Id &&
            item.Role == HouseholdRole.Owner);

        Assert.Contains(members, item =>
            item.UserId == member.Id &&
            item.Role == HouseholdRole.Member);
    }

    [Fact]
    public async Task GetMembers_Outsider_ReturnsNotFound()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var outsider = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(
            outsider.Id);

        using var response = await client.GetAsync(
            $"/api/households/{household.Id}/members",
            TestContext.Current.CancellationToken);

        await AssertProblemAsync(
            response,
            HttpStatusCode.NotFound,
            "household.not_found");
    }

    [Fact]
    public async Task AddMember_Owner_PersistsMembership()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var target = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.PostAsJsonAsync(
            $"/api/households/{household.Id}/members",
            new
            {
                UserId = target.Id,
                Role = HouseholdRole.Member
            },
            cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var membership = await response.Content
            .ReadFromJsonAsync<HouseholdMemberDto>(cancellationToken);

        Assert.NotNull(membership);
        Assert.Equal(target.Id, membership.UserId);
        Assert.Equal(HouseholdRole.Member, membership.Role);

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Contains(persisted.Members, item =>
            item.UserId == target.Id &&
            item.Role == HouseholdRole.Member);

        Assert.Equal(household.Version + 1, persisted.Version);
    }

    [Fact]
    public async Task AddMember_DuplicateMembership_ReturnsConflict()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.PostAsJsonAsync(
            $"/api/households/{household.Id}/members",
            new
            {
                UserId = owner.Id,
                Role = HouseholdRole.Member
            },
            TestContext.Current.CancellationToken);

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "household.already_member");

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Single(persisted.Members);
        Assert.Equal(household.Version, persisted.Version);
    }

    [Fact]
    public async Task ChangeMemberRole_Owner_PersistsRole()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var member = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id, "Shared", member.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.PatchAsJsonAsync(
            $"/api/households/{household.Id}/members/{member.Id}",
            new { Role = HouseholdRole.Owner },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<HouseholdMemberDto>(cancellationToken);

        Assert.NotNull(result);
        Assert.Equal(member.Id, result.UserId);
        Assert.Equal(HouseholdRole.Owner, result.Role);

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.All(persisted.Members, item =>
            Assert.Equal(HouseholdRole.Owner, item.Role));

        Assert.Equal(household.Version + 1, persisted.Version);
    }

    [Fact]
    public async Task ChangeMemberRole_LastOwner_ReturnsConflict()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.PatchAsJsonAsync(
            $"/api/households/{household.Id}/members/{owner.Id}",
            new { Role = HouseholdRole.Member },
            TestContext.Current.CancellationToken);

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "household.last_owner");

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal(
            HouseholdRole.Owner,
            Assert.Single(persisted.Members).Role);

        Assert.Equal(household.Version, persisted.Version);
    }

    [Fact]
    public async Task RemoveMember_Owner_DeletesMembership()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var member = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id, "Shared", member.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.DeleteAsync(
            $"/api/households/{household.Id}/members/{member.Id}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal(
            owner.Id,
            Assert.Single(persisted.Members).UserId);

        Assert.Equal(household.Version + 1, persisted.Version);
    }

    [Fact]
    public async Task RemoveMember_LastOwner_ReturnsConflict()
    {
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var household = await data.CreateHouseholdAsync(owner.Id);

        using var client = fixture.CreateAuthenticatedClient(owner.Id);

        using var response = await client.DeleteAsync(
            $"/api/households/{household.Id}/members/{owner.Id}",
            TestContext.Current.CancellationToken);

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "household.last_owner");

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal(
            owner.Id,
            Assert.Single(persisted.Members).UserId);

        Assert.Equal(household.Version, persisted.Version);
    }

    [Theory]
    [InlineData("POST", true)]
    [InlineData("POST", false)]
    [InlineData("PATCH", true)]
    [InlineData("PATCH", false)]
    [InlineData("DELETE", true)]
    [InlineData("DELETE", false)]
    public async Task MutateMembership_NonOwner_RejectsOperation(
        string method,
        bool isMember)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var caller = await data.CreateUserAsync();
        var target = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(
            owner.Id,
            "Shared",
            isMember ? [caller.Id] : []);

        using var client = fixture.CreateAuthenticatedClient(caller.Id);

        var path = $"/api/households/{household.Id}/members";

        using var response = method switch
        {
            "POST" => await client.PostAsJsonAsync(
                path,
                new
                {
                    UserId = target.Id,
                    Role = HouseholdRole.Member
                },
                cancellationToken),

            "PATCH" => await client.PatchAsJsonAsync(
                $"{path}/{owner.Id}",
                new { Role = HouseholdRole.Member },
                cancellationToken),

            "DELETE" => await client.DeleteAsync(
                $"{path}/{owner.Id}",
                cancellationToken),

            _ => throw new ArgumentOutOfRangeException(nameof(method))
        };

        await AssertProblemAsync(
            response,
            isMember
                ? HttpStatusCode.Forbidden
                : HttpStatusCode.NotFound,
            isMember
                ? "household.owner_required"
                : "household.not_found");

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal(household.Version, persisted.Version);
        Assert.Equal(household.Members.Count, persisted.Members.Count);

        Assert.Contains(persisted.Members, item =>
            item.UserId == owner.Id &&
            item.Role == HouseholdRole.Owner);

        Assert.DoesNotContain(persisted.Members, item =>
            item.UserId == target.Id);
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
