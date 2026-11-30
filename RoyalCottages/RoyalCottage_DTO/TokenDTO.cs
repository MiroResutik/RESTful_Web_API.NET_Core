namespace RoyalCottage_DTO
{
    public class TokenDTO
    {
        // Access token for the user
        public string? AccessToken { get; set; }
        // Refresh token for the user
        public string? RefreshToken { get; set; }
        // Expiration time of the access token
        public DateTime? ExpiresAt { get; set; }

    }
}
