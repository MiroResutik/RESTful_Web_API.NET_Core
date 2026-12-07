using System.Security.Claims;

namespace RoyalCottage_Web.Services.IServices
{
    public interface ITokenProvider
    {
        // Set the JWT token in the provider
        void SetToken(string accessToken, string refreshToken);

        // Get the JWT access token from the provider
        string? GetAccessToken();

        // Get the JWT refresh token from the provider
        string? GetRefreshToken();

        // Clear the JWT token from the provider
        void ClearToken();

        // Create a ClaimsPrincipal from the JWT token
        ClaimsPrincipal? CreatePrincipalFromJwtToken(string token);
    }
}
