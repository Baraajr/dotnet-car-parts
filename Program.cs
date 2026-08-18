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

                Console.WriteLine($"JWT received: {!string.IsNullOrEmpty(context.Token)}");

                return Task.CompletedTask;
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

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<BrandService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddControllers();

var app = builder.Build();

// Development only
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    db.Database.EnsureCreated();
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
