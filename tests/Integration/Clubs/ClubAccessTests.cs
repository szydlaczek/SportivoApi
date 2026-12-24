using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sportivo.Integration.Clubs;

public class ClubAccessTests
{
    private const string Issuer = "https://fixture.invalid/realm";
    private const string Image = "postgres:17-alpine@sha256:84962f84a57fd2e6333de040999ad81cb6497e10bbf428579955fec06c5db325";

    [Fact]
    public async Task Http_and_scoped_bus_recheck_membership_and_grant_after_commit()
    {
        await using var postgres = new PostgreSqlBuilder(Image).Build();
        await postgres.StartAsync();
        await using var db = NpgsqlDataSource.Create(postgres.GetConnectionString());
        // Keep the writer checked out so the handler must read in a different session.
        await using var writer = await db.OpenConnectionAsync();
        await using var seed = new NpgsqlCommand($"""
            CREATE TABLE identities(person text PRIMARY KEY, issuer text, subject text, active bool, UNIQUE(issuer, subject));
            CREATE TABLE clubs(id text PRIMARY KEY, active bool);
            CREATE TABLE memberships(person text, club text, active bool, PRIMARY KEY(person, club));
            CREATE TABLE permissions(person text, club text, permission text, PRIMARY KEY(person, club, permission));
            INSERT INTO identities VALUES ('P','{Issuer}','Subject-P',true), ('Q','{Issuer}','Subject-Q',true);
            INSERT INTO clubs VALUES ('A',true), ('B',true);
            INSERT INTO memberships VALUES ('P','A',true), ('P','B',true);
            INSERT INTO permissions VALUES ('P','A','probe.read'), ('Q','B','probe.read');
            """, writer);
        await seed.ExecuteNonQueryAsync();

        await using var host = new ClubHost(Issuer);
        await host.Start(db);
        var p = host.Issue("Subject-P");
        var q = host.Issue("Subject-Q");
        await host.List(p, "A", "B");
        await host.Read(p, "A", 200);
        await host.Read(p, "B", 403);
        await host.Read(p, "X", 403);
        await host.Read(p, null, 403);
        await host.Read(null, "A", 401);
        await host.List(q);
        await host.Read(q, "A", 403);
        await host.Read(q, "B", 403); // A grant alone cannot create membership.

        var unlinked = host.Issue("subject-p");
        await host.List(unlinked);
        await host.Read(unlinked, "A", 403);
        // The second host validates its own issuer and key, so this is not an invalid-token denial.
        await using (var other = new ClubHost(Issuer + "/"))
        {
            await other.Start(db);
            var sameSubject = other.Issue("Subject-P");
            await other.List(sameSubject);
            await other.Read(sameSubject, "A", 403);
        }
        await using var count = new NpgsqlCommand("SELECT count(*) FROM identities", writer);
        Assert.Equal(2L, await count.ExecuteScalarAsync());

        await using (var tx = await writer.BeginTransactionAsync())
        {
            await using var revoke = new NpgsqlCommand("DELETE FROM permissions WHERE person='P' AND club='A'", writer, tx);
            Assert.Equal(1, await revoke.ExecuteNonQueryAsync());
            await host.Read(p, "A", 200);
            await tx.CommitAsync();
        }
        await host.Read(p, "A", 403);
        await host.List(p, "A", "B");

        await using var change = new NpgsqlCommand("""
            INSERT INTO permissions VALUES ('P','A','probe.read'), ('P','B','probe.read');
            UPDATE memberships SET active=false WHERE person='P' AND club='A';
            """, writer);
        await change.ExecuteNonQueryAsync();
        await host.List(p, "B");
        await host.Read(p, "A", 403);
        await host.Read(p, "B", 200);
        change.CommandText = "UPDATE clubs SET active=false WHERE id='B'";
        Assert.Equal(1, await change.ExecuteNonQueryAsync());
        await host.List(p);
        await host.Read(p, "B", 403);

        change.CommandText = "UPDATE memberships SET active=true WHERE person='P' AND club='A'";
        Assert.Equal(1, await change.ExecuteNonQueryAsync());
        await host.Read(p, "A", 200);
        change.CommandText = "UPDATE identities SET active=false WHERE person='P'";
        Assert.Equal(1, await change.ExecuteNonQueryAsync());
        await host.List(p);
        await host.Read(p, "A", 403);
        change.CommandText = "UPDATE identities SET active=true WHERE person='P'";
        Assert.Equal(1, await change.ExecuteNonQueryAsync());
        await host.Read(p, "A", 200);

        await postgres.StopAsync();
        await host.Read(p, "A", 503);
    }
}
