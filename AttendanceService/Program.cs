using Serilog;
using Serilog.Events;
using AttendanceService.Middleware;
using AttendanceService.Application;
using AttendanceService.Application.Handlers;
using AttendanceService.Application.Validators;
using AttendanceService.Infrastructure;
using AttendanceService.Infrastructure.Messaging;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
// Serilog - Structured Logging
builder.Host.UseSerilog((ctx, lc) => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Service", "AttendanceService")
    .WriteTo.Console());


// MediatR + ValidationBehavior pipeline
// AddOpenBehavior registers ValidationBehavior as OPEN GENERIC 
// it works for ALL commands at once without per-command registration.
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CheckInHandler).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// Registers ALL validators in this assembly automatically
builder.Services.AddValidatorsFromAssemblyContaining<CheckInCommandValidator>();

// PostgreSQL
builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();

// OutboxWorker - background service
builder.Services.AddHostedService<OutboxWorker>();

// JWT  validates tokens issued by IdentityService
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

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
    db.Database.Migrate();
}

// Global error handler - MUST be first to catch all exceptions
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();