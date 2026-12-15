using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Cameras at an intersection. Route: <c>api/devices</c>.
/// Serial numbers are parsed here. Registration rules stay in <c>DeviceActions</c>.
/// </summary>
[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly DeviceActions _deviceActions;

    public DevicesController(DeviceActions deviceActions)
    {
        _deviceActions = deviceActions;
    }

    /// <summary>
    /// Saves a camera. A new camera is <c>Commissioned</c>.
    /// </summary>
    /// <response code="201">The camera was stored.</response>
    /// <response code="400">The serial, name, or firmware version was rejected. The body is the domain message.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CreateDevice([FromBody] RegisterDeviceRequest request)
    {
        try
        {
            var device = SerialNumber.Parse(request.DeviceSerial);
            var location = SerialNumber.Parse(request.LocationSerial);
            _deviceActions.ExecuteRegistration(
                device, location, request.Name, request.FacingDirection, request.FirmwareVersion);

            return CreatedAtAction(nameof(GetDevice), new { id = device.Value }, null);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Returns all cameras.
    /// </summary>
    /// <response code="200">All stored cameras.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DeviceResponse>), StatusCodes.Status200OK)]
    public IActionResult GetAllDevices()
    {
        var items = _deviceActions.GetAllDevices()
            .Select(device => new DeviceResponse
            {
                DeviceSerial = device.Serial.Value,
                LocationSerial = device.LocationSerial.Value,
                Name = device.DisplayName,
                FacingDirection = device.FacingDirection,
                FirmwareVersion = device.FirmwareVersion,
                Status = device.Status
            })
            .ToList();

        return Ok(items);
    }

    /// <summary>
    /// Returns one camera by serial, for example <c>CAM-001</c>.
    /// </summary>
    /// <response code="200">The saved camera, including its lifecycle status.</response>
    /// <response code="400">The serial is not 7 characters, an <c>INT-</c> or <c>CAM-</c> prefix, and three digits.</response>
    /// <response code="404">No camera exists for that serial. The body is the standard problem-details document.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetDevice(string id)
    {
        try
        {
            var serial = SerialNumber.Parse(id);
            var device = _deviceActions.GetDeviceBySerialNumber(serial);
            return Ok(new DeviceResponse
            {
                DeviceSerial = device.Serial.Value,
                LocationSerial = device.LocationSerial.Value,
                Name = device.DisplayName,
                FacingDirection = device.FacingDirection,
                FirmwareVersion = device.FirmwareVersion,
                Status = device.Status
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

    /// <summary>
    /// Changes a camera's lifecycle. <c>Active</c> calls <c>Activate</c>.
    /// <c>Decommissioned</c> calls <c>Deactivate</c>.
    /// </summary>
    /// <response code="200">The camera after the status change.</response>
    /// <response code="400">The serial is invalid, or the domain refused the transition.</response>
    /// <response code="404">No camera exists for that serial.</response>
    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult UpdateDeviceStatus(string id, [FromBody] UpdateDeviceStatusRequest request)
    {
        try
        {
            var serial = SerialNumber.Parse(id);
            var device = _deviceActions.ExecuteUpdateStatus(serial, request.Status);
            return Ok(new DeviceResponse
            {
                DeviceSerial = device.Serial.Value,
                LocationSerial = device.LocationSerial.Value,
                Name = device.DisplayName,
                FacingDirection = device.FacingDirection,
                FirmwareVersion = device.FirmwareVersion,
                Status = device.Status
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

/// <summary>Body for <c>PATCH /api/devices/{id}</c>.</summary>
public class UpdateDeviceStatusRequest
{
    public DeviceLifecycle Status { get; set; }
}

/// <summary>Body for <c>POST /api/devices</c>.</summary>
public class RegisterDeviceRequest
{
    /// <summary>Camera serial, <c>CAM-###</c>.</summary>
    public string DeviceSerial { get; set; } = string.Empty;

    /// <summary>Intersection serial this camera belongs to, <c>INT-###</c>.</summary>
    public string LocationSerial { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary><c>North</c>, <c>South</c>, <c>East</c>, or <c>West</c>.</summary>
    public FacingDirection FacingDirection { get; set; }

    public string FirmwareVersion { get; set; } = string.Empty;
}

/// <summary>Body returned by <c>GET /api/devices/{id}</c>.</summary>
public class DeviceResponse
{
    public string DeviceSerial { get; set; } = string.Empty;
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public FacingDirection FacingDirection { get; set; }
    public string FirmwareVersion { get; set; } = string.Empty;

    /// <summary>Lifecycle from the domain. A new camera is <c>Commissioned</c>.</summary>
    public DeviceLifecycle Status { get; set; }
}