using System.ComponentModel.DataAnnotations;

namespace IoTPlatform.Web.Models;

public class SignalParameters
{
    [Required]
    [RegularExpression(@"^INT-[0-9]{3}$", ErrorMessage = "Enter a serial number like INT-001.")]
    [Display(Name = "Intersection serial number")]
    public string LocationSerial { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^(NorthSouth|EastWest)$", ErrorMessage = "Choose NorthSouth or EastWest.")]
    public string Approach { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    [Display(Name = "Minimum green (seconds)")]
    public int MinGreenSeconds { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    [Display(Name = "Maximum green (seconds)")]
    public int MaxGreenSeconds { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a count of at least 1.")]
    [Display(Name = "Vehicle count override threshold")]
    public int CountOverrideThreshold { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    [Display(Name = "Yellow duration (seconds)")]
    public int YellowSeconds { get; set; }

    [Display(Name = "Advanced green duration (seconds)")]
    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    public int AdvancedGreenSeconds { get; set; }

    [Display(Name = "Enabled")]
    public bool IsEnabled { get; set; } = true;
}