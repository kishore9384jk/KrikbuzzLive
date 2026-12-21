using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace KrikbuzzLive.API.Helpers;

public static class RefreshTokenHelper
{
    public static string Generate()
    {
        return WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(64));
    }

    public static string Hash(string token)
    {
        var hash = SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hash);
    }
}