namespace bionicpro_auth;

public class TokenRefreshMiddleware(RequestDelegate next, ILogger<TokenRefreshMiddleware> logger, TokenProtector tokenProtector)
{
    public async Task InvokeAsync(HttpContext context, SessionManager sessionManager, KeycloakClient keycloakClient)
    {
        if (context.Request.Path.StartsWithSegments("/api/auth/login"))
        {
            await next(context);
            return;
        }

        if (!context.Request.Cookies.TryGetValue(CookieNames.Session, out var sessionId))
        {
            await next(context);
            return;
        }

        var session = sessionManager.GetSession(sessionId);

        if (session == null || session.AccessTokenExpiresAt < DateTime.UtcNow)
        {
            logger.LogInformation("Access token полностью истек");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        if (session.AccessTokenExpiresAt >= DateTime.UtcNow.AddMinutes(2))
        {
            await next(context);
            return;
        }

        var refreshToken = tokenProtector.Decrypt(session.EncryptedRefreshToken);

        var newTokenResponse = await keycloakClient.Refresh(refreshToken);

        var newSessionId = sessionManager.UpdateAccessToken(sessionId, newTokenResponse, session.UserId);

        context.Response.Cookies.Append(
            CookieNames.Session,
            newSessionId,
            new CookieOptions { HttpOnly = true, Secure = true, Expires = DateTimeOffset.UtcNow.AddMinutes(3) });

        logger.LogInformation("Access token обновлен");

        await next(context);
    }
}