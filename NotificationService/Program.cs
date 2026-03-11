using NotificationService.Messaging;

var builder = WebApplication.CreateBuilder(args);

// RabbitMQ Publisher  Scoped because IModel (channel) is NOT thread-safe.
// Each scope (each message processing) gets its own channel.
builder.Services.AddScoped<RabbitMqPublisher>();

// Kafka Consumer  BackgroundService, runs forever alongside the app
builder.Services.AddHostedService<ReportFailedConsumer>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
