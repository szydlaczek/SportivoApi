using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Sportivo.Platform;
using Xunit;

namespace Sportivo.Integration.Oidc;

internal sealed class BearerProbe(WebApplication app, string? issuer) : IAsyncDisposable
{
    internal const string Audience = "fixture-api";
    internal const string Subject = "A5270f17-582b-42d4-a479-35769ac91885";

    internal static WebApplicationBuilder CreateBuilder(string? issuer, SecurityKey? fixtureKey,
        string? audience = Audience, string environment = "Production", bool allowHttp = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(Program).Assembly.GetName().Name,
            EnvironmentName = environment
        });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        if (issuer != null) builder.Configuration["Keycloak:Issuer"] = issuer;
        if (audience != null) builder.Configuration["Keycloak:Audience"] = audience;
        if (allowHttp) builder.Configuration["Keycloak:AllowLoopbackHttp"] = "true";
        if (fixtureKey != null)
        {
            // Only replace discovery for synthetic signatures. The validation policy belongs to Host.
            builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.Configuration = new OpenIdConnectConfiguration { Issuer = issuer, SigningKeys = { fixtureKey } });
        }
        return builder;
    }

    public static Task<BearerProbe> Start(string? issuer, SecurityKey fixtureKey) =>
        Start(Program.Build(CreateBuilder(issuer, fixtureKey, issuer == null ? null : Audience)), issuer);

    internal static async Task<BearerProbe> Start(WebApplication host, string? issuer)
    {
        host.MapGet("/actor", (ICurrentActor actor, HttpContext context) =>
        {
            Assert.Same(actor, context.RequestServices.GetRequiredService<ICurrentActor>());
            Assert.Equal(["iss", "sub"], context.User.Claims.Select(claim => claim.Type));
            return actor.Identity ?? throw new InvalidOperationException("Missing verified identity");
        }).RequireAuthorization();
        host.MapGet("/anonymous", (ICurrentActor actor) => actor.Identity is null).AllowAnonymous();
        await host.StartAsync();
        return new(host, issuer);
    }

    public async Task Expect(string? token, HttpStatusCode expected, string subject = Subject)
    {
        using var client = app.GetTestClient();
        if (token != null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/actor");
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
            Assert.Equal(new ExternalIdentity(issuer!, subject), await response.Content.ReadFromJsonAsync<ExternalIdentity>());
        else
            Assert.True(await client.GetFromJsonAsync<bool>("/anonymous"));
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}
