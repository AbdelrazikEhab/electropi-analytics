using ElectroPi.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

public interface IUserService
{
    Task<User> RegisterAsync(string email, string password, string? name);
    Task<string?> LoginAsync(string email, string password);
}

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;
    public UserService(AppDbContext db, IConfiguration cfg) { _db = db; _cfg = cfg; }

    public async Task<User> RegisterAsync(string email, string password, string? name)
    {
        var exists = await _db.Users.AnyAsync(u => u.Email == email);
        if (exists) throw new Exception("Email exists");
        var user = new User { Email = email, PasswordHash = Hash(password), Name = name };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<string?> LoginAsync(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == Hash(password));
        if (user == null) return null;
        var key = Encoding.UTF8.GetBytes(_cfg["Jwt:Key"] ?? Environment.GetEnvironmentVariable("Jwt__Key") ?? "ChangeThisSecretInProd");
        var token = new JwtSecurityToken(
            claims: new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email) },
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string Hash(string input)
    {
        using var sha = SHA256.Create();
        var b = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(b);
    }
}
