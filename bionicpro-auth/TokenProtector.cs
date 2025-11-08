using Microsoft.AspNetCore.DataProtection;

namespace bionicpro_auth;

public class TokenProtector(IDataProtectionProvider dataProtectionProvider)
{
    private readonly IDataProtector _dataProtector = dataProtectionProvider.CreateProtector("RefreshTokenProtection");

    public string Encrypt(string refreshToken)
    {
        var tokenBytes = System.Text.Encoding.UTF8.GetBytes(refreshToken);
        var encryptedBytes = _dataProtector.Protect(tokenBytes);
        return Convert.ToBase64String(encryptedBytes);
    }

    public string Decrypt(string encryptedRefreshToken)
    {
        var encryptedBytes = Convert.FromBase64String(encryptedRefreshToken);
        var tokenBytes = _dataProtector.Unprotect(encryptedBytes);
        return System.Text.Encoding.UTF8.GetString(tokenBytes);
    }
}