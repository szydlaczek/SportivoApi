namespace Sportivo.Platform;

public sealed record ExternalIdentity(string Issuer, string Subject);

public interface ICurrentActor
{
    ExternalIdentity? Identity { get; }
}
