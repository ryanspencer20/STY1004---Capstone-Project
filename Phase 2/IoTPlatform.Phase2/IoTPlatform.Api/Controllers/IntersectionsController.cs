using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Intersections. The route is <c>api/locations</c> even though the class name is Intersections.
/// A new location starts with both vehicle approaches on <c>Red</c>.
/// </summary>
[ApiController]
[Route("api/locations")]
public class IntersectionsController : ControllerBase
{
    private readonly IntersectionActions _intersectionActions;

    public IntersectionsController(IntersectionActions intersectionActions)
    {
        _intersectionActions = intersectionActions;
    }

    /// <summary>
    /// Saves an intersection through <c>IntersectionActions.ExecuteRegisterLocation</c>.
    /// </summary>
    /// <response code="201">The location was stored.</response>
    /// <response code="400">The serial or name was rejected. The body is the domain message.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CreateIntersection([FromBody] RegisterIntersectionRequest request)
    {
        try
        {
            var serial = SerialNumber.Parse(request.LocationSerial);
            _intersectionActions.ExecuteRegisterLocation(
                serial, request.Name, request.Latitude, request.Longitude);

            return CreatedAtAction(nameof(GetIntersection), new { id = serial.Value }, null);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Returns all intersections.
    /// </summary>
    /// <response code="200">All stored locations and their current vehicle signals.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<IntersectionResponse>), StatusCodes.Status200OK)]
    public IActionResult GetAllIntersections()
    {
        var items = _intersectionActions.GetAllLocations()
            .Select(location => new IntersectionResponse
            {
                LocationSerial = location.LocationSerial.Value,
                Name = location.LocationName,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                NorthSouthVehicle = location.NorthSouthVehicle,
                EastWestVehicle = location.EastWestVehicle
            })
            .ToList();

        return Ok(items);
    }

    /// <summary>
    /// Returns one intersection by serial, for example <c>INT-002</c>.
    /// </summary>
    /// <response code="200">The location and the current vehicle signal on each approach.</response>
    /// <response code="400">The serial failed <c>SerialNumber.Parse</c>.</response>
    /// <response code="404">No location exists for that serial.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(IntersectionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetIntersection(string id)
    {
        try
        {
            var serial = SerialNumber.Parse(id);
            var location = _intersectionActions.GetLocationBySerialNumber(serial);
            return Ok(new IntersectionResponse
            {
                LocationSerial = location.LocationSerial.Value,
                Name = location.LocationName,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                NorthSouthVehicle = location.NorthSouthVehicle,
                EastWestVehicle = location.EastWestVehicle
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

/// <summary>Body for <c>POST /api/locations</c>.</summary>
public class RegisterIntersectionRequest
{
    /// <summary>Intersection serial, <c>INT-###</c>.</summary>
    public string LocationSerial { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

/// <summary>Body returned by <c>GET /api/locations/{id}</c>.</summary>
public class IntersectionResponse
{
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>Vehicle signal on the north-south approach. A new location is <c>Red</c>.</summary>
    public VehicleSignalState NorthSouthVehicle { get; set; }

    /// <summary>Vehicle signal on the east-west approach. A new location is <c>Red</c>.</summary>
    public VehicleSignalState EastWestVehicle { get; set; }
}
