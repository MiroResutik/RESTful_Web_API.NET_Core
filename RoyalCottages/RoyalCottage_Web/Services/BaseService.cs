using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Connections;
using RoyalCottage_DTO;
using RoyalCottage_Web.Models;
using RoyalCottage_Web.Services.IServices;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RoyalCottage_Web.Services
{
    public class BaseService : IBaseService
    {
        // Constructors
        // HttpClientFactory is used to create HttpClient instances for making HTTP requests
        public IHttpClientFactory _httpClient {  get; set; }

        // IHttpContextAccessor is used to access the current HTTP context, which allows retrieving information about the current request and session
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Session key for refresh lock - prevents concurrent refresh requests
        private const string RefreshTokenKey = "_RefreshToken";

        // ITokenProvider is used to manage access and refresh tokens in the session
        private readonly ITokenProvider _tokenProvider;

        // Optional - JsonSerializerOptions is used to configure the behavior of the JSON serializer and de-serializer
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        // Response model for API responses
        public ApiResponse<object> ResponseModel { get; set; }

        // Constructor to initialize the BaseService with dependencies
        public BaseService(IHttpClientFactory httpClient, 
            ITokenProvider tokenProvider,
            IHttpContextAccessor httpContextAccessor) 
        {
            this.ResponseModel = new();
            _httpClient = httpClient;
            _tokenProvider = tokenProvider;
            _httpContextAccessor = httpContextAccessor;
        }

        // IsRefreshingToken is a private property that checks if a token refresh operation is currently in progress
        private bool IsRefreshingToken
        {
            get => _httpContextAccessor.HttpContext?.Session.GetString(RefreshTokenKey) == "true"; // Check if the session contains the refresh lock key and its value is "true"
            set
            {
                // Set or remove the refresh lock key in the session based on the value of IsRefreshingToken
                if (value) 
                {
                    _httpContextAccessor.HttpContext?.Session.SetString(RefreshTokenKey,"true"); // Set the refresh lock key in the session to "true" to indicate that a token refresh operation is in progress
                }
                else
                {
                    _httpContextAccessor.HttpContext?.Session.Remove(RefreshTokenKey); // Remove the refresh lock key from the session to indicate that the token refresh operation has completed
                }
                
            }

        }
        // SendAsync is a generic method that sends an HTTP request to the specified API endpoint and returns the response as an object of type T
        public async Task<T?> SendAsync<T>(ApiRequest apiRequest, bool withBearer=true)
        {
            try
            {
                // Create an HttpClient instance using the IHttpClientFactory
                var client = _httpClient.CreateClient("RoyalCottageAPI");

                // Create an HttpRequestMessage based on the ApiRequest and whether to include the Bearer token
                var message = CreateRequestMessage(apiRequest, withBearer);

                // Send the HTTP request and get the response
                var apiResponse = await client.SendAsync(message);

                // If the response status code is 401 Unauthorized and withBearer is true, attempt to refresh the access token
                if (apiResponse.StatusCode == HttpStatusCode.Unauthorized&&withBearer && !IsRefreshingToken)
                {
                    Console.WriteLine("Received 401 Unauthorized - attempting token refresh");

                    // Call the RefreshAccessTokenAsync method to refresh the access token
                    var refreshedToken = await RefreshAccessTokenAsync();

                    // If the token refresh was successful, re-try the original request with the new access token
                    if (refreshedToken)
                    {
                        // re-try request
                        // Create a new HttpRequestMessage based on the original ApiRequest and include the new Bearer token
                        var retryMessage = CreateRequestMessage(apiRequest, withBearer);

                        // Send the HTTP request and get the response
                        apiResponse = await client.SendAsync(retryMessage);
                    }
                    else
                    {
                        // If the token refresh failed, clear the tokens in the session,
                        // sign out the user, and redirect to the login page
                        _tokenProvider.ClearToken();

                        // Sign out the user from the cookie authentication scheme
                        await _httpContextAccessor.HttpContext!.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                        // Redirect the user to the login page
                        _httpContextAccessor.HttpContext?.Response.Redirect("/auth/login");

                        // Return default value of type T to indicate that the request could not be completed due to failed token refresh
                        return default;
                    }
                }

                // Read the response content as JSON and deserialize it into an object of type T
                return await apiResponse.Content.ReadFromJsonAsync<T>(JsonOptions);
            }
            catch (Exception ex)
            {

                Console.WriteLine($"Unexpected Error: {ex.Message}");
                return default;
            }
        }

        // it will call the refresh token, retrieved the token and save it in the sessions
        //extra layer of security
        // RefreshAccessTokenAsync is a private method that attempts to refresh the access token using the refresh token
        private async Task<bool> RefreshAccessTokenAsync()
        {
            try
            {
                // If a token refresh operation is already in progress, wait for it to complete and check if the access token is available
                if (IsRefreshingToken)
                {
                    await Task.Delay(1000);

                    // Check if the access token is available after waiting for the refresh operation to complete
                    var accessToken = _tokenProvider.GetAccessToken();

                    // If the access token is not null, return true indicating that the token refresh was successful
                    if (accessToken != null)
                    {
                        return true;
                    }
                    return false;
                }

                // Set the IsRefreshingToken flag to true to indicate that a token refresh operation is in progress
                IsRefreshingToken = true;

                // Retrieve the refresh token from the session using the ITokenProvider
                var refreshToken = _tokenProvider.GetRefreshToken();

                // If the refresh token is null or empty, return false indicating that the token refresh failed
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return false;
                }

                // Create an HttpClient instance using the IHttpClientFactory
                var client = _httpClient.CreateClient("RoyalCottageAPI");

                // Create a RefreshTokenRequestDTO object containing the refresh token
                var refreshRequest = new RefreshTokenRequestDTO
                {
                    RefreshToken = refreshToken
                };

                // Create an ApiRequest object for the refresh token API endpoint
                var apiRequest = new ApiRequest
                {
                    ApiType = SD.ApiType.POST,
                    Data = refreshRequest,
                    Url = "/api/auth/refresh-token",
                };

                // Create an HttpRequestMessage based on the ApiRequest without including the Bearer token
                var message = CreateRequestMessage(apiRequest, withBearer: false);

                // Send the HTTP request to the refresh token endpoint and get the response
                var response = await client.SendAsync(message);

                // If the response status code indicates success, read the response content as JSON and deserialize it into an ApiResponse<TokenDTO> object
                if (response.IsSuccessStatusCode)
                {
                    // Read the response content as JSON and deserialize it into an ApiResponse<TokenDTO> object
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<TokenDTO>>();

                    // If the result is not null, the success flag is true, and both access and refresh tokens are present, update the tokens in the session
                    if (result?.Success == true && result.Data != null && 
                        !string.IsNullOrEmpty(result.Data.AccessToken)
                        && !string.IsNullOrEmpty(result.Data.RefreshToken))
                    {
                        // previous tokens are not valid - update tokens
                        // Set the new access and refresh tokens in the session using the ITokenProvider
                        _tokenProvider.SetToken(result.Data.AccessToken, result.Data.RefreshToken);
                        return true;
                    }
                }
                // If the response status code is not successful or the result is null, clear the tokens in the session and return false
                _tokenProvider.ClearToken();
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Token refresh error: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                _tokenProvider.ClearToken();
                return false;
            }
            finally
            {
                // Reset the IsRefreshingToken flag to false to indicate that the token refresh operation has completed
                IsRefreshingToken = false; 
            }
        }

        // CreateRequestMessage is a private method that creates an HttpRequestMessage based on the specified ApiRequest and whether to include the Bearer token
        private HttpRequestMessage CreateRequestMessage(ApiRequest apiRequest, bool withBearer)
        {
            if (string.IsNullOrWhiteSpace(apiRequest.Url))
            {
                throw new ArgumentException("The API request URL must be provided.", nameof(apiRequest.Url));
            }

            // Create an HttpRequestMessage with the specified URL and HTTP method based on the ApiType
            var message = new HttpRequestMessage
            {
                // RequestUri is set to the API request URL
                RequestUri = new Uri(apiRequest.Url, uriKind: UriKind.Relative),
                Method = GetHttpMethod(apiRequest.ApiType)
            };

            // Retrieve the Bearer token from the session and add it to the Authorization header if it exists
            var token = _tokenProvider.GetAccessToken();

            // If withBearer is true and the token is not null or empty, set the Authorization header with the Bearer token
            if (withBearer && !string.IsNullOrEmpty(token))
            {
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            // If the ApiRequest contains data, set the request content based on its type (MultipartFormDataContent or JSON)
            if (apiRequest.Data != null)
            {
                // Check if the data is of type MultipartFormDataContent and set it as the request content
                if (apiRequest.Data is MultipartFormDataContent multipartFormDataContent)
                {
                    message.Content = multipartFormDataContent;
                }
                else
                {
                    message.Content = JsonContent.Create(apiRequest.Data, options: JsonOptions);
                }
            }
            return message;
        }
        // GetHttpMethod is a private static method that returns the appropriate HttpMethod based on the specified ApiType
        private static HttpMethod GetHttpMethod(SD.ApiType apiType)
        {
            // Use a switch expression to determine the HttpMethod based on the ApiType
            return apiType switch
            {
                SD.ApiType.POST => HttpMethod.Post,
                SD.ApiType.PUT => HttpMethod.Put,
                SD.ApiType.DELETE => HttpMethod.Delete,
                _ => HttpMethod.Get, // Set GET as Default method
            };
        }
    }
}
