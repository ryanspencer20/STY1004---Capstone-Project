using IoTPlatform.Application;
using IoTPlatform.Domain;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Api.Controllers;

/// <summary>
/// Signal timing rules. Route: <c>api/signal-rules</c>.
/// Create, read, update, and delete are keyed by location serial and approach.
/// The decision call does not save a new row.
/// </summary>
[ApiController]
[Route("api/signal-rules")]
public class SignalRulesController : ControllerBase
{
    private readonly IntersectionActions _intersectionActions;

    public SignalRulesController(IntersectionActions intersectionActions)
    {
        _intersectionActions = intersectionActions;
    }
    /// <summary>
    /// Saves a rule for one location and approach. The location must already exist.
    /// A second rule for the same approach is 409. Use PATCH to change a saved rule.
    /// </summary>
    /// <response code="201">The rule was stored.</response>
    /// <response code="400">A duration or the threshold was rejected. Every duration must be greater than zero.</response>
    /// <response code="404">The location does not exist.</response>
    /// <response code="409">A rule already exists for that location and approach.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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

    /// <summary>
    /// Returns every saved signal rule. An empty list is 200.
    /// </summary>
    /// <response code="200">All stored rules.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SignalRuleResponse>), StatusCodes.Status200OK)]
    public IActionResult GetAllSignalRules()
    {
        var items = _intersectionActions.GetAllRules()
            .Select(rule => new SignalRuleResponse
            {
                LocationSerial = rule.LocationSerial.Value,
                Approach = rule.Approach,
                MinGreenSeconds = rule.MinGreenSeconds,
                MaxGreenSeconds = rule.MaxGreenSeconds,
                YellowSeconds = rule.YellowSeconds,
                AdvancedGreenSeconds = rule.AdvancedGreenSeconds,
                CountOverrideThreshold = rule.CountOverrideThreshold,
                IsEnabled = rule.IsEnabled
            })
            .ToList();

        return Ok(items);
    }

    /// <summary>
    /// Returns the rule for one location and approach, for example <c>INT-002</c> and <c>NorthSouth</c>.
    /// </summary>
    /// <response code="200">The saved durations and threshold.</response>
    /// <response code="400">The serial failed <c>SerialNumber.Parse</c>.</response>
    /// <response code="404">No rule exists for that location and approach.</response>
    [HttpGet("{id}/{approach}")]
    [ProducesResponseType(typeof(SignalRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>
    /// Asks the saved rule whether the vehicle count overrides the phase, and what the next signal state is.
    /// <c>shouldOverride</c> comes from <c>SignalRule.ShouldOverride</c>. <c>nextState</c> comes from <c>SignalRule.NextState</c>.
    /// </summary>
    /// <response code="200">Both answers for the saved rule.</response>
    /// <response code="400">Elapsed time was negative, or another value was rejected.</response>
    /// <response code="404">No rule exists for that location and approach.</response>
    [HttpPost("{id}/{approach}/decision")]
    [ProducesResponseType(typeof(DecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DecideSignal(string id, Approach approach, [FromBody] DecisionRequest request)
    {
        try
        {
            var location = SerialNumber.Parse(id);
            var shouldOverride = _intersectionActions.EvaluateOverride(location, approach, request.VehicleCount);
            var nextState = _intersectionActions.EvaluateNextState(location, approach, request.CurrentState, request.ElapsedSeconds);
            return Ok(new DecisionResponse
            {
                LocationSerial = location.Value,
                Approach = approach,
                VehicleCount = request.VehicleCount,
                ShouldOverride = shouldOverride,
                NextState = nextState
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
    }
    /// <summary>
    /// Replaces the durations on an existing rule. The location and approach stay in the URL.
    /// <c>SignalRule.Create</c> validates the new values, then <c>Apply</c> writes the row.
    /// </summary>
    /// <response code="200">The updated rule.</response>
    /// <response code="400">A duration or the threshold was rejected.</response>
    /// <response code="404">The location or the rule does not exist.</response>
    [HttpPatch("{id}/{approach}")]
    [ProducesResponseType(typeof(SignalRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult UpdateSignalRule(string id, Approach approach, [FromBody] UpdateSignalRuleRequest request)
    {
        try
        {
            var location = SerialNumber.Parse(id);
            var rule = _intersectionActions.ExecuteUpdateRule(
                location,
                approach,
                request.MinGreenSeconds,
                request.MaxGreenSeconds,
                request.YellowSeconds,
                request.AdvancedGreenSeconds,
                request.CountOverrideThreshold,
                request.IsEnabled);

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
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(ex.Message);
        }
    }
    /// <summary>
    /// Removes the rule for one approach. The location, and a rule on the other approach, stay.
    /// </summary>
    /// <response code="204">The rule was removed. There is no body.</response>
    /// <response code="400">The serial failed <c>SerialNumber.Parse</c>.</response>
    /// <response code="404">The location or the rule does not exist.</response>
    [HttpDelete("{id}/{approach}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteSignalRule(string id, Approach approach)
    {
        try
        {
            var location = SerialNumber.Parse(id);
            _intersectionActions.ExecuteDeleteRule(location, approach);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(ex.Message);
        }
    }
}

/// <summary>Body for <c>POST /api/signal-rules</c>. Every duration must be greater than zero.</summary>
public class RegisterSignalRuleRequest
{
    /// <summary>Intersection serial, <c>INT-###</c>. The location must already be saved.</summary>
    public string LocationSerial { get; set; } = string.Empty;

    /// <summary><c>NorthSouth</c> or <c>EastWest</c>.</summary>
    public Approach Approach { get; set; }
    public int MinGreenSeconds { get; set; }
    public int MaxGreenSeconds { get; set; }
    public int YellowSeconds { get; set; }
    public int AdvancedGreenSeconds { get; set; }
    public int CountOverrideThreshold { get; set; }
    public bool IsEnabled { get; set; }
}
/// <summary>Body returned by GET and PATCH of one signal rule.</summary>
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

/// <summary>
/// Body for <c>PATCH /api/signal-rules/{id}/{approach}</c>.
/// The location and approach are in the URL, not in this body.
/// </summary>
public class UpdateSignalRuleRequest
{
    public int MinGreenSeconds { get; set; }
    public int MaxGreenSeconds { get; set; }
    public int YellowSeconds { get; set; }
    public int AdvancedGreenSeconds { get; set; }
    public int CountOverrideThreshold { get; set; }
    public bool IsEnabled { get; set; }
}

/// <summary>Body for <c>POST /api/signal-rules/{id}/{approach}/decision</c>.</summary>
public class DecisionRequest
{
    public int VehicleCount { get; set; }

    /// <summary><c>Red</c>, <c>Yellow</c>, <c>Green</c>, or <c>AdvancedGreen</c>.</summary>
    public VehicleSignalState CurrentState { get; set; }

    /// <summary>Seconds the current state has already been showing. Cannot be negative.</summary>
    public int ElapsedSeconds { get; set; }
}

/// <summary>Answers from the decision call. This call does not change the stored rule.</summary>
public class DecisionResponse
{
    public string LocationSerial { get; set; } = string.Empty;
    public Approach Approach { get; set; }
    public int VehicleCount { get; set; }
    public bool ShouldOverride { get; set; }
    public VehicleSignalState NextState { get; set; }
}
