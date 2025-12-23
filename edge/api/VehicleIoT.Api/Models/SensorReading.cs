namespace VehicleIoT.Api.Models;

public class SensorReading
{
    public string NodeId { get; set; } = string.Empty;
    public string NodeType { get; set; } = string.Empty;
    public string SensorName { get; set; } = string.Empty;
    public double Value { get; set; }
    public string? Unit { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Context { get; set; } = "vehicle"; // "vehicle" or "home"
}

public class GpsReading
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Altitude { get; set; }
    public double? Speed { get; set; }
    public double? Heading { get; set; }
    public int? Satellites { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class VehicleState
{
    public Dictionary<string, SensorReading> Sensors { get; set; } = new();
    public GpsReading? Gps { get; set; }
    public DateTime LastUpdate { get; set; } = DateTime.UtcNow;
}
