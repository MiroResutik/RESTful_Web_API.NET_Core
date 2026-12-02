using RoyalCottages_API.Models;

namespace RoyalCottages_API.Services.IServices
{
    public interface ITokenService
    {
        // Method to generate a JWT token for a given user
        Task<string> GenerateJwtTokenAsync(ApplicationUser user);

        // Method to generate a refresh JWT token
        Task<string> GenerateRefreshJwtTokenAsync();

        // Method to save a refresh token for a given user
        Task SaveRefreshTokenAsync(string userId, string jwtTokenId, string refreshToken, DateTime expiresAt);

        // Method to revoke a refresh token for a given user
        Task<bool> RevokeRefreshTokenAsync(string refreshTokenId);

        // Method to validate a refresh token and check its validity, user ID, token family ID, and whether it has been reused
        Task<(bool IsValid, string? UserId, string? TokenFamilyId, bool TokenReused)> ValidateRefreshTokenAsync(string refreshToken);
    }
}
