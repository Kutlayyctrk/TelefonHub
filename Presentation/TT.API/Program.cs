using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;
using TT.Persistence.Services;
using TT.InnerInfrastructure.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using TT.Persistence.DependencyResolvers;
using TT.InnerInfrastructure.DependencyResolvers;
using TT.Application.DependencyResolvers;
using TT.Application.Authorization;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "TT.API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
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
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Configure Database
var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrEmpty(connectionString) || connectionString.Contains("REPLACE_WITH_USER_SECRETS"))
{
    // Fallback to TTDb if others are missing or placeholders
    var ttDb = builder.Configuration.GetConnectionString("TTDb");
    if (!string.IsNullOrEmpty(ttDb) && !ttDb.Contains("REPLACE_WITH_USER_SECRETS"))
    {
        connectionString = ttDb;
    }
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// Configure Redis Caching
var redisHost = Environment.GetEnvironmentVariable("REDIS_HOST");
if (!string.IsNullOrEmpty(redisHost))
{
    var redisPassword = Environment.GetEnvironmentVariable("REDIS_PASSWORD");
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        var endpoint = redisHost.Contains(':') ? redisHost : $"{redisHost}:6379";
        options.Configuration = string.IsNullOrEmpty(redisPassword)
            ? endpoint
            : $"{endpoint},password={redisPassword}";
        options.InstanceName = "TamirTown_API_";
    });
}   
else
{
    builder.Services.AddDistributedMemoryCache();
}

// Configure Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("AuthRateLimit", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Configure Services
builder.Services.AddRepositoryServices();
builder.Services.AddManagerServices();
builder.Services.AddMapperService();

// Configure Authorization Policies
builder.Services.AddSingleton<IAuthorizationPolicyProvider, TenantRolePolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, TenantRoleHandler>();

// Configure JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrEmpty(jwtKey))
{
    throw new InvalidOperationException("JWT Key (JWT_SECRET) is missing in configuration! Application cannot start for security reasons.");
}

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
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "TamirTown",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "TamirTown",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS limit: Canlıda sadece kendi domainleriniz, lokalde localhost
app.UseCors(builder =>
{
    builder.WithOrigins("https://yourdomain.com", "http://localhost:8080")
           .AllowAnyMethod()
           .AllowAnyHeader();
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var migrationService = scope.ServiceProvider.GetRequiredService<IDatabaseMigrationService>();
    await migrationService.InitializeAsync();
}

app.Run();