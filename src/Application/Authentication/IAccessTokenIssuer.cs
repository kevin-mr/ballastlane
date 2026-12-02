namespace Application.Authentication;

public interface IAccessTokenIssuer
{
    AccessToken Issue(AuthUser user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
