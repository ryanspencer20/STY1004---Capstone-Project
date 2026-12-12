using IoTPlatform.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Web.Controllers;

public class SignalParametersController : Controller
{
    public IActionResult Index()
    {
        return View(GetSampleParameters());
    }

    [HttpGet]
    public IActionResult Edit(string locationSerial, string approach)
    {
        var parameters = GetSampleParameters().Find(item => item.LocationSerial == locationSerial && item.Approach == approach);

        if (parameters == null)
        {
            return NotFound();
        }

        return View(parameters);
    }

    [HttpGet]
    public IActionResult Details(string locationSerial, string approach)
    {
        var parameters = GetSampleParameters().Find(item => item.LocationSerial == locationSerial && item.Approach == approach);

        if (parameters == null)
        {
            return NotFound();
        }

        return View(parameters);
    }

    [HttpGet]
    public IActionResult Delete(string locationSerial, string approach)
    {
        var parameters = GetSampleParameters().Find(item => item.LocationSerial == locationSerial && item.Approach == approach);

        if (parameters == null)
        {
            return NotFound();
        }

        return View(parameters);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(SignalParameters parameters)
    {
        if (parameters.MinGreenSeconds > parameters.MaxGreenSeconds)
        {
            ModelState.AddModelError(nameof(parameters.MinGreenSeconds),
                "Minimum green cannot be greater than maximum green.");
        }

        if (!ModelState.IsValid)
        {
            return View(parameters);
        }

        ViewData["StatusMessage"] = "The form passed validation. Changes have not been saved.";
        return View(parameters);
    }

    private static List<SignalParameters> GetSampleParameters()
    {
        return new List<SignalParameters>
    {
        new SignalParameters
        {
            LocationSerial = "INT-001",
            Approach = "NorthSouth",
            MinGreenSeconds = 20,
            MaxGreenSeconds = 45,
            CountOverrideThreshold = 10,
            AdvancedGreenSeconds = 5,
            YellowSeconds = 4,
            IsEnabled = true
        }
    };
    }
    [HttpGet]
    public IActionResult Create()
    {
        return View(new SignalParameters());
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(SignalParameters parameters)
    {
        if (parameters.MinGreenSeconds > parameters.MaxGreenSeconds)
        {
            ModelState.AddModelError(nameof(parameters.MinGreenSeconds),
                "Minimum green cannot be greater than maximum green.");
        }

        if (!ModelState.IsValid)
        {
            return View(parameters);
        }

        ViewData["StatusMessage"] = "The form passed validation. Saving will be available when the API is connected.";

        return View(parameters);
    }
}