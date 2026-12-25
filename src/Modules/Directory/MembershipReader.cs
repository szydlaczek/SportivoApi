using Microsoft.EntityFrameworkCore;
using Sportivo.Platform;

namespace Sportivo.Directory;

internal sealed class MembershipReader(DirectoryDbContext db, ICurrentActor actor)
{
    public Task<Guid?> ActiveAccountIdAsync(CancellationToken cancellation) =>
        ActiveAccounts().Select(id => (Guid?)id).SingleOrDefaultAsync(cancellation);

    public Task<Guid[]> ActiveClubIdsAsync(CancellationToken cancellation) =>
        ActiveClubs().OrderBy(id => id).ToArrayAsync(cancellation);

    public Task<bool> IsActiveMemberAsync(Guid clubId, CancellationToken cancellation) =>
        ActiveClubs().AnyAsync(id => id == clubId, cancellation);

    private IQueryable<Guid> ActiveAccounts()
    {
        var links = db.Set<IdentityLink>();
        if (actor.Identity is not { } identity)
            return links.Where(_ => false).Select(l => l.AccountId);

        return from link in links
               join account in db.Set<UserAccount>() on link.AccountId equals account.Id
               where account.IsActive && link.Issuer == identity.Issuer && link.Subject == identity.Subject
               select account.Id;
    }

    private IQueryable<Guid> ActiveClubs() =>
        from accountId in ActiveAccounts()
        join membership in db.Set<ClubMembership>() on accountId equals membership.AccountId
        join club in db.Set<Club>() on membership.ClubId equals club.Id
        where membership.IsActive && club.IsActive
        select club.Id;
}
