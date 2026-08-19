using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CarParts.Api.Data;
using CarParts.Api.Models;
using CarParts.Api.Tests.infraStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarParts.Api.Tests.Integration;

public class AuthControllerTests : IntegrationTestBase
{
    public AuthControllerTests(TestWebApplicationFactory factory)
        : base(factory) { }

    // ============================================================
    // SIGNUP
    // ============================================================

    [Fact]
    public async Task Signup_WithValidData_ShouldReturn200AndCreateUser()
    {
        var request = new
        {
            Name = "Ahmed",
            Email = $"ahmed-{Guid.NewGuid()}@test.com",
            Password = "Password123!",
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("success", body);
        Assert.Contains("Ahmed", body);
        Assert.Contains(request.Email, body);

        var user = await FindUser(request.Email);

        Assert.NotNull(user);
        Assert.Equal("Ahmed", user!.Name);
        Assert.Equal(request.Email.ToLower(), user.Email);
        Assert.Equal(UserRole.User, user.Role);
        Assert.True(user.Active);

        await DeleteUser(user.Id);
    }

    [Fact]
    public async Task Signup_WhenEmailAlreadyExists_ShouldReturn409()
    {
        var email = $"existing-{Guid.NewGuid()}@test.com";

        var user = await SeedUser(name: "Existing User", email: email);

        var request = new
        {
            Name = "Another User",
            Email = email,
            Password = "Password123!",
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Email is already registered", body);

        await DeleteUser(user.Id);
    }

    // ============================================================
    // LOGIN
    // ============================================================

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturn200AndToken()
    {
        var email = $"login-{Guid.NewGuid()}@test.com";
        var password = "Password123!";

        var user = await SeedUser(name: "Login User", email: email, password: password);

        var request = new { Email = email, Password = password };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("success", body);
        Assert.Contains("Login User", body);
        Assert.Contains("token", body);

        await DeleteUser(user.Id);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturn401()
    {
        var email = $"wrong-password-{Guid.NewGuid()}@test.com";

        var user = await SeedUser(
            name: "Login User",
            email: email,
            password: "CorrectPassword123!"
        );

        var request = new { Email = email, Password = "WrongPassword123!" };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        await DeleteUser(user.Id);
    }

    [Fact]
    public async Task Login_WhenUserDoesNotExist_ShouldReturn401()
    {
        var request = new
        {
            Email = $"not-found-{Guid.NewGuid()}@test.com",
            Password = "Password123!",
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WhenUserIsInactive_ShouldReturn401()
    {
        var email = $"inactive-{Guid.NewGuid()}@test.com";
        var password = "Password123!";

        var user = await SeedUser(
            name: "Inactive User",
            email: email,
            password: password,
            active: false
        );

        var request = new { Email = email, Password = password };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        await DeleteUser(user.Id);
    }

    // ============================================================
    // ME
    // ============================================================

    [Fact]
    public async Task GetMe_WhenAnonymous_ShouldReturn401()
    {
        var response = await _client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_AfterLogin_ShouldReturnCurrentUser()
    {
        var email = $"me-{Guid.NewGuid()}@test.com";
        var password = "Password123!";

        var user = await SeedUser(name: "Me User", email: email, password: password);

        var loginRequest = new { Email = email, Password = password };

        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginBody = await loginResponse.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(loginBody);

        var token = json.RootElement.GetProperty("token").GetString();

        Assert.False(string.IsNullOrEmpty(token));

        // Use the returned JWT explicitly.
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Me User", body);
        Assert.Contains(email, body);

        await DeleteUser(user.Id);
    }

    // ============================================================
    // LOGOUT
    // ============================================================

    [Fact]
    public async Task Logout_ShouldReturn200()
    {
        var response = await _client.PostAsync("/api/v1/auth/logout", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Logged out successfully", body);
    }

    // ============================================================
    // FORGOT PASSWORD
    // ============================================================

    [Fact]
    public async Task ForgotPassword_WhenEmailDoesNotExist_ShouldReturn400()
    {
        var request = new { Email = $"not-found-{Guid.NewGuid()}@test.com" };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Incorrect email", body);
    }

    // ============================================================
    // VERIFY RESET CODE
    // ============================================================

    [Fact]
    public async Task VerifyResetCode_WhenUserDoesNotExist_ShouldReturn400()
    {
        var request = new { Email = $"not-found-{Guid.NewGuid()}@test.com", ResetCode = "123456" };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/verify-reset-code", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Reset code invalid or expired", body);
    }

    [Fact]
    public async Task VerifyResetCode_WhenCodeIsInvalid_ShouldReturn400()
    {
        var email = $"verify-{Guid.NewGuid()}@test.com";

        var user = await SeedUser(name: "Verify User", email: email);

        var request = new { Email = email, ResetCode = "123456" };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/verify-reset-code", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Reset code invalid or expired", body);

        await DeleteUser(user.Id);
    }

    // ============================================================
    // RESET PASSWORD
    // ============================================================

    [Fact]
    public async Task ResetPassword_WhenCodeWasNotVerified_ShouldReturn400()
    {
        var email = $"reset-{Guid.NewGuid()}@test.com";

        var user = await SeedUser(name: "Reset User", email: email);

        var request = new
        {
            Email = email,
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!",
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/reset-password", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Please verify your reset code first", body);

        await DeleteUser(user.Id);
    }

    [Fact]
    public async Task ResetPassword_WhenPasswordsDoNotMatch_ShouldReturn400()
    {
        var email = $"reset-mismatch-{Guid.NewGuid()}@test.com";

        var user = await SeedUser(name: "Reset User", email: email);

        var request = new
        {
            Email = email,
            NewPassword = "NewPassword123!",
            ConfirmPassword = "DifferentPassword123!",
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/reset-password", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Passwords do not match", body);

        await DeleteUser(user.Id);
    }

    // ============================================================
    // HELPERS
    // ============================================================

    private async Task<User?> FindUser(string email)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context
            .Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email.ToLower());
    }

    private async Task DeleteUser(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await context.Users.FindAsync(id);

        if (user != null)
        {
            context.Users.Remove(user);
            await context.SaveChangesAsync();
        }
    }
}
