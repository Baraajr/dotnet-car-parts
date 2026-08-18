using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace CarParts.Api.Models;

public class User
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? ProfileImg { get; set; }

    [Required]
    public string Password { get; set; } = string.Empty;

    public DateTime? PasswordChangedAt { get; set; }

    public string? PasswordResetCode { get; set; }

    public DateTime? PasswordResetExpires { get; set; }

    public bool PasswordResetVerified { get; set; }

    public UserRole Role { get; set; } = UserRole.User;

    public bool Active { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Wishlist
    public ICollection<Product> Wishlist { get; set; } = new List<Product>();

    // Addresses
    public ICollection<Address> Addresses { get; set; } = new List<Address>();

    // Check if password is correct
    public bool CorrectPassword(string candidatePassword)
    {
        if (string.IsNullOrEmpty(candidatePassword))
            throw new ArgumentException("Password cannot be empty.");

        return BCrypt.Net.BCrypt.Verify(candidatePassword, Password);
    }

    // Check if password was changed after JWT was issued
    public bool ChangedPasswordAfter(long jwtTimestamp)
    {
        if (PasswordChangedAt == null)
            return false;

        var changedTimestamp = new DateTimeOffset(PasswordChangedAt.Value).ToUnixTimeSeconds();

        return jwtTimestamp < changedTimestamp;
    }

    // Generate password reset code
    public string CreatePasswordResetCode()
    {
        var resetCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        using var sha256 = SHA256.Create();

        var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(resetCode));

        PasswordResetCode = Convert.ToHexString(hash).ToLower();

        PasswordResetExpires = DateTime.UtcNow.AddMinutes(10);

        PasswordResetVerified = false;

        return resetCode;
    }
}

public enum UserRole
{
    User,
    Manager,
    Admin,
}
