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
using backend_bicigo.Iam.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;
using backend_bicigo.Maintenance.Application.Internal.CommandServices;
using backend_bicigo.Maintenance.Application.Internal.QueryServices;
using backend_bicigo.Maintenance.Application.Services;
using backend_bicigo.Maintenance.Domain.Repositories;
using backend_bicigo.Maintenance.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Configuration;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Seed;
using backend_bicigo.Shared.Infrastructure.Persistence.EFC.Repositories;
using backend_bicigo.Shared.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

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

// JWT (Iam) — same flow as StockIA: HS256 token with sub/email/name/role claims, BCrypt passwords,
// role-based [Authorize(Roles = ...)], 401/403 as problem details. Also registers ITokenService,
// IHashingService and ICurrentUserProvider. The secret is never committed: set TokenSettings__Secret.
builder.Services.AddIamJwtAuthentication(builder.Configuration);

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
// ITokenService, IHashingService and ICurrentUserProvider are registered by AddIamJwtAuthentication.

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

    // Seeding is separate from schema migrations. Demo passwords are stored as BCrypt hashes.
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

// JWT: authentication before authorization. Only controllers marked [Authorize] reject anonymous calls
// (Iam today). See analisis-jwt-iam-bicigo.md to protect every endpoint by default, like StockIA.
app.UseAuthentication();
app.UseAuthorization();

// Scalar API reference (kept in all environments to preserve API explorer behaviour)
app.MapScalarApiReference();
app.MapControllers();

app.Run();
