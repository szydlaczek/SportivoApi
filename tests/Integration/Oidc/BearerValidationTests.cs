using System.Net;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Sportivo.Integration.Oidc;

public class BearerValidationTests
{
    [Fact]
    public async Task Signed_controls_isolate_each_rejection_without_waiting_for_expiry()
    {
        const string issuer = "https://fixture.invalid/realm";
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        await using var api = await BearerProbe.Start(issuer, key);
        var handler = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false };
        var now = DateTime.UtcNow;

        string Issue(Action<SecurityTokenDescriptor>? change = null)
        {
            var token = new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = BearerProbe.Audience,
                Claims = new Dictionary<string, object> { ["sub"] = BearerProbe.Subject, ["typ"] = "Bearer" },
                NotBefore = now.AddHours(-2),
                Expires = now.AddHours(2),
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
            };
            change?.Invoke(token);
            return handler.CreateToken(token);
        }

        await api.Expect(Issue(), HttpStatusCode.OK);
        await api.Expect(null, HttpStatusCode.Unauthorized);
        await api.Expect("not-a-jwt", HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.SigningCredentials = null), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.SigningCredentials = new(key, SecurityAlgorithms.RsaSha512)), HttpStatusCode.Unauthorized);
        using var foreign = RSA.Create(2048);
        await api.Expect(Issue(t => t.SigningCredentials = new(new RsaSecurityKey(foreign), SecurityAlgorithms.RsaSha256)),
            HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Issuer += "/"), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Audience += "/"), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Expires = now.AddHours(-1)), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Expires = null), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.NotBefore = now.AddHours(1)), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims.Remove("sub")), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims["sub"] = " "), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims["sub"] = 123), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims["sub"] = new[] { "a", "b" }), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims["typ"] = "ID"), HttpStatusCode.Unauthorized);
        await api.Expect(Issue(t => t.Claims.Remove("typ")), HttpStatusCode.Unauthorized);

        var other = Issue(t =>
        {
            t.Claims["sub"] = " mixed-Case ";
            t.Claims["role"] = "admin";
            t.Claims["permission"] = "anything";
        });
        await Task.WhenAll(api.Expect(other, HttpStatusCode.OK, " mixed-Case "),
            api.Expect(Issue(), HttpStatusCode.OK), api.Expect(null, HttpStatusCode.Unauthorized));

        const string second = issuer + "/";
        await using var otherApi = await BearerProbe.Start(second, key);
        await otherApi.Expect(Issue(t => t.Issuer = second), HttpStatusCode.OK);
        await otherApi.Expect(Issue(), HttpStatusCode.Unauthorized);
        await using var disabled = await BearerProbe.Start(null, key);
        await disabled.Expect(Issue(), HttpStatusCode.Unauthorized);
        await disabled.Expect(null, HttpStatusCode.Unauthorized);
    }
}
