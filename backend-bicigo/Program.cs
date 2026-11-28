using backend_bicigo.Billing.Application.Internal.CommandServices;
using backend_bicigo.Billing.Application.Internal.QueryServices;
using backend_bicigo.Billing.Application.Services;
using backend_bicigo.Fleet.Application.Internal.CommandServices;
using backend_bicigo.Fleet.Application.Internal.QueryServices;
using backend_bicigo.Fleet.Application.Services;
using backend_bicigo.Fleet.Domain.Repositories;
using backend_bicigo.Fleet.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Iam.Application.Internal.CommandServices;
using backend_bicigo.Iam.Application.Internal.OutboundServices;
using backend_bicigo.Iam.Application.Internal.QueryServices;
using backend_bicigo.Iam.Application.Services;
using backend_bicigo.Iam.Domain.Repositories;
using backend_bicigo.Iam.Infrastructure.Hashing.BCrypt.Services;
using backend_bicigo.Iam.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Services;
using backend_bicigo.Maintenance.Application.Internal.CommandServices;
using backend_bicigo.Maintenance.Application.Internal.QueryServices;
using backend_bicigo.Maintenance.Application.Services;
using backend_bicigo.Maintenance.Domain.Repositories;
using backend_bicigo.Maintenance.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Configuration;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Seed;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Shared.Domain.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy( name: "AllowALLPolicy", 
        policy => policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// JWT (same scope as learning-center-platform, concentrated in Iam). Secret is never committed; set TokenSettings__Secret.
var tokenSettingsSection = builder.Configuration.GetSection("TokenSettings");
builder.Services.Configure<TokenSettings>(tokenSettingsSection);
var tokenSettings = tokenSettingsSection.Get<TokenSettings>()
    ?? throw new InvalidOperationException("TokenSettings section is required.");
var tokenSecret = tokenSettings.Secret;
if (string.IsNullOrWhiteSpace(tokenSecret))
    throw new InvalidOperationException("TokenSettings:Secret is required. Set TokenSettings__Secret outside source control.");
if (Encoding.UTF8.GetByteCount(tokenSecret) < 32)
    throw new InvalidOperationException("TokenSettings:Secret must be at least 32 bytes for HS256.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

// Database connection (MySQL, same as before)
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Database connection string is not set in the configuration.");
    options.UseMySQL(connectionString)
        .UseLoggerFactory(serviceProvider.GetRequiredService<ILoggerFactory>())
        .EnableDetailedErrors();
});

// Shared
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Iam
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<IHashingService, HashingService>();
builder.Services.AddScoped<ITokenService, TokenService>();

// Billing
builder.Services.AddScoped<IBillingCommandService, BillingCommandService>();
builder.Services.AddScoped<IBillingQueryService, BillingQueryService>();

// Fleet
builder.Services.AddScoped<IBicycleRepository, BicycleRepository>();
builder.Services.AddScoped<IFleetCommandService, FleetCommandService>();
builder.Services.AddScoped<IFleetQueryService, FleetQueryService>();

// Trip
builder.Services.AddScoped<backend_bicigo.Trip.Application.Services.ITripCommandService, backend_bicigo.Trip.Application.Internal.CommandServices.TripCommandService>();
builder.Services.AddScoped<backend_bicigo.Trip.Application.Services.ITripQueryService, backend_bicigo.Trip.Application.Internal.QueryServices.TripQueryService>();

// Maintenance
builder.Services.AddScoped<IMaintenanceReportRepository, MaintenanceReportRepository>();
builder.Services.AddScoped<IMaintenanceCommandService, MaintenanceCommandService>();
builder.Services.AddScoped<IMaintenanceQueryService, MaintenanceQueryService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Schema changes only through EF Core Migrations.
    db.Database.Migrate();

    // Seeding is separate from schema migrations.
    DatabaseSeeder.Seed(db, scope.ServiceProvider.GetRequiredService<IHashingService>());
}

// Schema is managed exclusively by EF Core Migrations; no raw CREATE TABLE SQL here.
// Configure the HTTP request pipeline.
// OpenAPI is mapped in every environment so Scalar keeps working when the app is
// launched without ASPNETCORE_ENVIRONMENT=Development (e.g. dotnet backend-bicigo.dll).
app.MapOpenApi();

app.UseCors("AllowALLPolicy");

// In Development the frontend calls http://localhost:5267; redirecting to https
// breaks the CORS preflight (OPTIONS) and the browser blocks POST/PUT.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

// JWT: authentication before authorization. Only [Authorize] (Iam) rejects; no global fallback policy, same scope as learning-center-platform.
app.UseAuthentication();
app.UseAuthorization();

// Scalar API reference (kept in all environments to preserve API explorer behaviour)
app.MapScalarApiReference();
app.MapControllers();

app.Run();
