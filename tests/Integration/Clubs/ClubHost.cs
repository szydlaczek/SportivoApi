using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Sportivo.Integration.Oidc;
using Sportivo.Host;
using Wolverine;
using Xunit;

namespace Sportivo.Integration.Clubs;

internal sealed class ClubHost(string issuer) : IAsyncDisposable
{
    private readonly RSA key = RSA.Create(2048);
    private readonly Effects effects = new();
    private WebApplication app = null!;

    public async Task Start(NpgsqlDataSource db)
    {
        var builder = BearerProbe.CreateBuilder(issuer, new RsaSecurityKey(key));
        builder.AddKeycloakAuthentication();
        builder.Services.AddSingleton(db);
        builder.Services.AddSingleton(effects);
        builder.Services.AddHttpContextAccessor();
        builder.Host.UseWolverine(options =>
        {
            options.CodeGeneration.TypeLoadMode = JasperFx.CodeGeneration.TypeLoadMode.Dynamic;
            options.Discovery.DisableConventionalDiscovery();
            options.Discovery.IncludeType(typeof(ClubProbeHandler));
        });
        app = builder.Build();
        app.MapGet("/clubs", async (IMessageBus bus) =>
        {
            var decision = await bus.InvokeAsync<Decision>(new ClubProbe(null, List: true));
            return decision.Clubs is null ? Results.StatusCode(decision.Status) : Results.Ok(decision.Clubs);
        }).RequireAuthorization();
        app.MapGet("/probe/{club?}", async (string? club, IMessageBus bus) =>
            Results.StatusCode((await bus.InvokeAsync<Decision>(new ClubProbe(club))).Status))
            .RequireAuthorization();
        await app.StartAsync();
    }

    public string Issue(string subject) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = issuer,
        Audience = BearerProbe.Audience,
        Expires = DateTime.UtcNow.AddMinutes(10),
        SigningCredentials = new SigningCredentials(new RsaSecurityKey(key), SecurityAlgorithms.RsaSha256),
        Claims = new Dictionary<string, object>
        {
            ["sub"] = subject,
            ["typ"] = "Bearer",
            ["permission"] = "probe.read",
            ["club"] = "A"
        }
    });

    public Task List(string token, params string[] expected) =>
        Check(token, new ClubProbe(null, List: true), 200, expected);

    public Task Read(string? token, string? club, int status) =>
        Check(token, new ClubProbe(club), status, null);

    private async Task Check(string? token, ClubProbe probe, int status, string[]? clubs)
    {
        var before = effects.Count;
        var increment = !probe.List && status == 200 ? 1 : 0;
        using var http = app.GetTestClient();
        if (token != null) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.GetAsync(probe.List ? "/clubs" : "/probe/" + probe.ClubId);
        Assert.Equal(status, (int)response.StatusCode);
        if (clubs != null) Assert.Equal(clubs, await response.Content.ReadFromJsonAsync<string[]>());
        else Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal(before + increment, effects.Count);

        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        try
        {
            if (token != null)
            {
                var context = new DefaultHttpContext { RequestServices = services };
                context.Request.Headers.Authorization = "Bearer " + token;
                accessor.HttpContext = context;
            }
            else Assert.Null(accessor.HttpContext);

            var direct = await services.GetRequiredService<IMessageBus>().InvokeAsync<Decision>(probe);
            Assert.Equal(status, direct.Status);
            Assert.Equal(clubs, direct.Clubs);
            Assert.Equal(before + 2 * increment, effects.Count);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (app != null) await app.DisposeAsync();
        key.Dispose();
    }
}
