using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.WebUtilities;
using Steward.Api.Tests.Fixtures;
using Steward.Application.Households.Models;
using Steward.Domain.Households;

namespace Steward.Api.Tests.Authentication;

[Collection(ApiCollection.Name)]
public sealed class OAuthLifecycleTests(ApiFixture fixture)
{
    private const string _password = "IntegrationTest123!";

    [Fact]
    public async Task AuthorizationCode_ValidCredentials_IssuesUsableTokens()
    {
        var user = await CreateUserAsync();

        using var browser = fixture.CreateClient(
            handleCookies: true);

        var grant = await AuthorizeAsync(browser, user);

        using var response = await ExchangeCodeAsync(
            browser, grant.Code, grant.Verifier);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tokens = await ReadTokensAsync(response);

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));

        await AssertAccessTokenWorksAsync(
            tokens.AccessToken, user.Id);
    }

    [Fact]
    public async Task RefreshToken_ValidToken_IssuesUsableAccessToken()
    {
        var user = await CreateUserAsync();

        using var browser = fixture.CreateClient(
            handleCookies: true);

        var grant = await AuthorizeAsync(browser, user);

        using var initialResponse = await ExchangeCodeAsync(
            browser, grant.Code, grant.Verifier);

        Assert.Equal(
            HttpStatusCode.OK,
            initialResponse.StatusCode);

        var initialTokens = await ReadTokensAsync(
            initialResponse);

        using var client = fixture.CreateClient();

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = OAuthTestClient.ClientId,
                ["refresh_token"] = initialTokens.RefreshToken
            });

        using var response = await client.PostAsync(
            "/connect/token",
            content,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var refreshedTokens = await ReadTokensAsync(response);

        Assert.False(
            string.IsNullOrWhiteSpace(refreshedTokens.AccessToken));

        await AssertAccessTokenWorksAsync(
            refreshedTokens.AccessToken, user.Id);
    }

    [Fact]
    public async Task AuthorizationCode_IncorrectVerifier_ReturnsInvalidGrant()
    {
        var user = await CreateUserAsync();

        using var browser = fixture.CreateClient(
            handleCookies: true);

        var grant = await AuthorizeAsync(browser, user);

        var incorrectVerifier = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        using var response = await ExchangeCodeAsync(
            browser, grant.Code, incorrectVerifier);

        await AssertInvalidGrantAsync(response);
    }

    [Fact]
    public async Task AuthorizationCode_AlreadyRedeemed_ReturnsInvalidGrant()
    {
        var user = await CreateUserAsync();

        using var browser = fixture.CreateClient(
            handleCookies: true);

        var grant = await AuthorizeAsync(browser, user);

        using var firstResponse = await ExchangeCodeAsync(
            browser, grant.Code, grant.Verifier);

        Assert.Equal(
            HttpStatusCode.OK,
            firstResponse.StatusCode);

        using var secondResponse = await ExchangeCodeAsync(
            browser, grant.Code, grant.Verifier);

        await AssertInvalidGrantAsync(secondResponse);
    }

    private async Task<User> CreateUserAsync()
    {
        await OAuthTestClient.RegisterAsync(fixture);

        return await new ApiTestData(fixture)
            .CreateUserAsync("OAuth Test User", _password);
    }

    private static async Task<AuthorizationGrant> AuthorizeAsync(
        HttpClient browser,
        User user)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var verifier = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        var challenge = WebEncoders.Base64UrlEncode(
            SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        var state = Guid.NewGuid().ToString("N");

        var authorizationPath = QueryHelpers.AddQueryString(
            "/connect/authorize",
            new Dictionary<string, string?>
            {
                ["client_id"] = OAuthTestClient.ClientId,
                ["redirect_uri"] = OAuthTestClient.RedirectUri,
                ["response_type"] = "code",
                ["scope"] = "openid offline_access steward_api",
                ["state"] = state,
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256"
            });

        using var authorizationResponse = await browser.GetAsync(
            authorizationPath, cancellationToken);

        Assert.Equal(
            HttpStatusCode.Redirect,
            authorizationResponse.StatusCode);

        var loginUri = authorizationResponse.Headers.Location;

        Assert.NotNull(loginUri);

        var absoluteLoginUri = new Uri(
            browser.BaseAddress!, loginUri);

        Assert.Equal(
            "/account/login",
            absoluteLoginUri.AbsolutePath,
            ignoreCase: true);

        using var loginPage = await browser.GetAsync(
            absoluteLoginUri, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

        var html = await loginPage.Content.ReadAsStringAsync(
            cancellationToken);

        var antiforgeryToken = ExtractHiddenInput(
            html, "__RequestVerificationToken");

        using var loginContent = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Input.Email"] = user.Email!,
                ["Input.Password"] = _password,
                ["ReturnUrl"] = authorizationPath,
                ["__RequestVerificationToken"] = antiforgeryToken
            });

        using var loginResponse = await browser.PostAsync(
            absoluteLoginUri,
            loginContent,
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.Redirect,
            loginResponse.StatusCode);

        Assert.NotNull(loginResponse.Headers.Location);

        using var callbackResponse = await browser.GetAsync(
            loginResponse.Headers.Location,
            cancellationToken);

        Assert.Equal(
            HttpStatusCode.Redirect,
            callbackResponse.StatusCode);

        var callback = callbackResponse.Headers.Location;

        Assert.NotNull(callback);

        var expectedCallback = new Uri(
            OAuthTestClient.RedirectUri);

        Assert.Equal(expectedCallback.Host, callback.Host);

        Assert.Equal(
            expectedCallback.AbsolutePath,
            callback.AbsolutePath);

        var query = QueryHelpers.ParseQuery(callback.Query);

        Assert.False(query.ContainsKey("error"));
        Assert.Equal(state, query["state"].ToString());

        var code = query["code"].ToString();

        Assert.False(string.IsNullOrWhiteSpace(code));

        return new AuthorizationGrant(code, verifier);
    }

    private static async Task<HttpResponseMessage> ExchangeCodeAsync(
        HttpClient client,
        string code,
        string verifier)
    {
        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = OAuthTestClient.ClientId,
                ["redirect_uri"] = OAuthTestClient.RedirectUri,
                ["code"] = code,
                ["code_verifier"] = verifier
            });

        return await client.PostAsync(
            "/connect/token",
            content,
            TestContext.Current.CancellationToken);
    }

    private static async Task<TokenResponse> ReadTokensAsync(
        HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(content);

        var accessToken = document.RootElement
            .GetProperty("access_token").GetString();

        var refreshToken = document.RootElement
            .GetProperty("refresh_token").GetString();

        Assert.NotNull(accessToken);
        Assert.NotNull(refreshToken);

        return new TokenResponse(accessToken, refreshToken);
    }

    private async Task AssertAccessTokenWorksAsync(
        string accessToken,
        Guid expectedUserId)
    {
        // Deliberately use a fresh client without cookies
        // or test authentication headers.

        using var client = fixture.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", accessToken);

        using var response = await client.GetAsync(
            "/api/users/me",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content
            .ReadFromJsonAsync<UserDto>(
                TestContext.Current.CancellationToken);

        Assert.NotNull(profile);
        Assert.Equal(expectedUserId, profile.Id);
    }

    private static async Task AssertInvalidGrantAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var content = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(content);

        Assert.Equal(
            "invalid_grant",
            document.RootElement.GetProperty("error").GetString());
    }

    private static string ExtractHiddenInput(
        string html,
        string name)
    {
        var inputTags = System.Text.RegularExpressions.Regex.Matches(
            html,
            @"<input\b[^>]*>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(1));

        foreach (System.Text.RegularExpressions.Match match in inputTags)
        {
            var tag = match.Value;

            if (!tag.EndsWith("/>", StringComparison.Ordinal))
            {
                tag = tag[..^1] + " />";
            }

            var element = XElement.Parse(tag);

            if (element.Attribute("name")?.Value == name)
            {
                return element.Attribute("value")?.Value
                    ?? throw new InvalidOperationException(
                        $"Input '{name}' has no value.");
            }
        }

        throw new InvalidOperationException(
            $"Input '{name}' was not found.");
    }

    private sealed record AuthorizationGrant(
        string Code,
        string Verifier);

    private sealed record TokenResponse(
        string AccessToken,
        string RefreshToken);
}
