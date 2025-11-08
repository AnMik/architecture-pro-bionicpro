namespace bionicpro_auth;

public record AuthRequest(string Username, string Password);

public record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn);

public record Session(string AccessToken, string EncryptedRefreshToken, DateTime AccessTokenExpiresAt);

public static class CookieNames
{
    public const string Session = "SessionId";
}
