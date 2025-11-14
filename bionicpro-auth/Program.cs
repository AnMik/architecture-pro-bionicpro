using bionicpro_auth;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDataProtection();

builder.Services
    .AddHttpClient()
    .AddMemoryCache()
    .AddSingleton<TokenProtector>()
    .AddSingleton<KeycloakClient>()
    .AddSingleton<SessionManager>()
    .AddCors(
        options => options.AddPolicy(
            "AllowFrontend",
            policy => policy.WithOrigins("http://localhost:3000").AllowAnyMethod().AllowAnyHeader().AllowCredentials()));

var app = builder.Build();

app
    .UseCors("AllowFrontend")
    .UseMiddleware<TokenRefreshMiddleware>();

app.MapPost(
    "/api/auth/login",
    async (HttpRequest httpRequest,
        [FromServices] KeycloakClient keycloakClient,
        [FromServices] SessionManager sessionManager,
        AuthRequest request,
        CancellationToken ct = default) =>
    {
        var tokenResponse = await keycloakClient.Authenticate(request.Username, request.Password, ct);

        var sessionId = sessionManager.CreateSession(tokenResponse, UserIdMapping.GetId(request.Username));

        httpRequest.HttpContext.Response.Cookies.Append(
            CookieNames.Session,
            sessionId,
            new CookieOptions { HttpOnly = true, Secure = true, Expires = DateTimeOffset.UtcNow.AddMinutes(3) });

        return Results.Ok(new AuthResponse(UserIdMapping.GetId(request.Username)));
    });

app.MapGet(
    "/api/auth/validate",
    (HttpRequest httpRequest, [FromServices] SessionManager sessionManager) =>
    {
        if (!httpRequest.Cookies.TryGetValue(CookieNames.Session, out var sessionId))
        {
            return Results.Unauthorized();
        }
        
        var session = sessionManager.GetSession(sessionId);
        if (session == null)
        {
            return Results.Unauthorized();
        }
        
        return Results.Ok(new AuthResponse(session.UserId));
    });

app.Run("http://+:8081");



public static class UserIdMapping
{
    public static string GetId(string name) => name switch
    {
        "user1" => "1",
        "user2" => "2",
        _ => ""
    };
}