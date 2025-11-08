using ElectroPi.Api;
using ElectroPi.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var conn = builder.Configuration.GetConnectionString("DefaultConnection") 
           ?? builder.Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection") 
           ?? "Host=localhost;Database=electropi;Username=ep_user;Password=ep_pass";

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(conn));

// JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? Environment.GetEnvironmentVariable("Jwt__Key") ?? "ChangeThisSecretInProd";
var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidateIssuerSigningKey = true
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

// Minimal auth endpoints
app.MapPost("/auth/register", async (UserRegisterDto dto, IUserService users) =>
{
    var user = await users.RegisterAsync(dto.Email, dto.Password, dto.Name);
    return Results.Ok(new { user.Id, user.Email, user.Name });
});

app.MapPost("/auth/login", async (UserLoginDto dto, IUserService users) =>
{
    var token = await users.LoginAsync(dto.Email, dto.Password);
    if (token is null) return Results.Unauthorized();
    return Results.Ok(new { token });
});

// Reports (protected)
app.MapGet("/reports/overview", async (AppDbContext db) =>
{
    var tot = await db.DailyStats
        .GroupBy(s => true)
        .Select(g => new {
            TotalUsers = g.Sum(x => x.TotalUsers),
            TotalSessions = g.Sum(x => x.TotalSessions),
            TotalViews = g.Sum(x => x.TotalViews),
            AvgPerformance = g.Average(x => x.AvgPerformance)
        })
        .FirstOrDefaultAsync();
    return Results.Ok(tot ?? new { TotalUsers=0, TotalSessions=0, TotalViews=0, AvgPerformance=0.0 });
}).RequireAuthorization();

app.MapGet("/reports/pages", async (AppDbContext db) =>
{
    var perPage = await db.RawData
        .GroupBy(r => r.Page)
        .Select(g => new {
            Page = g.Key,
            TotalUsers = g.Sum(x => x.Users),
            TotalSessions = g.Sum(x => x.Sessions),
            TotalViews = g.Sum(x => x.Views),
            AvgPerformance = g.Average(x => x.PerformanceScore)
        })
        .ToListAsync();
    return Results.Ok(perPage);
}).RequireAuthorization();

app.Run();

namespace ElectroPi.Api
{
    public partial class Program { }
}

// DTOs and services
public record UserRegisterDto(string Email, string Password, string Name);
public record UserLoginDto(string Email, string Password);
