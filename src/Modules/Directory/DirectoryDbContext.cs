using Microsoft.EntityFrameworkCore;

namespace Sportivo.Directory;

internal sealed record UserAccount(Guid Id, bool IsActive);
internal sealed record IdentityLink(string Issuer, string Subject, Guid AccountId);
internal sealed record Club(Guid Id, bool IsActive);
internal sealed record ClubMembership(Guid AccountId, Guid ClubId, bool IsActive);

internal sealed class DirectoryDbContext(DbContextOptions<DirectoryDbContext> options) : DbContext(options)
{
    internal const string Schema = "directory";

    internal async Task<bool> HasCurrentMigrationHistoryAsync(CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var expected = Database.GetMigrations().Order(StringComparer.Ordinal).ToArray();
        var applied = await Database.GetAppliedMigrationsAsync(cancellation);
        return expected.Length > 0 &&
            expected.SequenceEqual(applied.Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.Entity<UserAccount>().ToTable("Accounts").HasKey(a => a.Id);
        model.Entity<Club>().ToTable("Clubs").HasKey(c => c.Id);

        var links = model.Entity<IdentityLink>();
        links.ToTable("IdentityLinks");
        links.HasKey(l => new { l.Issuer, l.Subject });
        links.Property(l => l.Issuer).UseCollation("C");
        links.Property(l => l.Subject).UseCollation("C");
        links.HasOne<UserAccount>().WithMany().HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);

        var memberships = model.Entity<ClubMembership>();
        memberships.ToTable("Memberships");
        memberships.HasKey(m => new { m.AccountId, m.ClubId });
        memberships.HasOne<UserAccount>().WithMany().HasForeignKey(m => m.AccountId).OnDelete(DeleteBehavior.Restrict);
        memberships.HasOne<Club>().WithMany().HasForeignKey(m => m.ClubId).OnDelete(DeleteBehavior.Restrict);
    }
}
