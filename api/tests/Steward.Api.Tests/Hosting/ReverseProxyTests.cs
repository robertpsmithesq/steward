using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Steward.Api.Hosting;

namespace Steward.Api.Tests.Hosting;

public sealed class ReverseProxyTests
{
    [Theory]
    [InlineData(false, "https", "http")]
    [InlineData(true, "https", "https")]
    [InlineData(true, null, "http")]
    [InlineData(true, "http", "http")]
    [InlineData(true, "http, https", "https")]
    public async Task ForwardedScheme_IsHandledCorrectly(
        bool enabled,
        string? forwardedScheme,
        string expectedScheme)
    {
        await using var app = await CreateApplicationAsync(enabled);

        var context = await app.GetTestServer().SendAsync(
            context =>
            {
                context.Request.Scheme = "http";

                if (forwardedScheme is not null)
                {
                    context.Request.Headers["X-Forwarded-Proto"] =
                        forwardedScheme;
                }
            },
            TestContext.Current.CancellationToken);

        Assert.Equal(expectedScheme, context.Request.Scheme);
    }

    [Fact]
    public async Task ForwardedHost_DoesNotOverrideOriginalHost()
    {
        await using var app = await CreateApplicationAsync(true);

        var context = await app.GetTestServer().SendAsync(
            context =>
            {
                context.Request.Host = new HostString("steward.example.com");

                context.Request.Headers["X-Forwarded-Host"] =
                    "untrusted.example.com";
            },
            TestContext.Current.CancellationToken);

        Assert.Equal(
            "steward.example.com",
            context.Request.Host.Host);
    }

    [Fact]
    public async Task ForwardedClientIp_DoesNotOverrideConnectionIp()
    {
        await using var app = await CreateApplicationAsync(true);

        var connectionIp = IPAddress.Parse("10.0.0.10");

        var context = await app.GetTestServer().SendAsync(
            context =>
            {
                context.Connection.RemoteIpAddress = connectionIp;

                context.Request.Headers["X-Forwarded-For"] =
                    "192.0.2.100";
            },
            TestContext.Current.CancellationToken);

        Assert.Equal(
            connectionIp,
            context.Connection.RemoteIpAddress);
    }

    private static async Task<WebApplication> CreateApplicationAsync(
        bool enabled)
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ReverseProxy:Enabled"] = enabled.ToString()
            });

        builder.Services.AddStewardReverseProxy(
            builder.Configuration);

        var app = builder.Build();

        app.UseStewardReverseProxy();

        app.Run(context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;

            return Task.CompletedTask;
        });

        await app.StartAsync(
            TestContext.Current.CancellationToken);

        return app;
    }
}
