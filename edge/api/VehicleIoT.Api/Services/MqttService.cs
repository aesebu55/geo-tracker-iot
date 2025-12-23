using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Connecting;
using MQTTnet.Client.Disconnecting;
using MQTTnet.Client.Options;
using MQTTnet.Client.Receiving;
using VehicleIoT.Api.Hubs;
using VehicleIoT.Api.Models;

namespace VehicleIoT.Api.Services;

public class MqttService : BackgroundService
{
    private readonly ILogger<MqttService> _logger;
    private readonly IConfiguration _config;
    private readonly TelemetryService _telemetry;
    private readonly IHubContext<TelemetryHub> _hubContext;
    private IMqttClient? _mqttClient;

    public MqttService(
        ILogger<MqttService> logger,
        IConfiguration config,
        TelemetryService telemetry,
        IHubContext<TelemetryHub> hubContext)
    {
        _logger = logger;
        _config = config;
        _telemetry = telemetry;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var mqttFactory = new MqttFactory();
        _mqttClient = mqttFactory.CreateMqttClient();

        var host = _config["Mqtt:Host"] ?? "localhost";
        var port = int.Parse(_config["Mqtt:Port"] ?? "1883");

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, port)
            .WithClientId(_config["Mqtt:ClientId"] ?? $"dotnet-api-{Guid.NewGuid():N}")
            .WithCleanSession()
            .Build();

        _mqttClient.UseApplicationMessageReceivedHandler(HandleMessageAsync);
        _mqttClient.UseDisconnectedHandler(HandleDisconnectedAsync);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_mqttClient.IsConnected)
                {
                    _logger.LogInformation("Connecting to MQTT broker at {Host}:{Port}", host, port);
                    await _mqttClient.ConnectAsync(options, stoppingToken);
                    
                    // Subscribe to all vehicle and home sensor topics
                    await _mqttClient.SubscribeAsync(new MqttTopicFilterBuilder()
                        .WithTopic("vehicle/sensors/#")
                        .Build());
                    
                    await _mqttClient.SubscribeAsync(new MqttTopicFilterBuilder()
                        .WithTopic("home/sensors/#")
                        .Build());
                    
                    await _mqttClient.SubscribeAsync(new MqttTopicFilterBuilder()
                        .WithTopic("vehicle/status/#")
                        .Build());
                    
                    _logger.LogInformation("Connected and subscribed to MQTT topics");
                }

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MQTT connection error, retrying in 5 seconds...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task HandleMessageAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        var topic = args.ApplicationMessage.Topic;
        var payload = Encoding.UTF8.GetString(args.ApplicationMessage.Payload);

        _logger.LogDebug("Received MQTT: {Topic} = {Payload}", topic, payload);

        try
        {
            // Parse topic: vehicle/sensors/engine/rpm or home/sensors/living_room/temp
            var parts = topic.Split('/');
            if (parts.Length >= 4 && parts[1] == "sensors")
            {
                var context = parts[0];  // "vehicle" or "home"
                var nodeType = parts[2]; // "engine", "hvac", "living_room", etc.
                var sensorName = parts[3]; // "rpm", "temp", etc.

                // Try to parse as JSON first, fall back to raw value
                double value;
                if (payload.StartsWith("{"))
                {
                    var json = JsonDocument.Parse(payload);
                    value = json.RootElement.GetProperty("value").GetDouble();
                }
                else
                {
                    value = double.Parse(payload);
                }

                var reading = new SensorReading
                {
                    NodeId = nodeType,
                    NodeType = nodeType,
                    SensorName = sensorName,
                    Value = value,
                    Context = context
                };

                _telemetry.UpdateReading(reading);

                // Push to SignalR clients
                await _hubContext.Clients.All.SendAsync("SensorUpdate", reading);
            }
            else if (parts.Length >= 3 && parts[2] == "gps")
            {
                var gps = JsonSerializer.Deserialize<GpsReading>(payload);
                if (gps != null)
                {
                    _telemetry.UpdateGps(gps);
                    await _hubContext.Clients.All.SendAsync("GpsUpdate", gps);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse MQTT message from {Topic}", topic);
        }
    }

    private Task HandleDisconnectedAsync(MqttClientDisconnectedEventArgs args)
    {
        _logger.LogWarning("MQTT disconnected: {Reason}", args.Exception?.Message ?? "Unknown");
        return Task.CompletedTask;
    }

    public async Task SendCommandAsync(string nodeId, string command, string? value)
    {
        if (_mqttClient?.IsConnected != true)
        {
            _logger.LogWarning("Cannot send command - MQTT not connected");
            return;
        }

        var topic = $"vehicle/commands/{nodeId}/{command}";
        var payload = value ?? "";

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithExactlyOnceQoS()
            .Build();

        await _mqttClient.PublishAsync(message);
        _logger.LogInformation("Sent command: {Topic} = {Payload}", topic, payload);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_mqttClient?.IsConnected == true)
        {
            await _mqttClient.DisconnectAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}