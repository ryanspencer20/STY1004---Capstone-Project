using IoTPlatform.Web.Models;
using IoTPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Web.Controllers;

public class SignalParametersController : Controller
{
    private readonly SignalRulesApiClient _apiClient;

    public SignalParametersController(SignalRulesApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    // Displays stored rule parameters; optionally looks up one key pair.
    public async Task<IActionResult> Index(
        string? locationSerial = null,
        string? approach = null)
    {
        var items = new List<SignalParameters>();

        if (!string.IsNullOrWhiteSpace(locationSerial)
            && !string.IsNullOrWhiteSpace(approach)
            && Enum.TryParse<RuleApproach>(
                approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            var rule = await _apiClient.GetRuleAsync(
                locationSerial,
                parsedApproach);

            if (rule != null)
            {
                items.Add(MapToViewModel(rule));
            }

            return View(items);
        }

        string[] knownLocations = ["INT-001"];
        RuleApproach[] approaches = [RuleApproach.NorthSouth, RuleApproach.EastWest];

        foreach (var serial in knownLocations)
        {
            foreach (var ruleApproach in approaches)
            {
                var rule = await _apiClient.GetRuleAsync(serial, ruleApproach);
                if (rule != null)
                {
                    items.Add(MapToViewModel(rule));
                }
            }
        }

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        string locationSerial,
        string approach)
    {
        if (string.IsNullOrWhiteSpace(locationSerial)
            || !Enum.TryParse<RuleApproach>(
                approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            return BadRequest();
        }

        var rule = await _apiClient.GetRuleAsync(
            locationSerial,
            parsedApproach);

        if (rule == null)
        {
            return NotFound();
        }

        return View(MapToViewModel(rule));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SignalParameters());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SignalParameters parameters)
    {
        if (!Enum.TryParse<RuleApproach>(
                parameters.Approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            ModelState.AddModelError(
                nameof(parameters.Approach),
                "Invalid approach value.");
        }

        if (!ModelState.IsValid)
        {
            return View(parameters);
        }

        var request = new RegisterSignalRuleRequest
        {
            LocationSerial = parameters.LocationSerial,
            Approach = parsedApproach,
            MinGreenSeconds = parameters.MinGreenSeconds,
            MaxGreenSeconds = parameters.MaxGreenSeconds,
            YellowSeconds = parameters.YellowSeconds,
            AdvancedGreenSeconds = parameters.AdvancedGreenSeconds,
            CountOverrideThreshold = parameters.CountOverrideThreshold,
            IsEnabled = parameters.IsEnabled
        };

        var created = await _apiClient.CreateRuleAsync(request);
        if (!created)
        {
            ViewData["StatusMessage"] =
                "The API rejected or could not store the signal rule.";
            return View(parameters);
        }

        return RedirectToAction(
            nameof(Index),
            new
            {
                locationSerial = parameters.LocationSerial,
                approach = parsedApproach.ToString()
            });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        string locationSerial,
        string approach)
    {
        if (string.IsNullOrWhiteSpace(locationSerial)
            || !Enum.TryParse<RuleApproach>(
                approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            return BadRequest();
        }

        var rule = await _apiClient.GetRuleAsync(
            locationSerial,
            parsedApproach);

        if (rule == null)
        {
            return NotFound();
        }

        return View(MapToViewModel(rule));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SignalParameters parameters)
    {
        if (!Enum.TryParse<RuleApproach>(
                parameters.Approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            ModelState.AddModelError(
                nameof(parameters.Approach),
                "Invalid approach value.");
        }

        if (!ModelState.IsValid)
        {
            return View(parameters);
        }

        var request = new UpdateSignalRuleRequest
        {
            MinGreenSeconds = parameters.MinGreenSeconds,
            MaxGreenSeconds = parameters.MaxGreenSeconds,
            YellowSeconds = parameters.YellowSeconds,
            AdvancedGreenSeconds = parameters.AdvancedGreenSeconds,
            CountOverrideThreshold = parameters.CountOverrideThreshold,
            IsEnabled = parameters.IsEnabled
        };

        var updated = await _apiClient.UpdateRuleAsync(
            parameters.LocationSerial,
            parsedApproach,
            request);

        if (updated == null)
        {
            ViewData["StatusMessage"] =
                "The API rejected or could not update the signal rule.";
            return View(parameters);
        }

        return RedirectToAction(
            nameof(Index),
            new
            {
                locationSerial = parameters.LocationSerial,
                approach = parsedApproach.ToString()
            });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(
        string locationSerial,
        string approach)
    {
        if (string.IsNullOrWhiteSpace(locationSerial)
            || !Enum.TryParse<RuleApproach>(
                approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            return BadRequest();
        }

        var rule = await _apiClient.GetRuleAsync(
            locationSerial,
            parsedApproach);

        if (rule == null)
        {
            return NotFound();
        }

        return View(MapToViewModel(rule));
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        string locationSerial,
        string approach)
    {
        if (string.IsNullOrWhiteSpace(locationSerial)
            || !Enum.TryParse<RuleApproach>(
                approach,
                ignoreCase: true,
                out var parsedApproach))
        {
            return BadRequest();
        }

        var deleted = await _apiClient.DeleteRuleAsync(
            locationSerial,
            parsedApproach);

        if (!deleted)
        {
            ViewData["StatusMessage"] =
                "The API could not delete the signal rule.";

            var existing = await _apiClient.GetRuleAsync(
                locationSerial,
                parsedApproach);

            return View(
                "Delete",
                existing != null
                    ? MapToViewModel(existing)
                    : new SignalParameters
                    {
                        LocationSerial = locationSerial,
                        Approach = approach
                    });
        }

        return RedirectToAction(nameof(Index));
    }

    private static SignalParameters MapToViewModel(SignalRuleResponse rule)
    {
        return new SignalParameters
        {
            LocationSerial = rule.LocationSerial,
            Approach = rule.Approach.ToString(),
            MinGreenSeconds = rule.MinGreenSeconds,
            MaxGreenSeconds = rule.MaxGreenSeconds,
            YellowSeconds = rule.YellowSeconds,
            AdvancedGreenSeconds = rule.AdvancedGreenSeconds,
            CountOverrideThreshold = rule.CountOverrideThreshold,
            IsEnabled = rule.IsEnabled
        };
    }
}