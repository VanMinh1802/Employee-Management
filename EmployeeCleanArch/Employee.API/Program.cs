using AspNetCore.Identity.MongoDbCore.Extensions;
using AspNetCore.Identity.MongoDbCore.Infrastructure;
using Carter;
using Employee.API.Middlewares;
using Employee.API.Services;
using Employee.Application;
using Employee.Application.Common.Interfaces;
using Employee.Domain.Entities.Auth;
using Employee.Infrastructure;
using Employee.Infrastructure.BackgroundServices;
using Employee.Infrastructure.data.Configurations;
using Employee.Infrastructure.data.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Threading.RateLimiting;

using Serilog;

MongoClassMapConfig.Configure();

var builder = WebApplication.CreateBuilder(args);

// NEW: Configure Serilog
builder.Host.UseSerilog((context, parser, configuration) =>
{
  configuration.ReadFrom.Configuration(context.Configuration);
});

// =========================================================================
// 1. CONFIGURATION & SERVICES
// =========================================================================

// 1.1. Minimal API (Carter) & Endpoint Explorer
builder.Services.AddCarter();
builder.Services.AddEndpointsApiExplorer();

// NEW: API Versioning
builder.Services.AddApiVersioning(options =>
{
  options.DefaultApiVersion = new Asp.Versioning.ApiVersion(1);
  options.ReportApiVersions = true;
  options.AssumeDefaultVersionWhenUnspecified = true;
  options.ApiVersionReader = Asp.Versioning.ApiVersionReader.Combine(
      new Asp.Versioning.UrlSegmentApiVersionReader(),
      new Asp.Versioning.HeaderApiVersionReader("X-Api-Version"));
})
.AddApiExplorer(options =>
{
  options.GroupNameFormat = "'v'V";
  options.SubstituteApiVersionInUrl = true;
});

// 1.2. MongoDb Identity Configuration
var mongoDbSettings = builder.Configuration.GetSection("EmployeeDatabaseSettings").Get<MongoDbSettings>();
var jwtSettings = builder.Configuration.GetSection("JwtSettings");

// C1-FIX: Validate JWT Key at startup — fail fast if using placeholder
var jwtKey = jwtSettings["Key"];
if (string.IsNullOrEmpty(jwtKey) || jwtKey.Contains("PLACEHOLDER"))
{
  throw new InvalidOperationException(
    "JWT Key is not configured! Set JwtSettings:Key via environment variable or User Secrets. " +
    "Example: dotnet user-secrets set 'JwtSettings:Key' 'YourSecureKeyHere_AtLeast32Characters'");
}

var mongoConfig = new MongoDbIdentityConfiguration
{
  MongoDbSettings = new MongoDbSettings
  {
    ConnectionString = mongoDbSettings?.ConnectionString ?? "mongodb://localhost:27017",
    DatabaseName = mongoDbSettings?.DatabaseName ?? "EmployeeCleanDB"
  },
  IdentityOptionsAction = options =>
  {
    // C3-FIX: Strengthened password policy for HR system
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
  }
};

// 1.3. Clean Architecture Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddEmailService(builder.Configuration, builder.Environment.IsDevelopment());

// 1.4. Core Services (Http, User, Exception)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUserService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureMongoDbIdentity<ApplicationUser, ApplicationRole, Guid>(mongoConfig);

// 1.6. Authentication & JWT
builder.Services.AddAuthentication(options =>
{
  options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
  options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
  options.TokenValidationParameters = new TokenValidationParameters
  {
    ValidateIssuer = true,
    ValidateAudience = true,
    ValidateLifetime = true,
    ValidateIssuerSigningKey = true,
    ValidIssuer = jwtSettings["Issuer"],
    ValidAudience = jwtSettings["Audience"],
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!))
  };
});

builder.Services.AddAuthorization();

// 1.7. Swagger with JWT Support
builder.Services.AddSwaggerGen(c =>
{
  c.SwaggerDoc("v1", new OpenApiInfo { Title = "Employee API", Version = "v1" });
  c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
  {
    Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
    Name = "Authorization",
    In = ParameterLocation.Header,
    Type = SecuritySchemeType.ApiKey,
    Scheme = "Bearer"
  });
  c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header,
            },
            new List<string>()
        }
    });
});

// 1.8. CORS Policy — M3-FIX: Read from config
var corsOrigins = builder.Configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowAngularApp", policy =>
  {
    policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
  });
});

// N1-FIX: Rate Limiting
builder.Services.AddRateLimiter(options =>
{
  options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

  // Auth endpoints: 10 requests per minute per IP
  options.AddFixedWindowLimiter("auth", opt =>
  {
    opt.PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 10;
    opt.Window = TimeSpan.FromMinutes(1);
    opt.QueueLimit = 0;
  });

  // General API: 100 requests per minute per IP
  options.AddFixedWindowLimiter("general", opt =>
  {
    opt.PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 100;
    opt.Window = TimeSpan.FromMinutes(1);
    opt.QueueLimit = 5;
  });
});

// N2-FIX: Health Checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// =========================================================================
// 2. MIDDLEWARE PIPELINE
// =========================================================================

app.UseExceptionHandler();

// NEW: Structured Request Logging
app.UseSerilogRequestLogging();

// 2.1. Data Seeding (Consolidated)
using (var scope = app.Services.CreateScope())
{
  var services = scope.ServiceProvider;
  try
  {
    // OPT-5: Initialize MongoDB Indexes
    var db = services.GetRequiredService<MongoDB.Driver.IMongoDatabase>();
    await Employee.Infrastructure.Data.MongoIndexInitializer.CreateIndexesAsync(db);

    await DbSeeder.SeedUsersAndRolesAsync(services);
    Console.WriteLine("✅ Data Seeding Completed Successfully!");
  }
  catch (Exception ex)
  {
    Console.WriteLine($"❌ An error occurred while seeding the database: {ex.Message}");
  }
}

// 2.2. Development Swagger
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
  app.UseSwagger();
  app.UseSwaggerUI();
}

// 2.3. Core Middleware
app.UseCors("AllowAngularApp");
app.UseRateLimiter(); // N1-FIX
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();

// 2.4. Map Endpoints (Carter)
// 2.4. Map Endpoints (Carter) with API Versioning
var versionSet = app.NewApiVersionSet()
    .HasApiVersion(new Asp.Versioning.ApiVersion(1))
    .ReportApiVersions()
    .Build();

// Map default /api routes (implicit v1) and associate with version set
// This enables "api-supported-versions" headers and swagger grouping
app.MapGroup("")
   .WithApiVersionSet(versionSet)
   .MapCarter();

// N2-FIX: Health Check endpoint
app.MapHealthChecks("/health");

app.Run();

// Required for WebApplicationFactory<Program> in integration tests
public partial class Program { }
