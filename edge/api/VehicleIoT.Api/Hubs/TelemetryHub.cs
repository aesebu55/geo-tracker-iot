using Microsoft.AspNetCore.SignalR;
using VehicleIoT.Api.Models;
using VehicleIoT.Api.Services;

namespace VehicleIoT.Api.Hubs;

public class TelemetryHub : Hub
{
    private readonly TelemetryService _telemetry;
    private readonly ILogger<TelemetryHub> _logger;

    public TelemetryHub(TelemetryService telemetry, ILogger<TelemetryHub> logger)
    {
        _telemetry = telemetry;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        
        // Send current state to newly connected client
        var readings = _telemetry.GetLatestReadings();
        foreach (var reading in readings)
        {
            await Clients.Caller.SendAsync("SensorUpdate", reading);
        }

        var gps = _telemetry.GetLatestGps();
        if (gps != null)
        {
            await Clients.Caller.SendAsync("GpsUpdate", gps);
        }

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Get all current sensor readings
    /// </summary>
    public IEnumerable<SensorReading> GetAllReadings()
    {
        return _telemetry.GetLatestReadings();
    }

    /// <summary>
    /// Get current vehicle state (all sensors + GPS)
    /// </summary>
    public VehicleState GetVehicleState()
    {
        return _telemetry.GetVehicleState();
    }

    /// <summary>
    /// Subscribe to specific sensor type updates
    /// </summary>
    public async Task SubscribeToNodeType(string nodeType)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"nodetype:{nodeType}");
        _logger.LogInformation("Client {ConnectionId} subscribed to {NodeType}", 
            Context.ConnectionId, nodeType);
    }

    /// <summary>
    /// Unsubscribe from specific sensor type
    /// </summary>
    public async Task UnsubscribeFromNodeType(string nodeType)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"nodetype:{nodeType}");
    }
}
