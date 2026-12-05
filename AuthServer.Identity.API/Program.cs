using System.Net;
using System.Text;
using System.Threading.RateLimiting;
using AuthServer.Identity.API.Health;
using AuthServer.Identity.API.Middlewares;
using AuthServer.Identity.API.Security;
using AuthServer.Identity.Application;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Constants;
using AuthServer.Identity.Domain.Entities;
using AuthServer.Identity.Infrastructure;
using AuthServer.Identity.Infrastructure.Services;
using AuthServer.Identity.Persistence;
using AuthServer.Identity.Persistence.Context;
using AuthServer.Identity.Persistence.Seeds;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Trust only explicitly configured proxy addresses/networks, and only the original scheme.
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    foreach (var address in builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
        if (!string.IsNullOrWhiteSpace(address)) options.KnownProxies.Add(IPAddress.Parse(address));
    foreach (var network in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
        if (!string.IsNullOrWhiteSpace(network)) options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});

builder.Services.AddCors(options => options.AddPolicy("AdminPanel", policy =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    if (origins.Length > 0) policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));

// Register Application before Persistence so ValidationBehavior runs before ManagementTransactionBehavior.
builder.Services.AddApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

var adminSessionConfig = builder.Configuration.GetSection("AdminSession").Get<AdminSessionOptions>() ?? new AdminSessionOptions();
var cookieSecurePolicy = adminSessionConfig.RequireHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = AdminSession.Selector;
    options.DefaultChallengeScheme = AdminSession.Selector;
    options.DefaultForbidScheme = AdminSession.Selector;
}).AddPolicyScheme(AdminSession.Selector, null, options =>
{
    options.ForwardDefaultSelector = context => context.Request.Headers.Authorization.ToString()
        .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? JwtBearerDefaults.AuthenticationScheme : AdminSession.Scheme;
}).AddCookie(AdminSession.Scheme, options =>
{
    options.Cookie.Name = AdminSession.CookieName;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.Path = "/api";
    options.SlidingExpiration = false;
    options.EventsType = typeof(AdminSessionEvents);
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = true;
    options.MapInboundClaims = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.Zero,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Secret"] ?? string.Empty))
    };
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    foreach (var permission in Permissions.All)
        options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permission)));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 60;
        context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new ServiceResponse<string>("Çok fazla istek gönderildi. Lütfen kısa süre sonra tekrar deneyin."),
            cancellationToken);
    };
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessHealthCheck>("database", tags: ["ready"]);

builder.Services.AddScoped<AdminSessionEvents>();
builder.Services.AddScoped<AdminAntiforgeryFilter>();
builder.Services.AddOptions<AdminSessionOptions>().Bind(builder.Configuration.GetSection("AdminSession"))
    .Validate(options => options.LifetimeHours is >= 1 and <= 168, "Admin session lifetime must be 1–168 hours.").ValidateOnStart();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-Token";
    options.Cookie.Name = "AuthServer.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/api";
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

var protection = builder.Services.AddDataProtection().SetApplicationName("AuthServer.AdminPanel");
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath)) protection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddControllers(options => options.Filters.AddService<AdminAntiforgeryFilter>());
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseForwardedHeaders();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
else app.UseHsts();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AdminPanel");
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<UserStatusMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = static (context, report) => context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() })
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = static (context, report) => context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() })
}).AllowAnonymous();

app.MapControllers();

// Run migrations as a deployment step in production; opt in for local/bootstrap use.
if (builder.Configuration.GetValue<bool>("Database:Initialize"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    // Complete schema migration before opening the atomic role/admin seed transaction.
    await db.Database.MigrateAsync(app.Lifetime.ApplicationStopping);
    var users = services.GetRequiredService<UserManager<AppUser>>();
    var roles = services.GetRequiredService<RoleManager<AppRole>>();
    await ContextSeed.SeedAsync(db, users, roles, builder.Configuration, app.Lifetime.ApplicationStopping);
}

app.Run();

public partial class Program { }
