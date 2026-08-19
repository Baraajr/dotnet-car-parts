using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CarParts.Api.Data;
using CarParts.Api.DTOs.User;
using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CarParts.Api.Services;

public class AuthService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly EmailService _emailService;

    public AuthService(
        AppDbContext context,
        IConfiguration configuration,
        EmailService emailService
    )
    {
        _context = context;
        _configuration = configuration;
        _emailService = emailService;
    }

    public async Task<User?> FindByEmailAsync(string email)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email.ToLower());
    }

    public async Task<User> SignupAsync(SignupDto dto)
    {
        var user = new User
        {
            Name = dto.Name,
            Slug = dto.Name.Replace(' ', '-'),
            Email = dto.Email.ToLower(),
            Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = UserRole.User,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return user;
    }

    public async Task<User?> LoginAsync(LoginDto dto)
    {
        var user = await FindByEmailAsync(dto.Email);

        if (user == null || !user.Active)
            return null;

        if (!user.CorrectPassword(dto.Password))
            return null;

        return user;
    }

    public async Task SendPasswordResetCodeAsync(string email)
    {
        var user = await FindByEmailAsync(email);

        if (user == null)
            throw new InvalidOperationException("Incorrect email");

        // Generate 6-digit code
        var resetCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        // Store hashed code in database
        user.PasswordResetCode = BCrypt.Net.BCrypt.HashPassword(resetCode);

        user.PasswordResetExpires = DateTime.UtcNow.AddMinutes(10);

        user.PasswordResetVerified = false;

        await _context.SaveChangesAsync();

        var textMessage = $"""
            Hi {user.Name},

            We received a request to reset the password on your CarParts account.

            Use this code to verify it's you:

            {resetCode}

            This code is valid for 10 minutes.
            """;

        var htmlMessage = $"""
            <div style="font-family: Arial, sans-serif; background-color: #f9f9f9; padding: 20px;">
                <div style="
                    max-width: 600px;
                    margin: auto;
                    background: #fff;
                    padding: 30px;
                    border-radius: 8px;
                    box-shadow: 0 0 10px rgba(0,0,0,0.05);
                ">
                    <h2 style="color: #333;">
                        Hi {user.Name},
                    </h2>

                    <p style="font-size: 16px; color: #555;">
                        We received a request to reset the password on your CarParts account.
                    </p>

                    <p style="font-size: 16px; color: #555;">
                        Use the following code to verify it's you:
                    </p>

                    <div style="
                        font-size: 28px;
                        letter-spacing: 6px;
                        font-weight: bold;
                        margin: 20px 0;
                        color: #007bff;
                    ">
                        {resetCode}
                    </div>

                    <p style="font-size: 12px; color: #999;">
                        This code is valid for 10 minutes.
                    </p>
                </div>
            </div>
            """;

        try
        {
            await _emailService.SendEmailAsync(
                user.Email,
                "Password Reset Code (Valid for 10 min)",
                htmlMessage,
                textMessage
            );
        }
        catch (Exception ex)
        {
            user.PasswordResetCode = null;
            user.PasswordResetExpires = null;
            user.PasswordResetVerified = false;

            await _context.SaveChangesAsync();

            throw new InvalidOperationException(ex.Message);
        }
    }

    public async Task VerifyPasswordResetCodeAsync(string email, string resetCode)
    {
        var user = await FindByEmailAsync(email);

        if (
            user == null
            || user.PasswordResetCode == null
            || user.PasswordResetExpires == null
            || user.PasswordResetExpires <= DateTime.UtcNow
        )
        {
            throw new InvalidOperationException("Reset code invalid or expired");
        }

        var isValid = BCrypt.Net.BCrypt.Verify(resetCode, user.PasswordResetCode);

        if (!isValid)
        {
            throw new InvalidOperationException("Reset code invalid or expired");
        }

        user.PasswordResetVerified = true;

        await _context.SaveChangesAsync();
    }

    public async Task<User> ResetPasswordAsync(
        string email,
        string newPassword,
        string confirmPassword
    )
    {
        if (newPassword != confirmPassword)
            throw new InvalidOperationException("Passwords do not match");

        var user = await FindByEmailAsync(email);

        if (user == null)
            throw new InvalidOperationException("Incorrect email");

        if (!user.PasswordResetVerified)
            throw new InvalidOperationException("Please verify your reset code first");

        user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);

        user.PasswordResetCode = null;
        user.PasswordResetExpires = null;
        user.PasswordResetVerified = false;

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return user;
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
    }

    public string CreateToken(User user)
    {
        var secret = _configuration["JWT:Secret"];

        if (string.IsNullOrEmpty(secret))
            throw new InvalidOperationException("JWT secret is not configured.");

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(30),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
