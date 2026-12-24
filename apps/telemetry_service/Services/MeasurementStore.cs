using System.Collections.Concurrent;
using TelemetryService.Models;

namespace TelemetryService.Services;

public sealed class MeasurementStore
{
    private readonly ConcurrentDictionary<Guid, ConcurrentQueue<Measurement>> _measurements = new();
    private readonly ConcurrentDictionary<Guid, byte> _ids = new();

    public Measurement Add(MeasurementRequest request)
    {
        if (request.DeviceId == Guid.Empty || request.MeasurementId == Guid.Empty)
            throw new MeasurementValidationException("measurementId and deviceId are required");
        if (!string.Equals(request.Metric, "temperature", StringComparison.OrdinalIgnoreCase))
            throw new MeasurementValidationException("only the temperature metric is supported");
        if (!string.Equals(request.Unit, "celsius", StringComparison.OrdinalIgnoreCase))
            throw new MeasurementValidationException("only the celsius unit is supported");
        if (request.Value is < -100 or > 100)
            throw new MeasurementValidationException("temperature must be between -100 and 100 celsius");
        if (!_ids.TryAdd(request.MeasurementId, 0))
            throw new DuplicateMeasurementException(request.MeasurementId);

        var receivedAt = DateTimeOffset.UtcNow;
        var measurement = new Measurement(request.MeasurementId, request.DeviceId, "temperature",
            request.Value, "celsius", "valid", request.ObservedAt, receivedAt);
        _measurements.GetOrAdd(request.DeviceId, _ => new ConcurrentQueue<Measurement>()).Enqueue(measurement);
        return measurement;
    }

    public Measurement Latest(Guid deviceId, string metric)
    {
        var items = Filter(deviceId, metric);
        return items.LastOrDefault() ?? throw new MeasurementNotFoundException(deviceId);
    }

    public IReadOnlyCollection<Measurement> History(
        Guid deviceId, string metric, DateTimeOffset? from, DateTimeOffset? to, int limit)
    {
        return Filter(deviceId, metric)
            .Where(item => from is null || item.ObservedAt >= from)
            .Where(item => to is null || item.ObservedAt <= to)
            .TakeLast(Math.Clamp(limit, 1, 1000))
            .ToArray();
    }

    private IEnumerable<Measurement> Filter(Guid deviceId, string metric)
    {
        if (!_measurements.TryGetValue(deviceId, out var queue))
            return Enumerable.Empty<Measurement>();
        return queue.Where(item => string.Equals(item.Metric, metric, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class MeasurementValidationException(string message) : Exception(message);
public sealed class DuplicateMeasurementException(Guid id) : Exception($"measurement {id} already exists");
public sealed class MeasurementNotFoundException(Guid deviceId) : Exception($"measurements for device {deviceId} not found");
