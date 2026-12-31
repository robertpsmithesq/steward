using System.Net;
using System.Net.Http.Json;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Api.Tests.Households;

[Collection(ApiCollection.Name)]
public sealed class HouseholdPermissionLifecycleTests(
    ApiFixture fixture)
{
    [Fact]
    public async Task MembershipChanges_TakeEffectOnSubsequentRequests()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var data = new ApiTestData(fixture);

        var owner = await data.CreateUserAsync();
        var member = await data.CreateUserAsync();

        var household = await data.CreateHouseholdAsync(owner.Id);

        var path = $"/api/households/{household.Id}";

        using var ownerClient =
            fixture.CreateAuthenticatedClient(owner.Id);

        using var memberClient =
            fixture.CreateAuthenticatedClient(member.Id);

        // Initially, the second user has no access.

        using var initialResponse = await memberClient.GetAsync(
            path, cancellationToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            initialResponse.StatusCode);

        // Grant ordinary membership.

        using var addResponse = await ownerClient.PostAsJsonAsync(
            $"{path}/members",
            new
            {
                UserId = member.Id,
                Role = HouseholdRole.Member
            },
            cancellationToken);

        Assert.Equal(HttpStatusCode.Created, addResponse.StatusCode);

        using var memberReadResponse = await memberClient.GetAsync(
            path, cancellationToken);

        Assert.Equal(
            HttpStatusCode.OK,
            memberReadResponse.StatusCode);

        using var memberRenameResponse =
            await memberClient.PatchAsJsonAsync(
                path,
                new { Name = "Unauthorized Rename" },
                cancellationToken);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            memberRenameResponse.StatusCode);

        // Promote the member to owner.

        using var promoteResponse = await ownerClient.PatchAsJsonAsync(
            $"{path}/members/{member.Id}",
            new { Role = HouseholdRole.Owner },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, promoteResponse.StatusCode);

        using var ownerRenameResponse =
            await memberClient.PatchAsJsonAsync(
                path,
                new { Name = "Authorized Rename" },
                cancellationToken);

        Assert.Equal(
            HttpStatusCode.OK,
            ownerRenameResponse.StatusCode);

        // Demote the second owner back to member.

        using var demoteResponse = await ownerClient.PatchAsJsonAsync(
            $"{path}/members/{member.Id}",
            new { Role = HouseholdRole.Member },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, demoteResponse.StatusCode);

        using var demotedRenameResponse =
            await memberClient.PatchAsJsonAsync(
                path,
                new { Name = "Rejected After Demotion" },
                cancellationToken);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            demotedRenameResponse.StatusCode);

        // Revoke membership entirely.

        using var removeResponse = await ownerClient.DeleteAsync(
            $"{path}/members/{member.Id}",
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.NoContent,
            removeResponse.StatusCode);

        using var revokedReadResponse = await memberClient.GetAsync(
            path, cancellationToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            revokedReadResponse.StatusCode);

        using var revokedRenameResponse =
            await memberClient.PatchAsJsonAsync(
                path,
                new { Name = "Rejected After Removal" },
                cancellationToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            revokedRenameResponse.StatusCode);

        using var revokedMembershipResponse =
            await memberClient.GetAsync(
                $"{path}/members", cancellationToken);

        Assert.Equal(
            HttpStatusCode.NotFound,
            revokedMembershipResponse.StatusCode);

        using var listResponse = await memberClient.GetAsync(
            "/api/households", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var households = await listResponse.Content
            .ReadFromJsonAsync<HouseholdDto[]>(cancellationToken);

        Assert.NotNull(households);
        Assert.Empty(households);

        // Verify that only authorized changes persisted.

        var persisted = await data.GetHouseholdAsync(household.Id);

        Assert.Equal("Authorized Rename", persisted.Name);
        Assert.Equal(household.Version + 5, persisted.Version);

        Assert.Equal(
            owner.Id,
            Assert.Single(persisted.Members).UserId);
    }
}
