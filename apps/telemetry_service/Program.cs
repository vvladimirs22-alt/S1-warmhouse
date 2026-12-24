using TelemetryService.Models;
using TelemetryService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<MeasurementStore>();

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    context.Response.StatusCode = error switch
    {
        MeasurementNotFoundException => StatusCodes.Status404NotFound,
        DuplicateMeasurementException => StatusCodes.Status409Conflict,
        MeasurementValidationException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };
    await context.Response.WriteAsJsonAsync(new
    {
        status = context.Response.StatusCode,
        title = "Telemetry request failed",
        detail = error?.Message
    });
}));

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/ingestion/v1/telemetry/measurements", (MeasurementRequest request, MeasurementStore store) =>
{
    var measurement = store.Add(request);
    return Results.Accepted(value: new Accepted(measurement.MeasurementId, "accepted", measurement.ReceivedAt));
});

app.MapGet("/api/v1/telemetry/devices/{deviceId:guid}/latest",
    (Guid deviceId, string metric, MeasurementStore store) => Results.Ok(store.Latest(deviceId, metric)));

app.MapGet("/api/v1/telemetry/devices/{deviceId:guid}/measurements",
    (Guid deviceId, string metric, DateTimeOffset? from, DateTimeOffset? to, int? limit, MeasurementStore store) =>
        Results.Ok(new MeasurementPage(store.History(deviceId, metric, from, to, limit ?? 100), null)));

app.Run();
