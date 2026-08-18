using System.Security.Claims;
using CarParts.Api.DTOs.User;
using CarParts.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarParts.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    // POST /api/v1/auth/signup
    [HttpPost("signup")]
    public async Task<IActionResult> Signup(SignupDto dto)
    {
        var existingUser = await _authService.FindByEmailAsync(dto.Email);

        if (existingUser != null)
        {
            return Conflict(new { status = "fail", message = "Email is already registered" });
        }

        var user = await _authService.SignupAsync(dto);

        var token = _authService.CreateToken(user);

        SetJwtCookie(token);

        return Ok(
            new
            {
                status = "success",
                token,
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                },
            }
        );
    }

    // POST /api/v1/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var user = await _authService.LoginAsync(dto);

        if (user == null)
        {
            return Unauthorized(new { status = "fail", message = "Incorrect email or password" });
        }

        var token = _authService.CreateToken(user);

        SetJwtCookie(token);

        return Ok(
            new
            {
                status = "success",
                token,
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.ProfileImg,
                    user.Role,
                },
            }
        );
    }

    // POST /api/v1/auth/logout
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("JWT");

        return Ok(new { status = "success", message = "Logged out successfully" });
    }

    // GET /api/v1/auth/me
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(new { status = "fail", message = "Invalid user identity." });
        }

        var user = await _authService.GetUserByIdAsync(userId);

        if (user == null)
        {
            return Unauthorized(
                new
                {
                    status = "fail",
                    message = "User associated with this token no longer exists.",
                }
            );
        }

        return Ok(
            new
            {
                status = "success",
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.ProfileImg,
                    user.Role,
                },
            }
        );
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        try
        {
            await _authService.SendPasswordResetCodeAsync(dto.Email);

            return Ok(new { status = "success", message = "Reset code sent to your email!" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "fail", message = ex.Message });
        }
    }

    [HttpPost("verify-reset-code")]
    public async Task<IActionResult> VerifyResetCode(VerifyResetCodeDto dto)
    {
        try
        {
            await _authService.VerifyPasswordResetCodeAsync(dto.Email, dto.ResetCode);

            return Ok(
                new { status = "success", message = "Password reset code verified successfully" }
            );
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "fail", message = ex.Message });
        }
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
    {
        try
        {
            var user = await _authService.ResetPasswordAsync(
                dto.Email,
                dto.NewPassword,
                dto.ConfirmPassword
            );

            // Automatically login after reset
            var token = _authService.CreateToken(user);

            SetJwtCookie(token);

            return Ok(
                new
                {
                    status = "success",
                    message = "Password has been reset successfully",
                    token,
                    data = new
                    {
                        user.Id,
                        user.Name,
                        user.Email,
                        user.ProfileImg,
                        user.Role,
                    },
                }
            );
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "fail", message = ex.Message });
        }
    }

    private void SetJwtCookie(string token)
    {
        Response.Cookies.Append(
            "JWT",
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.None,
                Expires = DateTime.UtcNow.AddDays(30),
            }
        );
    }
}
