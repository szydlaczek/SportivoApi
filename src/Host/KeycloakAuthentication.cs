using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sportivo.Platform;

namespace Sportivo.Host;

public static class KeycloakAuthentication
{
    private sealed class CurrentActor : ICurrentActor
    {
        public ExternalIdentity? Identity { get; set; }
    }

    public static void AddKeycloakAuthentication(this WebApplicationBuilder builder)
    {
        var settings = builder.Configuration.GetSection("Keycloak");
        var issuer = settings["Issuer"];
        var audience = settings["Audience"];
        var local = settings["AllowLoopbackHttp"] == "true";
        var disabled = !settings.Exists();
        if (!disabled)
        {
            if (settings["AllowLoopbackHttp"] is not (null or "false" or "true") ||
                !Uri.TryCreate(issuer, UriKind.Absolute, out var uri) ||
                !uri.IsWellFormedOriginalString() || uri.UserInfo.Length != 0 ||
                uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                string.IsNullOrWhiteSpace(audience) || audience.Any(char.IsWhiteSpace) ||
                (local && (!builder.Environment.IsDevelopment() ||
                           !IPAddress.TryParse(uri.Host, out var address) || !IPAddress.IsLoopback(address))) ||
                !(uri.Scheme == Uri.UriSchemeHttps || (local && uri.Scheme == Uri.UriSchemeHttp)))
                throw new InvalidOperationException("Invalid Keycloak issuer, audience or loopback configuration.");
        }

        builder.Services.AddScoped<ICurrentActor, CurrentActor>();
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.SaveToken = false;
            options.IncludeErrorDetails = false;
            if (disabled)
            {
                // Health-only mode: never accept credentials, even if a bearer header is supplied.
                options.Events.OnMessageReceived = context =>
                {
                    context.NoResult();
                    return Task.CompletedTask;
                };
                return;
            }

            options.Authority = issuer;
            options.RequireHttpsMetadata = !local;
            options.BackchannelHttpHandler = new MetadataHandler(new Uri(issuer!));
            options.RefreshOnIssuerKeyNotFound = true;
            options.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                IgnoreTrailingSlashWhenValidatingAudience = false,
                ValidateIssuerSigningKey = true,
                RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.Zero
            };
            options.Events.OnTokenValidated = context =>
            {
                if (context.SecurityToken is not JsonWebToken token ||
                    ReadIdentity(token, issuer!) is not { } identity)
                {
                    context.Fail("Invalid Keycloak access token.");
                    return Task.CompletedTask;
                }

                // Directory owns permissions. Do not propagate token roles or other claims.
                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim("iss", identity.Issuer), new Claim("sub", identity.Subject)], context.Scheme.Name));
                var actor = (CurrentActor)context.HttpContext.RequestServices.GetRequiredService<ICurrentActor>();
                actor.Identity = identity;
                return Task.CompletedTask;
            };
        });
    }

    // Read only the already validated payload. IdentityModel can coerce numeric sub to text.
    private static ExternalIdentity? ReadIdentity(JsonWebToken token, string issuer)
    {
        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.EncodedPayload));
        string? Field(string name)
        {
            var fields = payload.RootElement.EnumerateObject().Where(p => p.NameEquals(name)).ToArray();
            return fields.Length == 1 && fields[0].Value.ValueKind == JsonValueKind.String
                ? fields[0].Value.GetString() : null;
        }

        var subject = Field("sub");
        return Field("iss") == issuer && Field("typ") == "Bearer" && !string.IsNullOrWhiteSpace(subject)
            ? new ExternalIdentity(issuer, subject) : null;
    }

    // Discovery and key refresh must stay on the configured Keycloak origin.
    private sealed class MetadataHandler(Uri issuer)
        : DelegatingHandler(new HttpClientHandler { AllowAutoRedirect = false })
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            var target = request.RequestUri!;
            if (target.Scheme != issuer.Scheme || target.IdnHost != issuer.IdnHost ||
                target.Port != issuer.Port || target.UserInfo.Length != 0)
                throw new HttpRequestException("Untrusted Keycloak metadata origin.");
            return base.SendAsync(request, cancellation);
        }
    }
}
