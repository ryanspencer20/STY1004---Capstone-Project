using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Camera readings. Route: <c>api/telemetry</c>. There is no GET.
/// The stored key is the camera serial, the timestamp, and the approach.
/// </summary>
[ApiController]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    private readonly DeviceActions _deviceActions;
    private readonly IntersectionActions _intersectionActions;

    public TelemetryController(DeviceActions deviceActions, IntersectionActions intersectionActions)
    {
        _deviceActions = deviceActions;
        _intersectionActions = intersectionActions;
    }

    /// <summary>
    /// Stores one reading. The camera must already exist.
    /// <c>TrafficTelemetry.Record</c> rejects a speed of 0 or below and a negative vehicle count.
    /// </summary>
    /// <response code="201">The reading was stored. <c>recordedAt</c> is UTC.</response>
    /// <response code="400">The serial, count, or speed was rejected. The body is the domain message.</response>
    /// <response code="404">No camera exists for that serial.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TelemetryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

/// <summary>Body for <c>POST /api/telemetry</c>.</summary>
public class InsertTelemetryRequest
{
    /// <summary>Camera serial, <c>CAM-###</c>. The camera must already be saved.</summary>
    public string DeviceSerial { get; set; } = string.Empty;

    /// <summary><c>NorthSouth</c> or <c>EastWest</c>.</summary>
    public Approach Approach { get; set; }

    public int VehicleCount { get; set; }

    /// <summary>Kilometres per hour. Must be greater than zero.</summary>
    public decimal SpeedKph { get; set; }
}

/// <summary>Body returned by <c>POST /api/telemetry</c>. There is no GET for a single reading.</summary>
public class TelemetryResponse
{
    public string DeviceSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int VehicleCount { get; set; }
    public decimal SpeedKph { get; set; }

    /// <summary>UTC timestamp assigned when the reading was recorded.</summary>
    public DateTimeOffset RecordedAt { get; set; }
}
