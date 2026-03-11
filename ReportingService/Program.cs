using Serilog;
using Serilog.Events;
using ReportingService.Middleware;
using Microsoft.EntityFrameworkCore;
using ReportingService.Application;
using ReportingService.Application.Sagas;
using ReportingService.Infrastructure;
using ReportingService.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);
// Serilog - Structured Logging
builder.Host.UseSerilog((ctx, lc) => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Service", "ReportingService")
    .WriteTo.Console());


// PostgreSQL
builder.Services.AddDbContext<ReportingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository
builder.Services.AddScoped<IReportRepository, ReportRepository>();

// Saga Orchestrator
builder.Services.AddScoped<ReportSagaOrchestrator>();

// Why Singleton for IEventPublisher?
// Kafka producers hold TCP connections to the broker.
// Singleton = ONE instance for the entire app lifetime => connection reused.
// Scoped = new producer per HTTP request => wrong, very expensive.
// Transient = even worse. Never do this for Kafka producers.
builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

// Kafka Consumer - runs in background
builder.Services.AddHostedService<AttendanceEventConsumer>();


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

// Auto-migrate
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReportingDbContext>();
    db.Database.Migrate();
}

app.UseMiddleware<CorrelationIdMiddleware>();
// Global error handler - MUST be first to catch all exceptions
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
