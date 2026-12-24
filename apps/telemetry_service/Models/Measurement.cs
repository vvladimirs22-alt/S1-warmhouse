namespace TelemetryService.Models;

public sealed record Measurement(
    Guid MeasurementId,
    Guid DeviceId,
    string Metric,
    double Value,
    string Unit,
    string Quality,
    DateTimeOffset ObservedAt,
    DateTimeOffset ReceivedAt);

public sealed record MeasurementRequest(
    Guid MeasurementId,
    Guid DeviceId,
    string Metric,
    double Value,
    string Unit,
    DateTimeOffset ObservedAt);

public sealed record Accepted(Guid Id, string Status, DateTimeOffset ReceivedAt);

public sealed record MeasurementPage(IReadOnlyCollection<Measurement> Items, string? NextCursor);
