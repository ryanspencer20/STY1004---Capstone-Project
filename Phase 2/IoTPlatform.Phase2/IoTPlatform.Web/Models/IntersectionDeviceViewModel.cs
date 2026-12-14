using System.ComponentModel.DataAnnotations;
namespace IoTPlatform.Web.Models
{
    public class IntersectionDeviceViewModel
    {
        [Required(ErrorMessage = "Camera serial number is required.")]
        [RegularExpression(@"^CAM-[0-9]{3}$",
            ErrorMessage = "Use a camera serial like CAM-001.")]
        public string DeviceSerial { get; set; } = string.Empty;
        [Required(ErrorMessage = "Intersection serial number is required.")]
        [RegularExpression(@"^INT-[0-9]{3}$",
            ErrorMessage = "Use an intersection serial like INT-001.")]
        public string LocationSerial { get; set; } = string.Empty;
        [Required(ErrorMessage = "Device name is required.")]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = "Facing direction is required.")]
        [RegularExpression(@"^(North|South|East|West)$",
            ErrorMessage = "Choose North, South, East, or West.")]
        public string FacingDirection { get; set; } = string.Empty;
        [Required(ErrorMessage = "Firmware version is required.")]
        public string FirmwareVersion { get; set; } = string.Empty;
        public string? Status { get; set; }
    }
}
