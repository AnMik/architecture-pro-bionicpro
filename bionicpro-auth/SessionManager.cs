using Microsoft.Extensions.Caching.Memory;

namespace bionicpro_auth;

public class SessionManager(TokenProtector tokenProtector, IMemoryCache memoryCache)
{
    public string CreateSession(TokenResponse tokenResponse, string userId)
    {
        var sessionId = Guid.NewGuid().ToString();

        memoryCache.Set(
            sessionId,
            new Session(
                AccessToken: tokenResponse.AccessToken,
                EncryptedRefreshToken: tokenProtector.Encrypt(tokenResponse.RefreshToken),
                AccessTokenExpiresAt: DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn),
                UserId: userId),
            TimeSpan.FromHours(1));

        return sessionId;
    }

    public Session? GetSession(string sessionId) => memoryCache.Get<Session>(sessionId);

    public string UpdateAccessToken(string sessionId, TokenResponse newTokenResponse, string userId)
    {
        var session = GetSession(sessionId) ?? throw new InvalidOperationException("Сессия не найдена");
        
        var newSessionId = Guid.NewGuid().ToString();

        memoryCache.Set(
            newSessionId,
            new Session(
                AccessToken: newTokenResponse.AccessToken,
                EncryptedRefreshToken: session.EncryptedRefreshToken,
                AccessTokenExpiresAt: DateTime.UtcNow.AddSeconds(newTokenResponse.ExpiresIn),
                UserId: userId),
            TimeSpan.FromHours(1));
        
        memoryCache.Set(sessionId, session, TimeSpan.FromSeconds(10));
        
        return newSessionId;
    }
}