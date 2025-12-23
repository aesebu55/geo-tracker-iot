using VehicleIoT.Api.Hubs;
using VehicleIoT.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddSignalR();

// CORS - allow Blazor frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
    
    options.AddPolicy("SignalR", policy =>
    {
        policy.WithOrigins("http://localhost:5000", "http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Register services
builder.Services.AddSingleton<TelemetryService>();
builder.Services.AddSingleton<MqttService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MqttService>());

var app = builder.Build();

app.UseCors("AllowAll");

// Map SignalR hub
app.MapHub<TelemetryHub>("/hub/telemetry").RequireCors("SignalR");

// Map API endpoints
app.MapGet("/", () => "Vehicle IoT API is running");

app.MapGet("/api/sensors", (TelemetryService telemetry) =>
{
    return Results.Ok(telemetry.GetLatestReadings());
});

app.MapGet("/api/sensors/{nodeId}", (string nodeId, TelemetryService telemetry) =>
{
    var reading = telemetry.GetLatestReading(nodeId);
    return reading is not null ? Results.Ok(reading) : Results.NotFound();
});

app.MapGet("/api/state", (TelemetryService telemetry) =>
{
    return Results.Ok(telemetry.GetVehicleState());
});

app.MapPost("/api/command/{nodeId}", async (string nodeId, CommandRequest command, MqttService mqtt) =>
{
    await mqtt.SendCommandAsync(nodeId, command.Command, command.Value);
    return Results.Accepted();
});

app.Run();

// Request model for commands
public record CommandRequest(string Command, string? Value);