using Microsoft.AspNetCore.Authentication.Cookies;
using RoyalCottage_DTO;
using RoyalCottage_Web;
using RoyalCottage_Web.Services;
using RoyalCottage_Web.Services.IServices;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register the IHttpClientFactory service to create HttpClient instances for making HTTP requests
builder.Services.AddHttpContextAccessor();

// Register the BaseService with the dependency injection container
builder.Services.AddDistributedMemoryCache();

// Register the IHttpContextAccessor service to access the current HTTP context
builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromMinutes(60);
    option.Cookie.HttpOnly = true;
    option.Cookie.IsEssential = true;
});

// Register AutoMapper with the specified mappings
builder.Services.AddAutoMapper(o =>
{
    // Create Cottage mappings
    o.CreateMap<CottageDTO, CottageCreateDTO>()
        .ForMember(dest => dest.Image, opt => opt.Ignore())
        .ForMember(dest => dest.Images, opt => opt.Ignore());

    o.CreateMap<CottageCreateDTO, CottageDTO>()
        .ForMember(dest => dest.Images, opt => opt.Ignore());

    // Edit Cottage mappings
    o.CreateMap<CottageDTO, CottageUpdateDTO>()
        .ForMember(dest => dest.Image, opt => opt.Ignore())
        .ForMember(dest => dest.Images, opt => opt.Ignore())
        .ForMember(dest => dest.ExistingImages,opt => opt.MapFrom(src => src.Images))
        .ForMember(dest => dest.ImageIdsToDelete, opt => opt.Ignore())
        .ForMember(dest => dest.PrimaryImageId,opt => opt.MapFrom(src =>
                src.Images
                    .Where(image => image.IsPrimary)
                    .Select(image => (int?)image.Id)
                    .FirstOrDefault()))
        .ForMember(dest => dest.PrimaryImageIndex, opt => opt.Ignore())
        .ForMember(dest => dest.AmenitiesJson,opt => opt.MapFrom(src =>
                JsonSerializer.Serialize(
                    src.Amenities ?? new List<CottageAmenitiesDTO>(),
                    new JsonSerializerOptions
                    {
                        PropertyNamingPolicy =
                            JsonNamingPolicy.CamelCase
                    })));
});

// Register the IHttpContextAccessor service to access the current HTTP context
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true; // Set the HttpOnly flag for the authentication cookie to enhance security
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60); // Set the expiration time for the authentication cookie to 60 minutes
        options.SlidingExpiration = true; // Enable sliding expiration, which extends the expiration time if the user is active
        options.LoginPath = "/auth/login"; // Set the login path for unauthenticated users to redirect to the login page
        options.AccessDeniedPath = "/auth/accessdenied"; // Set the access denied path for users without sufficient permissions to redirect to the access denied page
    });

// Retrieve the CottageAPI URL from the configuration settings and assign it to the static property SD.APIBaseUrl
var cottageAPIUrl = builder.Configuration["ServiceUrl:CottageAPI"]
    ?? throw new InvalidOperationException("Configuration value 'ServiceUrl:CottageAPI' is missing.");

SD.APIBaseUrl = cottageAPIUrl;

//OLD// Retrieve the CottageAPI URL from the configuration settings and assign it to the static property SD.APIBaseUrl
//SD.APIBaseUrl = builder.Configuration.GetValue<string>("ServiceUrl:CottageAPI");

// Register the CottageService with the dependency injection container
builder.Services.AddHttpClient("RoyalCottageAPI", client =>
{
    // Set the base address for the HttpClient to the API URL
    client.BaseAddress = new Uri(cottageAPIUrl);

    // Add the "Accept" header to indicate that the client expects JSON responses
    client.DefaultRequestHeaders.Add("Accept", "application/json");

});


builder.Services.AddScoped<ITokenProvider, TokenProvider>();

// Register the ICottageService interface with its implementation CottageService
builder.Services.AddScoped<ICottageService, CottageService>();

// Register the IAuthService interface with its implementation AuthService
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Enable HTTPS redirection to redirect HTTP requests to HTTPS
app.UseHttpsRedirection();

// Enable static file middleware to serve static files (e.g., CSS, JavaScript, images) from the wwwroot folder
app.UseRouting();

// Enable session middleware to manage user sessions and store session data
app.UseSession();

// Enable authentication middleware to handle user authentication and manage authentication cookies
app.UseAuthentication();

// Enable authorization middleware to enforce access control based on user roles and permissions
app.UseAuthorization();

// Enable static file middleware to serve static files (e.g., CSS, JavaScript, images) from the wwwroot folder
app.MapStaticAssets();

// Configure the default route for the application, specifying the controller, action, and optional id parameter
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
