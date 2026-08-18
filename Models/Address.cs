using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.Models;

public class Address
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Alias { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Details { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    // Foreign key
    public int UserId { get; set; }

    // Navigation property
    public User User { get; set; } = null!;
}
