using Bjj.Api.Data;
using Bjj.Api.Health;
using Bjj.Api.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BjjDatabase")
    ?? throw new InvalidOperationException("Connection string 'BjjDatabase' is not configured.");

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
        ?? ["http://localhost:4200"];

    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddDbContext<BjjDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsql =>
    {
        npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(2), null);
        npgsql.CommandTimeout(30);
    });
    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});

builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection(KafkaOptions.SectionName));
builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
builder.Services.AddHostedService<KafkaConsumerHostedService>();

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres")
    .AddCheck<KafkaHealthCheck>("kafka");

var app = builder.Build();

// #region agent log
try
{
    var kafka = app.Configuration.GetSection("Kafka");
    var cs = app.Configuration.GetConnectionString("BjjDatabase") ?? "";
    var host = cs.Split(';').FirstOrDefault(p => p.StartsWith("Host=", StringComparison.OrdinalIgnoreCase));
    var db = cs.Split(';').FirstOrDefault(p => p.StartsWith("Database=", StringComparison.OrdinalIgnoreCase));
    System.IO.File.AppendAllText(
        @"F:\moveSet_Project\debug-2d38ba.log",
        System.Text.Json.JsonSerializer.Serialize(new
        {
            sessionId = "2d38ba",
            hypothesisId = "H1",
            location = "Program.cs:startup",
            message = "API configured",
            data = new
            {
                env = app.Environment.EnvironmentName,
                kafkaEnabled = kafka["Enabled"],
                kafkaBootstrap = kafka["BootstrapServers"],
                kafkaTopic = kafka["TechniqueEventsTopic"],
                dbHost = host,
                dbName = db,
                migrateOnStartup = app.Configuration["Database:MigrateOnStartup"]
            },
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        }) + Environment.NewLine);
}
catch { }
// #endregion

if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<BjjDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
