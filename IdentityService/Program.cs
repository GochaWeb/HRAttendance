using System.Text;
using FluentValidation;
using IdentityService.Application;
using IdentityService.Application.Commands;
using IdentityService.Application.Validators;
using IdentityService.Infrastructure;
using IdentityService.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────────
// SERILOG — Structured Logging
//
// WHY structured logging over default ILogger?
// Default writes plain text: "[INFO] Employee registered: John"
// Serilog writes structured JSON:
//   { "Level":"Info", "Message":"Employee registered",
//     "EmployeeId":"abc-123", "CorrelationId":"xyz-456" }
//
// JSON logs are queryable in Seq, Kibana, Datadog.
// You can filter: WHERE CorrelationId = 'xyz-456'
// and see the FULL chain of events for one request.
// ─────────────────────────────────────────
builder.Host.UseSerilog((ctx, lc) => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Service", "IdentityService")
    .WriteTo.Console());

// PostgreSQL
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository + JWT Service
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<JwtTokenService>();

// ─────────────────────────────────────────
// MediatR + ValidationBehavior Pipeline
//
// AddOpenBehavior(typeof(ValidationBehavior<,>))
// registers the behavior as OPEN GENERIC.
// It works for ALL commands automatically —
// no per-command registration needed.
//
// AddValidatorsFromAssemblyContaining<T>
// scans the assembly and registers ALL validators:
//   RegisterEmployeeCommandValidator
//   LoginCommandValidator
//   ...any future ones automatically included
// ─────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RegisterEmployeeCommand).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblyContaining<RegisterEmployeeCommandValidator>();

// ─────────────────────────────────────────
// JWT AUTHENTICATION
//
// How it works end-to-end:
// 1. Client calls POST /api/auth/login → gets JWT token
// 2. Every subsequent request:
//      Authorization: Bearer eyJhbGci...
// 3. This middleware validates the token signature,
//    expiry, issuer, and audience.
// 4. Populates HttpContext.User with claims from token.
// 5. [Authorize] attributes read HttpContext.User.
// ─────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew                = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Health Checks
// GET /health -> returns { "status": "Healthy" } or "Degraded"/"Unhealthy"
// Used by: Docker, Kubernetes, load balancers to check if the service is alive
// Checks REAL dependencies - if postgres is down, health is Unhealthy
// Production: liveness probe = is the process alive? (basic)
//             readiness probe = is the service ready to serve traffic? (this)
builder.Services.AddHealthChecks()
    .AddNpgSql(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "postgres",
        tags: new[] { "db", "ready" });
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Auto-migrate on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    db.Database.Migrate();
}

// Global error handler - MUST be first to catch all exceptions
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();

// CorrelationId before Authentication so every log
// (including auth failures) has the trace ID
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
