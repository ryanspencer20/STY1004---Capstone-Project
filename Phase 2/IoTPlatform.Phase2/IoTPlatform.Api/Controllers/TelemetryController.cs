using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    // Dependency injection for the DeviceActions and IntersectionActions classes
    private readonly DeviceActions _deviceActions;
    private readonly IntersectionActions _intersectionActions;

    // Constructor for the TelemetryController to inject the DeviceActions and IntersectionActions classes
    public TelemetryController(DeviceActions deviceActions, IntersectionActions intersectionActions)
    {
        _deviceActions = deviceActions;
        _intersectionActions = intersectionActions;
    }
    // InsertTelemetry method for the POST request to insert a new telemetry record
    [HttpPost]
    public IActionResult InsertTelemetry([FromBody] InsertTelemetryRequest request)
    {
        try
        {
            var device = SerialNumber.Parse(request.DeviceSerial);
            _deviceActions.GetDeviceBySerialNumber(device);

            var telemetry = _intersectionActions.InsertRecord(
                device, request.Approach, request.VehicleCount, request.SpeedKph);

            return StatusCode(StatusCodes.Status201Created, new TelemetryResponse
            {
                DeviceSerial = telemetry.DeviceSerial.Value,
                Approach = telemetry.Approach,
                VehicleCount = telemetry.VehicleCount,
                SpeedKph = telemetry.SpeedKph,
                RecordedAt = telemetry.RecordedAt
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }
}
// InsertTelemetryRequest class for the POST request
public class InsertTelemetryRequest
{
    public string DeviceSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int VehicleCount { get; set; }
    public decimal SpeedKph { get; set; }
}
// TelemetryResponse class for the GET request
public class TelemetryResponse
{
    public string DeviceSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int VehicleCount { get; set; }
    public decimal SpeedKph { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
