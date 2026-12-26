namespace Nexus.Application.Abstractions;

public interface IAccessTokenIssuer
{
    string Issue(Guid userId, DateTimeOffset nowUtc);
}
