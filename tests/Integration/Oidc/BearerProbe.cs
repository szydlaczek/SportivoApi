using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Sportivo.Integration.Oidc;

// This host has no Sportivo routes or services. Only the real fixture uses discovery.
internal sealed class BearerProbe(WebApplication app) : IAsyncDisposable
{
    internal const string Audience = "fixture-api";
    internal const string Subject = "A5270f17-582b-42d4-a479-35769ac91885";

    internal static WebApplicationBuilder CreateBuilder(string issuer, SecurityKey? fixtureKey)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            if (fixtureKey is null)
            {
                if (!new Uri(issuer).IsLoopback) throw new InvalidOperationException("Expected local IdP");
                options.Authority = issuer;
                options.RequireHttpsMetadata = false;
            }

            options.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                IgnoreTrailingSlashWhenValidatingAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = fixtureKey,
                RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.Zero
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var principal = context.Principal!;
                    if (principal.FindFirst("iss")?.Value != issuer ||
                        principal.FindFirst("typ")?.Value != "Bearer" ||
                        string.IsNullOrWhiteSpace(principal.FindFirst("sub")?.Value))
                        context.Fail("Invalid test identity");
                    return Task.CompletedTask;
                }
            };
        });

        return builder;
    }

    public static async Task<BearerProbe> Start(string issuer, SecurityKey? fixtureKey = null)
    {
        var host = CreateBuilder(issuer, fixtureKey).Build();
        host.MapGet("/", (HttpContext context) => context.User.FindFirst("sub")!.Value)
            .RequireAuthorization();
        await host.StartAsync();
        return new(host);
    }

    public async Task Expect(string? token, HttpStatusCode expected)
    {
        using var client = app.GetTestClient();
        if (token != null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/");
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
            Assert.Equal(Subject, await response.Content.ReadAsStringAsync());
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}
