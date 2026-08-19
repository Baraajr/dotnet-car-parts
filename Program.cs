using System.Security.Claims;
using System.Text;
using CarParts.Api.Data;
using CarParts.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret =
    builder.Configuration["JWT:Secret"]
    ?? throw new InvalidOperationException("JWT secret is missing.");

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // First use Authorization: Bearer <token>
                if (string.IsNullOrEmpty(context.Token))
                {
                    // Otherwise use JWT cookie
                    context.Token = context.Request.Cookies["JWT"];
                }

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(userId))
                {
                    context.Fail("User ID is missing from token.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                // check is user exists
                var user = await db.Users.FindAsync(int.Parse(userId));

                if (user == null)
                {
                    context.Fail("User no longer exists.");
                    return;
                }

                if (!user.Active)
                {
                    context.Fail("User is inactive.");
                    return;
                }

                // Add current DB role to the authenticated user
                var identity = context.Principal!.Identity as ClaimsIdentity;

                // update user role from db incase user Role was chnaged
                identity?.AddClaim(new Claim(ClaimTypes.Role, user.Role.ToString()));

                context.HttpContext.Items["User"] = user;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"JWT authentication failed: {context.Exception.Message}");

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

builder.WebHost.UseWebRoot("wwwroot");

if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseInMemoryDatabase("CarPartsTestDb")
    );
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
    );
}

builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<BrandService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddControllers();

var app = builder.Build();

// Development only
if (!app.Environment.IsEnvironment("Testing"))
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.EnsureCreated();
    }
}

app.UseStaticFiles();

app.MapGet(
    "/health",
    () =>
    {
        return Results.Ok(new { status = "ok" });
    }
);

app.MapControllers();

app.Run();

public partial class Program { }
