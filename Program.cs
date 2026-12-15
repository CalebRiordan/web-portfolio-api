using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PanChatApi.Services;
using Supabase;
using WebPortfolioApi.data;
using WebPortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Container Services
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// builder
//     .Services.AddAuthentication("AdminCookie")
//     .AddCookie(
//         "AdminCookie",
//         options =>
//         {
//             options.Cookie.HttpOnly = true;
//             options.Cookie.SameSite = SameSiteMode.None;
//             options.ExpireTimeSpan = TimeSpan.FromDays(3);
//             options.Events.OnRedirectToLogin = ctx => // return 401 instead of redirect
//             {
//                 ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
//                 return Task.CompletedTask;
//             };
//         }
//     );

// JWT Auth
var jwtKey =
    builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key not configured");

builder
    .Services.AddAuthentication("Bearer")
    .AddJwtBearer(
        "Bearer",
        options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero,
            };
        }
    );
builder.Services.AddAuthorization();

// Controllers
builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    );

// Configure Database Context
builder.Services.AddDbContext<WebfolioDbContext>(options =>
{
    string connectionString =
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new ApplicationException("Connection string is null.");
    options.UseNpgsql(connectionString);
});

builder.Services.AddSingleton(provider =>
{
    var client = new Client(
        builder.Configuration["Supabase:Url"]!,
        builder.Configuration["Supabase:Key"]!,
        new SupabaseOptions { AutoConnectRealtime = false }
    );
    client.InitializeAsync().Wait();
    return client;
});

builder.Services.AddScoped(typeof(IFileStorageService<>), typeof(SupabaseStorageService<>));

builder.Services.AddLogging(builder =>
{
    builder.AddConsole();
});

var allowedOrigin = builder.Configuration["CORS:AllowedOrigins"]!;
Console.WriteLine(allowedOrigin);
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowAngularOrigin",
        policy =>
            policy.WithOrigins(allowedOrigin).AllowAnyMethod().AllowAnyHeader().AllowCredentials()
    );
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors("AllowAngularOrigin");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
