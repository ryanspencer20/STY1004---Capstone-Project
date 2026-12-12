using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/locations")]
public class IntersectionsController : ControllerBase
{
    private readonly IntersectionActions _intersectionActions;

    public IntersectionsController(IntersectionActions intersectionActions)
    {
        _intersectionActions = intersectionActions;
    }

    [HttpPost]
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

    [HttpGet("{id}")]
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
// RegisterIntersectionRequest class for the POST request
public class RegisterIntersectionRequest
{
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
// IntersectionResponse class for the GET request
public class IntersectionResponse
{
    public string LocationSerial { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public VehicleSignalState NorthSouthVehicle { get; set; }
    public VehicleSignalState EastWestVehicle { get; set; }
}
