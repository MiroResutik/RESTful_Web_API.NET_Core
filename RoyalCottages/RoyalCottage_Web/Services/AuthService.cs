using RoyalCottage_DTO;
using RoyalCottage_Web.Models;
using RoyalCottage_Web.Services.IServices;

namespace RoyalCottage_Web.Services
{
    // AuthService class that implements the IAuthService interface for handling authentication-related operations
    public class AuthService : BaseService, IAuthService
    {
        // Define a constant for the API endpoint used for authentication-related requests
        private const string APIEndpoint = "/api/auth";

        // Constructor to initialize the AuthService with dependencies
        public AuthService(IHttpClientFactory httpClient, 
            IConfiguration configuration, 
            ITokenProvider tokenProvider,
            IHttpContextAccessor httpContextAccessor) 
            : base(httpClient, tokenProvider, httpContextAccessor)
        {

        }

        // Implement the LoginAsync method to handle user login requests
        public Task<T?> LoginAsync<T>(LoginRequestDTO loginRequestDTO)
        {
            // Send a POST request to the API endpoint with the provided DTO and token
            return SendAsync<T>(new ApiRequest
            {
                ApiType = SD.ApiType.POST,
                Data = loginRequestDTO,
                Url = APIEndpoint + "/login",
            }, withBearer:false); // Set withBearer to false since the user is not authenticated yet
        }

        // Implement the RefreshTokenAsync method to handle token refresh requests
        public Task<T?> RefreshTokenAsync<T>(RefreshTokenRequestDTO refreshTokenRequestDTO)
        {
            // Send a POST request to the API endpoint with the provided DTO and token
            return SendAsync<T>(new ApiRequest
            {
                ApiType = SD.ApiType.POST,
                Data = refreshTokenRequestDTO,
                Url = APIEndpoint + "/refresh-token",
            }, withBearer: false);
        }

        // Implement the RegisterAsync method to handle user registration requests
        public Task<T?> RegisterAsync<T>(RegistrationRequestDTO registrationRequestDTO)
        {
            // Send a POST request to the API endpoint with the provided DTO and token
            return SendAsync<T>(new ApiRequest
            {
                ApiType = SD.ApiType.POST,
                Data = registrationRequestDTO,
                Url = APIEndpoint+"/register",
            }, withBearer: false); // Set withBearer to false since the user is not authenticated yet
        }
    }
}
