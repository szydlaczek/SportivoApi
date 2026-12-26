using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Playwright;
using Sportivo.Directory;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sportivo.Integration.Oidc;

public class KeycloakTests
{
    private const string Image = "quay.io/keycloak/keycloak:26.8.4@sha256:787cf57bff6f1b363a17e15bb87e08b9807159c67c22dc643cf794b740157504";
    private const string Callback = "http://127.0.0.1:18189/callback";
    private const string Client = "fixture-client";

    [Fact]
    public async Task Authorization_code_with_pkce_accepts_only_the_api_access_token()
    {
        var password = RandomValue();
        await using var idp = new ContainerBuilder(Image)
            .WithResourceMapping(Realm(password), FilePath.Of("/opt/keycloak/data/import/fixture-realm.json"))
            .WithPortBinding(8080, true)
            .WithCreateParameterModifier(p => p.HostConfig!.PortBindings!["8080/tcp"][0].HostIP = "127.0.0.1")
            .WithCommand("start-dev", "--import-realm")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
                r => r.ForPort(8080).ForPath("/realms/fixture/.well-known/openid-configuration"),
                w => w.WithTimeout(TimeSpan.FromMinutes(3))))
            .Build();
        await idp.StartAsync();
        var issuer = $"http://127.0.0.1:{idp.GetMappedPublicPort(8080)}/realms/fixture";
        await using var postgres = new PostgreSqlBuilder(DirectoryTests.Image).Build();
        await postgres.StartAsync();
        var builder = BearerProbe.CreateBuilder(issuer, null, environment: "Development", allowHttp: true);
        builder.Configuration["ConnectionStrings:Postgres"] = postgres.GetConnectionString();
        var host = Program.Build(builder);
        host.MapGet("/memberships", async (MembershipReader reader, CancellationToken ct) =>
            new Memberships(await reader.ActiveAccountIdAsync(ct), await reader.ActiveClubIdsAsync(ct)))
            .RequireAuthorization();
        await using var api = await BearerProbe.Start(host, issuer);
        await using var scope = host.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<DirectoryDbContext>();
        await writer.Database.MigrateAsync();
        Assert.Equal(["20261225091343_InitialDirectory"], await writer.Database.GetAppliedMigrationsAsync());

        var (access, identity) = await Login(issuer, password);
        await api.Expect(access, HttpStatusCode.OK);

        // Give the ID token the same API audience so audience alone cannot explain the 401.
        Assert.Contains(BearerProbe.Audience, new JsonWebToken(identity).Audiences);
        await api.Expect(identity, HttpStatusCode.Unauthorized);
        var signature = access.LastIndexOf('.') + 1;
        var corrupted = access[..signature] + (access[signature] == 'A' ? 'B' : 'A') + access[(signature + 1)..];
        await api.Expect(corrupted, HttpStatusCode.Unauthorized);

        using var client = host.GetTestClient();
        foreach (var invalid in new[] { identity, corrupted })
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", invalid);
            using var response = await client.GetAsync("/memberships");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access);
        await CheckMemberships(client, writer, issuer);
    }

    private sealed record Memberships(Guid? AccountId, Guid[] Clubs);

    private static async Task CheckMemberships(HttpClient client, DirectoryDbContext writer, string issuer)
    {
        async Task Expect(Guid? account, params Guid[] clubs)
        {
            var result = await client.GetFromJsonAsync<Memberships>("/memberships");
            Assert.NotNull(result);
            Assert.Equal(account, result.AccountId);
            Assert.Equal(clubs.Order(), result.Clubs.Order());
        }

        await Expect(null);
        Assert.False(await writer.Set<UserAccount>().AnyAsync());
        Assert.False(await writer.Set<IdentityLink>().AnyAsync());
        Assert.False(await writer.Set<ClubMembership>().AnyAsync());

        // Link the exact imported realm user explicitly, independently of the request.
        var p = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var link = new IdentityLink(issuer, BearerProbe.Subject, p);
        writer.AddRange(new UserAccount(p, true), link, new Club(a, true), new Club(b, true),
            new ClubMembership(p, a, true), new ClubMembership(p, b, true));
        await writer.SaveChangesAsync();
        writer.ChangeTracker.Clear();
        await Expect(p, a, b);

        var memberships = writer.Set<ClubMembership>().Where(m => m.AccountId == p);
        await using (var tx = await writer.Database.BeginTransactionAsync())
        {
            Assert.Equal(1, await memberships.Where(m => m.ClubId == a)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, false)));
            await Expect(p, a, b);
            await tx.CommitAsync();
        }
        await Expect(p, b);
        var club = writer.Set<Club>().Where(c => c.Id == b);
        Assert.Equal(1, await club.ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, false)));
        await Expect(p);
        Assert.Equal(1, await club.ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, true)));
        await Expect(p, b);
        Assert.Equal(1, await writer.Set<UserAccount>().Where(u => u.Id == p)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));
        await Expect(null);

        Assert.Equal(new UserAccount(p, false), await writer.Set<UserAccount>().SingleAsync());
        Assert.Equal(link, await writer.Set<IdentityLink>().SingleAsync());
        Assert.Equal(new ClubMembership(p, a, false), await memberships.SingleAsync(m => m.ClubId == a));
        Assert.Equal(new ClubMembership(p, b, true), await memberships.SingleAsync(m => m.ClubId == b));
    }

    private static string RandomValue() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static async Task<(string Access, string Identity)> Login(string issuer, string password)
    {
        const string protocol = "/protocol/openid-connect";
        var verifier = RandomValue();
        var state = RandomValue();
        var url = QueryHelpers.AddQueryString(issuer + protocol + "/auth", new Dictionary<string, string?>
        {
            ["client_id"] = Client, ["redirect_uri"] = Callback, ["response_type"] = "code",
            ["scope"] = "openid", ["state"] = state, ["code_challenge_method"] = "S256",
            ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))
        });

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            ExecutablePath = Environment.GetEnvironmentVariable("CHROMIUM_PATH") ??
                (File.Exists("/usr/bin/chromium") ? "/usr/bin/chromium" : "/usr/bin/google-chrome")
        });
        var page = await browser.NewPageAsync();
        try
        {
            await page.RouteAsync(Callback + "*", route => route.FulfillAsync(new() { Status = 200, Body = "OK" }));
            await page.GotoAsync(url);
            await page.Locator("#username").FillAsync("fixture");
            await page.Locator("#password").FillAsync(password);
            await page.Locator("#kc-login").ClickAsync();
            await page.WaitForURLAsync(Callback + "*");
        }
        catch (PlaywrightException)
        {
            // Browser call logs can contain the password or authorization code.
            throw new InvalidOperationException("Keycloak login or redirect failed.");
        }

        var redirect = new Uri(page.Url);
        Assert.Equal(Callback, redirect.GetLeftPart(UriPartial.Path));
        var query = QueryHelpers.ParseQuery(redirect.Query);
        Assert.True(query["state"] == state && query["iss"] == issuer);
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        using var response = await http.PostAsync(issuer + protocol + "/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["client_id"] = Client, ["redirect_uri"] = Callback, ["grant_type"] = "authorization_code",
                ["code"] = query["code"].Single()!, ["code_verifier"] = verifier
            }));
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        return (json.RootElement.GetProperty("access_token").GetString()!,
            json.RootElement.GetProperty("id_token").GetString()!);
    }

    private static byte[] Realm(string password) => Encoding.UTF8.GetBytes($$"""
        {
          "realm": "fixture", "enabled": true, "registrationAllowed": false,
          "clients": [{
            "clientId": "{{Client}}", "publicClient": true, "standardFlowEnabled": true,
            "implicitFlowEnabled": false, "directAccessGrantsEnabled": false, "fullScopeAllowed": false,
            "redirectUris": ["{{Callback}}"], "attributes": { "pkce.code.challenge.method": "S256" },
            "protocolMappers": [{
              "name": "api", "protocol": "openid-connect", "protocolMapper": "oidc-audience-mapper",
              "config": { "included.custom.audience": "{{BearerProbe.Audience}}",
                          "access.token.claim": "true", "id.token.claim": "true" }
            }]
          }],
          "users": [{
            "id": "{{BearerProbe.Subject}}", "username": "fixture", "enabled": true,
            "firstName": "Test", "lastName": "Fixture", "email": "fixture@example.invalid", "emailVerified": true,
            "credentials": [{ "type": "password", "value": "{{password}}", "temporary": false }]
          }]
        }
        """);
}
