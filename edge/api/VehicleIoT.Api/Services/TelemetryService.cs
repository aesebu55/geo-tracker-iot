using System.Collections.Concurrent;
using VehicleIoT.Api.Models;

namespace VehicleIoT.Api.Services;

public class TelemetryService
{
    private readonly ConcurrentDictionary<string, SensorReading> _latestReadings = new();
    private GpsReading? _latestGps;
    private readonly object _gpsLock = new();

    public void UpdateReading(SensorReading reading)
    {
        var key = $"{reading.NodeId}:{reading.SensorName}";
        reading.Timestamp = DateTime.UtcNow;
        _latestReadings.AddOrUpdate(key, reading, (_, _) => reading);
    }

    public void UpdateGps(GpsReading gps)
    {
        lock (_gpsLock)
        {
            gps.Timestamp = DateTime.UtcNow;
            _latestGps = gps;
        }
    }

    public SensorReading? GetLatestReading(string nodeId)
    {
        var reading = _latestReadings
            .Where(kvp => kvp.Key.StartsWith(nodeId + ":"))
            .Select(kvp => kvp.Value)
            .FirstOrDefault();
        
        return reading;
    }

    public IEnumerable<SensorReading> GetLatestReadings()
    {
        return _latestReadings.Values.ToList();
    }

    public IEnumerable<SensorReading> GetReadingsByType(string nodeType)
    {
        return _latestReadings.Values
            .Where(r => r.NodeType.Equals(nodeType, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public VehicleState GetVehicleState()
    {
        lock (_gpsLock)
        {
            return new VehicleState
            {
                Sensors = new Dictionary<string, SensorReading>(_latestReadings),
                Gps = _latestGps,
                LastUpdate = DateTime.UtcNow
            };
        }
    }

    public GpsReading? GetLatestGps()
    {
        lock (_gpsLock)
        {
            return _latestGps;
        }
    }
}
