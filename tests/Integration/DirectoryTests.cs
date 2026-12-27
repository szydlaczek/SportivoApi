using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sportivo.Directory;
using Sportivo.Integration.Oidc;
using Sportivo.Platform;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sportivo.Integration;

public class DirectoryTests
{
    internal const string Image = "postgres:17-alpine@sha256:84962f84a57fd2e6333de040999ad81cb6497e10bbf428579955fec06c5db325";
    private const string Issuer = "https://fixture.invalid/Realm";
    private const string Subject = "Subject-P";

    private sealed record Actor(ExternalIdentity? Identity) : ICurrentActor;

    [Fact]
    public async Task Migration_history_must_match_directory_exactly_without_writes()
    {
        await using var postgres = new PostgreSqlBuilder(Image).Build();
        await postgres.StartAsync();
        var builder = BearerProbe.CreateBuilder(null, null, audience: null);
        builder.Configuration["ConnectionStrings:Postgres"] = postgres.GetConnectionString();
        await using var host = Program.Build(builder);
        await using var scope = host.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<DirectoryDbContext>();
        await reader.Database.OpenConnectionAsync();
        await reader.Database.ExecuteSqlRawAsync("SET default_transaction_read_only = on");

        await using var setup = host.Services.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<DirectoryDbContext>();
        Task<bool> HasSchema() => db.Database.SqlQueryRaw<bool>("""
            SELECT EXISTS (SELECT FROM pg_namespace WHERE nspname = 'directory') AS "Value"
            """).SingleAsync();

        Assert.False(await HasSchema());
        Assert.False(await reader.HasCurrentMigrationHistoryAsync(default));
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE public."__EFMigrationsHistory" ("MigrationId" text PRIMARY KEY, "ProductVersion" text);
            INSERT INTO public."__EFMigrationsHistory" VALUES ('20261225091343_InitialDirectory', '10.0.16');
            """);
        Assert.False(await reader.HasCurrentMigrationHistoryAsync(default));
        Assert.False(await HasSchema());

        await db.Database.MigrateAsync();
        var account = new UserAccount(Guid.NewGuid(), true);
        db.Add(account);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        async Task Check(bool expected)
        {
            var before = await db.Database.GetAppliedMigrationsAsync();
            Assert.Equal(expected, await reader.HasCurrentMigrationHistoryAsync(default));
            Assert.Equal(before, await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal(account, await db.Set<UserAccount>().AsNoTracking().SingleAsync());
        }

        await Check(true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            reader.HasCurrentMigrationHistoryAsync(new CancellationToken(canceled: true)));

        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO directory."__EFMigrationsHistory" VALUES ('20990101000000_Future', '10.0.16')
            """);
        await Check(false);
        await db.Database.ExecuteSqlRawAsync("""DELETE FROM directory."__EFMigrationsHistory" """);
        await Check(false);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO directory."__EFMigrationsHistory" SELECT lower("MigrationId"), "ProductVersion"
            FROM public."__EFMigrationsHistory"
            """);
        await Check(false);
        await db.Database.ExecuteSqlRawAsync("""
            DELETE FROM directory."__EFMigrationsHistory";
            INSERT INTO directory."__EFMigrationsHistory" SELECT * FROM public."__EFMigrationsHistory";
            """);
        await Check(true);

        await postgres.StopAsync();
        await Assert.ThrowsAnyAsync<Npgsql.NpgsqlException>(() => reader.HasCurrentMigrationHistoryAsync(default));
    }

    [Fact]
    public async Task Idempotent_sql_preserves_data_and_enforces_exact_external_links()
    {
        await using var postgres = new PostgreSqlBuilder(Image).Build();
        await postgres.StartAsync();
        await using var db = new DirectoryDesignFactory().CreateDbContext([]);
        db.Database.SetConnectionString(postgres.GetConnectionString());
        Assert.False(db.Database.HasPendingModelChanges());
        var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE directory.\"IdentityLinks\"", sql);
        Assert.Contains("COLLATE \"C\"", sql);
        await db.Database.ExecuteSqlRawAsync(sql);

        var p = Guid.NewGuid();
        var q = Guid.NewGuid();
        db.AddRange(new UserAccount(p, true), new UserAccount(q, true),
            new IdentityLink(Issuer, Subject, p),
            new IdentityLink(Issuer.ToLowerInvariant(), Subject, q),
            new IdentityLink("https://other.invalid/Realm", Subject, q),
            new IdentityLink(Issuer, Subject.ToLowerInvariant(), q));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var history = await db.Database.GetAppliedMigrationsAsync();
        Assert.Equal(["20261225091343_InitialDirectory"], history);
        await db.Database.ExecuteSqlRawAsync(sql);
        Assert.Equal(history, await db.Database.GetAppliedMigrationsAsync());
        var schemas = await db.Database.SqlQueryRaw<string>("""
            SELECT table_schema FROM information_schema.tables WHERE table_name = '__EFMigrationsHistory'
            """).ToArrayAsync();
        Assert.Equal(["directory"], schemas);
        var textColumns = await db.Database.SqlQueryRaw<string>("""
            SELECT table_name || '.' || column_name FROM information_schema.columns
            WHERE table_schema = 'directory' AND table_name <> '__EFMigrationsHistory'
              AND data_type NOT IN ('uuid', 'boolean')
            ORDER BY column_name
            """).ToArrayAsync();
        Assert.Equal(["IdentityLinks.Issuer", "IdentityLinks.Subject"], textColumns);

        Task<Guid?> Resolve(string issuer, string subject) =>
            new MembershipReader(db, new Actor(new ExternalIdentity(issuer, subject))).ActiveAccountIdAsync(default);
        Assert.Equal(p, await Resolve(Issuer, Subject));
        Assert.Equal(q, await Resolve(Issuer.ToLowerInvariant(), Subject));
        Assert.Equal(q, await Resolve("https://other.invalid/Realm", Subject));
        Assert.Equal(q, await Resolve(Issuer, Subject.ToLowerInvariant()));
        Assert.Null(await Resolve(Issuer + "/", Subject));
        Assert.Null(await Resolve(Issuer, Subject + " "));

        // No tracked copy of the original link. PostgreSQL itself must reject this insert.
        db.Add(new IdentityLink(Issuer, Subject, q));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var violation = Assert.IsType<Npgsql.PostgresException>(error.InnerException);
        Assert.Equal(Npgsql.PostgresErrorCodes.UniqueViolation, violation.SqlState);
        Assert.Equal("PK_IdentityLinks", violation.ConstraintName);
    }

    private sealed record Snapshot(Guid? AccountId, Guid[] Clubs, bool Member);

    [Fact]
    public async Task Verified_actor_sees_only_active_memberships_after_commit_with_the_same_jwt()
    {
        await using var postgres = new PostgreSqlBuilder(Image).Build();
        await postgres.StartAsync();
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        var builder = BearerProbe.CreateBuilder(Issuer, key);
        builder.Configuration["ConnectionStrings:Postgres"] = postgres.GetConnectionString();
        await using var host = Program.Build(builder);
        // Test-only projection. No list endpoint or status contract in the application.
        host.MapGet("/snapshot/{clubId:guid}", async (Guid clubId, MembershipReader reader, CancellationToken ct) =>
            new Snapshot(await reader.ActiveAccountIdAsync(ct), await reader.ActiveClubIdsAsync(ct),
                await reader.IsActiveMemberAsync(clubId, ct))).RequireAuthorization();
        await host.StartAsync();
        using var client = host.GetTestClient();
        await using var scope = host.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<DirectoryDbContext>();
        Assert.Empty(await writer.Database.GetAppliedMigrationsAsync());
        await writer.Database.MigrateAsync();

        var p = Guid.NewGuid();
        var q = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        writer.AddRange(new UserAccount(p, true), new UserAccount(q, true),
            new IdentityLink(Issuer, Subject, p), new IdentityLink(Issuer, "Subject-Q", q),
            new Club(a, true), new Club(b, true),
            new ClubMembership(p, a, true), new ClubMembership(p, b, true));
        await writer.SaveChangesAsync();
        writer.ChangeTracker.Clear();
        await writer.Database.MigrateAsync();
        Assert.Single(await writer.Database.GetAppliedMigrationsAsync());

        string Issue(string sub) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = BearerProbe.Audience,
            Expires = DateTime.UtcNow.AddMinutes(10),
            Claims = new Dictionary<string, object> { ["typ"] = "Bearer", ["sub"] = sub },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
        });

        async Task Check(string jwt, Guid? account, Guid selected, params Guid[] expected)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
            var result = await client.GetFromJsonAsync<Snapshot>($"/snapshot/{selected}");
            Assert.NotNull(result);
            Assert.Equal(account, result.AccountId);
            Assert.Equal(expected.Order(), result.Clubs.Order());
            Assert.Equal(expected.Contains(selected), result.Member);
        }

        var token = Issue(Subject);
        await Check(token, p, a, a, b);
        await Check(token, p, Guid.NewGuid(), a, b);
        await Check(Issue("Subject-Q"), q, a);
        await Check(Issue("unlinked"), null, a);
        Assert.Equal(2, await writer.Set<UserAccount>().CountAsync());
        var links = await writer.Set<IdentityLink>().AsNoTracking().OrderBy(l => l.Subject).ToArrayAsync();
        Assert.Equal([new IdentityLink(Issuer, Subject, p), new IdentityLink(Issuer, "Subject-Q", q)], links);
        Assert.Equal(2, await writer.Set<ClubMembership>().CountAsync());
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<MembershipReader>().ActiveClubIdsAsync(default));

        await using (var tx = await writer.Database.BeginTransactionAsync())
        {
            Assert.Equal(1, await writer.Set<ClubMembership>().Where(m => m.AccountId == p && m.ClubId == a)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, false)));
            await Check(token, p, a, a, b);
            await tx.CommitAsync();
        }
        await Check(token, p, a, b);
        await Check(token, p, b, b);
        await writer.Set<Club>().Where(c => c.Id == b).ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, false));
        await Check(token, p, b);
        await writer.Set<Club>().Where(c => c.Id == b).ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, true));
        await Check(token, p, b, b);
        await writer.Set<UserAccount>().Where(u => u.Id == p).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        await Check(token, null, b);
    }
}
