using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly DeviceActions _deviceActions;

    public DevicesController(DeviceActions deviceActions)
    {
        _deviceActions = deviceActions;
    }

    [HttpPost]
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

    [HttpGet("{id}")]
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
}
// RegisterDeviceRequest class for the POST request
public class RegisterDeviceRequest
{
    public string DeviceSerial { get; set; } = string.Empty;
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public FacingDirection FacingDirection { get; set; }
    public string FirmwareVersion { get; set; } = string.Empty;
}
// DeviceResponse class for the GET request
public class DeviceResponse
{
    public string DeviceSerial { get; set; } = string.Empty;
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public FacingDirection FacingDirection { get; set; }
    public string FirmwareVersion { get; set; } = string.Empty;
    public DeviceLifecycle Status { get; set; }
}
