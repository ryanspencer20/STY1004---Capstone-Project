using System.ComponentModel.DataAnnotations;

namespace IoTPlatform.Web.Models;

public class SignalParameters
{
    [Required]
    [Display(Name = "Intersection serial number")]
    public string LocationSerial { get; set; } = string.Empty;

    [Required]
    public string Approach { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    [Display(Name = "Green duration (seconds)")]
    public int GreenSeconds { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a duration of at least 1 second.")]
    [Display(Name = "Yellow duration (seconds)")]
    public int YellowSeconds { get; set; }

    [Display(Name = "Advanced green duration (seconds)")]
    [Range(0, int.MaxValue, ErrorMessage = "Enter 0 to turn it off, or a positive duration.")]
    public int AdvancedGreenSeconds { get; set; } = 0;

    [Display(Name = "Enabled")]
    public bool IsEnabled { get; set; } = true;
}