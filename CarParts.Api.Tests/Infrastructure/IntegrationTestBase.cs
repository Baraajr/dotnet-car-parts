using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using CarParts.Api.Data;
using CarParts.Api.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CarParts.Api.Tests.infraStructure;

public abstract class IntegrationTestBase : IClassFixture<TestWebApplicationFactory>
{
    protected readonly HttpClient _client;
    protected readonly TestWebApplicationFactory _factory;

    protected IntegrationTestBase(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    protected string CreateTestToken(User user)
    {
        var secret =
            _factory.Services.GetRequiredService<IConfiguration>()["JWT:Secret"]
            ?? throw new InvalidOperationException("JWT secret is not configured.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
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

    // Anonymous request
    protected async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        HttpContent? content = null
    )
    {
        using var request = new HttpRequestMessage(method, url);

        if (content != null)
            request.Content = content;

        return await _client.SendAsync(request);
    }

    // Authenticated request
    protected async Task<HttpResponseMessage> SendAsUser(
        User user,
        HttpMethod method,
        string url,
        HttpContent? content = null
    )
    {
        return await SendAsRole(user, method, url, content);
    }

    protected async Task<HttpResponseMessage> SendAsAdmin(
        User user,
        HttpMethod method,
        string url,
        HttpContent? content = null
    )
    {
        return await SendAsRole(user, method, url, content);
    }

    private async Task<HttpResponseMessage> SendAsRole(
        User user,
        HttpMethod method,
        string url,
        HttpContent? content
    )
    {
        var token = CreateTestToken(user);

        using var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (content != null)
            request.Content = content;

        return await _client.SendAsync(request);
    }

    protected async Task<User> SeedUser(
        string? name = null,
        string? email = null,
        UserRole role = UserRole.User,
        string password = "Password123!",
        bool active = true
    )
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var random = Guid.NewGuid().ToString("N")[..8];

        var user = new User
        {
            Name = name ?? $"Test User {random}",
            Email = email?.ToLower() ?? $"test-{random}@example.com",
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            Active = active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        context.Users.Add(user);

        await context.SaveChangesAsync();

        return user;
    }
}
