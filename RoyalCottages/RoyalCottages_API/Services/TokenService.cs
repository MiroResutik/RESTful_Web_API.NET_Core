using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RoyalCottages_API.Data;
using RoyalCottages_API.Models;
using RoyalCottages_API.Services.IServices;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RoyalCottages_API.Services
{
    public class TokenService : ITokenService
    {

        // Inject the database context into the service
        private readonly ApplicationDbContext _db;

        // Inject the configuration into the service
        private readonly IConfiguration _configuration;

        // Inject the UserManager for managing users
        private readonly UserManager<ApplicationUser> _userManager;

        // Constructor for dependency injection
        public TokenService(ApplicationDbContext db, IConfiguration configuration, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _configuration = configuration;
            _userManager = userManager;
        }

        // Generate a JWT token for the specified user
        public async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
        {
            // Get the secret key from the configuration
            var secret = _configuration.GetSection("JwtSettings")["Secret"];
            if (string.IsNullOrEmpty(secret)) throw new InvalidOperationException("JwtSecret not configured");
            var key = Encoding.ASCII.GetBytes(secret);

            // Get the roles of the user from the UserManager
            var roles = await _userManager.GetRolesAsync(user);

            // Ensure the user has an email address, as it is required for generating the JWT
            var email = user.Email ?? throw new InvalidOperationException("User email is required to generate a JWT.");

            // Create a token descriptor with claims, expiration, and signing credentials
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                // Set the subject of the token with claims for user ID, email, and role
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, email),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Role, roles.FirstOrDefault()),
                    new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())
                }),
                // Set the expiration time for the token (5 minutes from now)
                Expires = DateTime.UtcNow.AddMinutes(5),
                // Set the signing credentials using the secret key and HMAC SHA256 algorithm
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            // Create a token handler to generate the JWT token
            var tokenHandler = new JwtSecurityTokenHandler();
            // Create the token using the token descriptor
            var token = tokenHandler.CreateToken(tokenDescriptor);
            // Return the serialized token as a string
            return tokenHandler.WriteToken(token);
        }

        // Generate a refresh token for the specified user
        public async Task<string> GenerateRefreshJwtTokenAsync()
        {
            // Generate a random byte array for the refresh token
            var randomNumber = new byte[64];

            // Use a cryptographic random number generator to fill the byte array
            using var rng = RandomNumberGenerator.Create();

            // Fill the byte array with random bytes
            rng.GetBytes(randomNumber);

            // Convert the random byte array to a Base64 string to use as the refresh token
            var refreshToken = Convert.ToBase64String(randomNumber);

            // Check if the generated refresh token already exists in the database
            var exists = await _db.RefreshTokens.AnyAsync(u => u.RefreshTokenValue == refreshToken);

            // If the refresh token already exists, recursively generate a new one
            if (exists)
            {
                return await GenerateRefreshJwtTokenAsync();
            }

            return refreshToken;
        }


        // Save a refresh token for the specified user
        public async Task SaveRefreshTokenAsync(string userId, string jwtTokenId, string refreshToken, DateTime expiresAt)
        {
            // Create a new RefreshToken entity with the provided information
            var refreshTokenEntity = new RefreshToken
            {
                UserId = userId,
                JwtTokenId = jwtTokenId,
                ExpiresAt = expiresAt,
                RefreshTokenValue=refreshToken,
                IsValid = true

            };

            // Add the new refresh token entity to the database and save changes
            await _db.RefreshTokens.AddAsync(refreshTokenEntity);
            await _db.SaveChangesAsync();
        }

    }
}
