using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

[ApiController]
[Route("api/signal-rules")]
public class SignalRulesController : ControllerBase
{
    // Dependency injection for the IntersectionActions class
    private readonly IntersectionActions _intersectionActions;
    // Constructor for the SignalRulesController to inject the IntersectionActions class
    // The IntersectionActions class is used to create a new signal rule
    public SignalRulesController(IntersectionActions intersectionActions)
    {
        _intersectionActions = intersectionActions;
    }
    // CreateSignalRule method for the POST request to create a new signal rule
    [HttpPost]
    public IActionResult CreateSignalRule([FromBody] RegisterSignalRuleRequest request)
    {
        try
        {
            var location = SerialNumber.Parse(request.LocationSerial);
            _intersectionActions.ExecuteCreateRule(
                location,
                request.Approach,
                request.MinGreenSeconds,
                request.MaxGreenSeconds,
                request.YellowSeconds,
                request.AdvancedGreenSeconds,
                request.CountOverrideThreshold,
                request.IsEnabled);

            return CreatedAtAction(
                nameof(GetSignalRule),
                new { id = location.Value, approach = request.Approach },
                null);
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
            return Conflict(ex.Message);
        }
    }
    // GetSignalRule method for the GET request to get a signal rule by location and approach
    [HttpGet("{id}/{approach}")]
    public IActionResult GetSignalRule(string id, Approach approach)
    {
        try
        {
            var location = SerialNumber.Parse(id);
            var rule = _intersectionActions.GetRule(location, approach);
            return Ok(new SignalRuleResponse
            {
                LocationSerial = rule.LocationSerial.Value,
                Approach = rule.Approach,
                MinGreenSeconds = rule.MinGreenSeconds,
                MaxGreenSeconds = rule.MaxGreenSeconds,
                YellowSeconds = rule.YellowSeconds,
                AdvancedGreenSeconds = rule.AdvancedGreenSeconds,
                CountOverrideThreshold = rule.CountOverrideThreshold,
                IsEnabled = rule.IsEnabled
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

// RegisterSignalRuleRequest class for the POST request
public class RegisterSignalRuleRequest
{
    public string LocationSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int MinGreenSeconds { get; set; }
    public int MaxGreenSeconds { get; set; }
    public int YellowSeconds { get; set; }
    public int AdvancedGreenSeconds { get; set; }
    public int CountOverrideThreshold { get; set; }
    public bool IsEnabled { get; set; }
}
// SignalRuleResponse class for the GET request
public class SignalRuleResponse
{
    public string LocationSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int MinGreenSeconds { get; set; }
    public int MaxGreenSeconds { get; set; }
    public int YellowSeconds { get; set; }
    public int AdvancedGreenSeconds { get; set; }
    public int CountOverrideThreshold { get; set; }
    public bool IsEnabled { get; set; }
}
