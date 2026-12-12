using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/violations")]
public class ViolationsController : ControllerBase
{
    private readonly DeviceActions _deviceActions;
    private readonly ViolationAlerts _violationAlerts;

    public ViolationsController(DeviceActions deviceActions, ViolationAlerts violationAlerts)
    {
        _deviceActions = deviceActions;
        _violationAlerts = violationAlerts;
    }

    [HttpPost("red-light")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult InsertRedLight([FromBody] RecordViolationRequest request)
    {
        try
        {
            var device = SerialNumber.Parse(request.DeviceSerial);
            _deviceActions.GetDeviceBySerialNumber(device);

            var violation = _violationAlerts.EvaluateIsRedLightViolation(
                device, request.Signal, request.SpeedKph, request.Plate);

            return ToResult(violation);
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
// InsertSpeeding method for the POST request to insert a speeding violation
    [HttpPost("speeding")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult InsertSpeeding([FromBody] RecordViolationRequest request)
    {
        try
        {
            var device = SerialNumber.Parse(request.DeviceSerial);
            _deviceActions.GetDeviceBySerialNumber(device);

            var violation = _violationAlerts.EvaluateIsSpeedingViolation(
                device, request.Signal, request.SpeedKph, request.Plate);

            return ToResult(violation);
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

    private IActionResult ToResult(ViolationLog? violation)
    {
        if (violation == null)
        {
            return NoContent();
        }

        return StatusCode(StatusCodes.Status201Created, new ViolationResponse
        {
            DeviceSerial = violation.DeviceSerial.Value,
            OccurredAt = violation.OccurredAt,
            Type = violation.Type,
            Plate = violation.Plate,
            SpeedKph = violation.SpeedKph,
            SignalAtTime = violation.SignalAtTime
        });
    }
}

public class RecordViolationRequest
{
    public string DeviceSerial { get; set; } = string.Empty;
    public VehicleSignalState Signal { get; set; }
    public decimal? SpeedKph { get; set; }
    public string? Plate { get; set; }
}

public class ViolationResponse
{
    public string DeviceSerial { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public ViolationType Type { get; set; }
    public string? Plate { get; set; }
    public decimal? SpeedKph { get; set; }
    public VehicleSignalState SignalAtTime { get; set; }
}
