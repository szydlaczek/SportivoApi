using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace Sportivo.Integration.Clubs;

public record ClubProbe(string? ClubId, bool List = false);
public record Decision(int Status, string[]? Clubs = null);

public sealed class Effects
{
    private int count;
    public int Count => Volatile.Read(ref count);
    public void Record() => Interlocked.Increment(ref count);
}

// The message carries no identity or permission. Both entry points reach this guard.
public static class ClubProbeHandler
{
    public static async Task<Decision> Handle(ClubProbe probe, IHttpContextAccessor context,
        NpgsqlDataSource db, Effects effects, CancellationToken cancellation)
    {
        if (context.HttpContext is not { } request) return new(401);
        var actor = (await request.AuthenticateAsync()).Principal;
        if (actor?.Identity?.IsAuthenticated != true ||
            actor.FindFirst("iss")?.Value is not { } issuer ||
            actor.FindFirst("sub")?.Value is not { } subject)
            return new(401);

        if (!probe.List && string.IsNullOrWhiteSpace(probe.ClubId)) return new(403);

        await using var query = db.CreateCommand("""
            SELECT m.club, EXISTS (
                SELECT FROM permissions p
                WHERE p.person = m.person AND p.club = m.club AND p.permission = 'probe.read'
            )
            FROM identities i
            JOIN memberships m ON m.person = i.person
            JOIN clubs c ON c.id = m.club
            WHERE i.issuer = $1 AND i.subject = $2 AND i.active AND m.active AND c.active
            ORDER BY m.club
            """);
        query.Parameters.AddWithValue(issuer);
        query.Parameters.AddWithValue(subject);
        var clubs = new List<string>();
        try
        {
            await using var rows = await query.ExecuteReaderAsync(cancellation);
            while (await rows.ReadAsync(cancellation))
            {
                var club = rows.GetString(0);
                if (probe.List) clubs.Add(club);
                else if (club == probe.ClubId && rows.GetBoolean(1))
                {
                    effects.Record();
                    return new(200);
                }
            }
        }
        catch (NpgsqlException)
        {
            return new(503);
        }

        return probe.List ? new(200, clubs.ToArray()) : new(403);
    }
}
