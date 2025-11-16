using System.Text.Json;

namespace bionicpro_auth;

public class KeycloakClient(HttpClient httpClient, IConfiguration configuration, ILogger<KeycloakClient> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly string _keycloakUrl = configuration["Keycloak:Url"] ?? throw new ArgumentNullException("Keycloak:Url");
    private readonly string _realm = configuration["Keycloak:Realm"] ?? throw new ArgumentNullException("Keycloak:Realm");
    private readonly string _clientId = configuration["Keycloak:ClientId"] ?? throw new ArgumentNullException("Keycloak:ClientId");
    private readonly string _clientSecret = configuration["Keycloak:ClientSecret"] ?? throw new ArgumentNullException("Keycloak:ClientSecret");

    public async Task<TokenResponse> Authenticate(string username, string password, CancellationToken ct = default)
    {
        var tokenEndpoint = $"{_keycloakUrl}/realms/{_realm}/protocol/openid-connect/token";

        var content = new FormUrlEncodedContent([
            new("client_id", _clientId),
            new("client_secret", _clientSecret),
            new("username", username),
            new("password", password),
            new("grant_type", "password")
        ]);

        var response = await httpClient.PostAsync(tokenEndpoint, content, ct);
        
        var jsonResponse = await response.Content.ReadAsStringAsync(ct);
        logger.LogInformation(jsonResponse);

        response.EnsureSuccessStatusCode();

        return JsonSerializer.Deserialize<TokenResponse>(jsonResponse, SerializerOptions)
               ?? throw new InvalidOperationException("Не удалось десериализовать ответ");
    }

    public async Task<TokenResponse> Refresh(string refreshToken)
    {
        var tokenEndpoint = $"{_keycloakUrl}/realms/{_realm}/protocol/openid-connect/token";

        var content = new FormUrlEncodedContent([
            new("client_id", _clientId),
            new("client_secret", _clientSecret),
            new("refresh_token", refreshToken),
            new("grant_type", "refresh_token")
        ]);

        var response = await httpClient.PostAsync(tokenEndpoint, content);
        
        var jsonResponse = await response.Content.ReadAsStringAsync();
        logger.LogInformation(jsonResponse);

        response.EnsureSuccessStatusCode();

        return JsonSerializer.Deserialize<TokenResponse>(jsonResponse, SerializerOptions)
            ?? throw new InvalidOperationException("Не удалось десериализовать ответ");
    }
}