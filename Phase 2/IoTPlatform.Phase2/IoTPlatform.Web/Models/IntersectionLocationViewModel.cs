using System.ComponentModel.DataAnnotations;

namespace IoTPlatform.Web.Models
{
    public class IntersectionLocationViewModel
    {
        [Required(ErrorMessage = "Intersection serial number is required.")]
        [RegularExpression(@"^INT-[0-9]{3}$",
            ErrorMessage = "Use an intersection serial like INT-001.")]
        public string LocationSerial { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        [Range(-90.0, 90.0, ErrorMessage = "Latitude must be between -90 and 90.")]
        public double Latitude { get; set; }
        [Range(-180.0, 180.0, ErrorMessage = "Longitude must be between -180 and 180.")]
        public double Longitude { get; set; }
    }
}
