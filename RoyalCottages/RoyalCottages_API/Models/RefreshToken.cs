using System.ComponentModel.DataAnnotations;

namespace RoyalCottages_API.Models
{
    public class RefreshToken
    {
        [Key]
        public int Id { get; set; }
        public string UserId { get; set; } = default!; // Foreign key to the User entity
        public string JwtTokenId { get; set; } = default!; // Foreign key to the JWT token entity
        public string RefreshTokenValue { get; set; } = default!; // The actual refresh token string
        public bool IsValid { get; set; }
        public DateTime ExpiresAt { get; set; }

    }
}
