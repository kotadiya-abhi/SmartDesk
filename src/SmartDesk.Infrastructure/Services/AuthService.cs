using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Entities;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // Public sign-up only ever creates a normal user
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var user = await AddUserAsync(
            request.FirstName, request.LastName, request.Email, request.Password, Roles.User);

        return BuildAuthResponse(user);
    }

    public async Task<Guid> CreateAgentAsync(CreateAgentRequest request)
    {
        var agent = await AddUserAsync(
            request.FirstName, request.LastName, request.Email, request.Password, Roles.Agent);

        return agent.Id;
    }

    // Creates the first admin on an empty database; does nothing once any admin exists
    public async Task EnsureAdminAsync(string email, string password)
    {
        if (await _db.Users.AnyAsync(u => u.Role == Roles.Admin))
            return;

        await AddUserAsync("Admin", "SmartDesk", email, password, Roles.Admin);
    }

    private async Task<User> AddUserAsync(
        string firstName, string lastName, string email, string password, string role)
    {
        // Check if email already exists
        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw new Exception("Email already registered.");

        // Create user with hashed password
        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return user;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        // Find user by email
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email)
            ?? throw new Exception("Invalid email or password.");

        // Verify password
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new Exception("Invalid email or password.");

        if (!user.IsActive)
            throw new Exception("Your account has been deactivated.");

        return BuildAuthResponse(user);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var token = GenerateJwtToken(user);
        return new AuthResponse
        {
            Token = token,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            ExpiresAt = DateTime.UtcNow.AddMinutes(
                double.Parse(_config["Jwt:ExpiryInMinutes"]!))
        };
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(ClaimTypes.Name, user.FullName)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                double.Parse(_config["Jwt:ExpiryInMinutes"]!)),
            signingCredentials: new SigningCredentials(
                key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
