using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Red-light and speeding logs. Route: <c>api/violations</c>.
/// The controller confirms the camera exists, then calls <c>ViolationAlerts</c>.
/// It does not repeat the red-signal check or the 70 km/h check.
/// </summary>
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

    /// <summary>
    /// Records a red-light log only when <c>signal</c> is <c>Red</c>.
    /// </summary>
    /// <response code="201">A violation log was stored.</response>
    /// <response code="204">The event was accepted and nothing was stored. Any signal other than <c>Red</c>.</response>
    /// <response code="400">The serial or another value was rejected. The body is the domain message.</response>
    /// <response code="404">No camera exists for that serial.</response>
    [HttpPost("red-light")]
    [ProducesResponseType(typeof(ViolationResponse), StatusCodes.Status201Created)]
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

    /// <summary>
    /// Records a speeding log only when <c>speedKph</c> is above 70.
    /// </summary>
    /// <response code="201">A violation log was stored.</response>
    /// <response code="204">The event was accepted and nothing was stored. Speed of 70 or below.</response>
    /// <response code="400">The serial or another value was rejected. The body is the domain message.</response>
    /// <response code="404">No camera exists for that serial.</response>
    [HttpPost("speeding")]
    [ProducesResponseType(typeof(ViolationResponse), StatusCodes.Status201Created)]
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

    /// <summary>
    /// Maps a domain result to HTTP. Null means the event was not a violation.
    /// </summary>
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

/// <summary>Body for both violation posts. <c>plate</c> may be omitted.</summary>
public class RecordViolationRequest
{
    /// <summary>Camera serial, <c>CAM-###</c>. The camera must already be saved.</summary>
    public string DeviceSerial { get; set; } = string.Empty;

    /// <summary><c>Red</c>, <c>Yellow</c>, <c>Green</c>, or <c>AdvancedGreen</c>.</summary>
    public VehicleSignalState Signal { get; set; }

    public decimal? SpeedKph { get; set; }

    /// <summary>Optional plate text stored on the log.</summary>
    public string? Plate { get; set; }
}

/// <summary>Body returned when a violation log is stored. A 204 response has no body.</summary>
public class ViolationResponse
{
    public string DeviceSerial { get; set; } = string.Empty;

    /// <summary>UTC timestamp assigned when the log was recorded.</summary>
    public DateTimeOffset OccurredAt { get; set; }

    public ViolationType Type { get; set; }
    public string? Plate { get; set; }
    public decimal? SpeedKph { get; set; }
    public VehicleSignalState SignalAtTime { get; set; }
}
