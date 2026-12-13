using IoTPlatform.Web.Models;
using IoTPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Web.Controllers
{
    public class IntersectionDevicesController : Controller
    {
        private readonly IntersectionDevicesApiClient _devicesClient;

        public IntersectionDevicesController(IntersectionDevicesApiClient devicesClient)
        {
            _devicesClient = devicesClient;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new IntersectionDeviceViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(IntersectionDeviceViewModel device)
        {
            if (!ModelState.IsValid)
            {
                return View(device);
            }

            try
            {
                var (success, errorMessage) = await _devicesClient.CreateDeviceAsync(device);

                if (success)
                {
                    ViewData["StatusMessage"] =
                        $"Device '{device.DeviceSerial}' was registered with the API.";
                    ModelState.Clear();
                    return View(new IntersectionDeviceViewModel());
                }

                ModelState.AddModelError(
                    string.Empty,
                    errorMessage ?? "Unable to save intersection device.");
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not reach the API: {ex.Message}");
            }

            return View(device);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var devices = await _devicesClient.GetAllDevicesAsync();
                return View(devices.ToList());
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not load intersection devices from the API: {ex.Message}");
                return View("Error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(string deviceSerial)
        {
            if (string.IsNullOrWhiteSpace(deviceSerial))
            {
                return BadRequest();
            }

            try
            {
                var device = await _devicesClient.GetDeviceAsync(deviceSerial);

                if (device == null)
                {
                    return NotFound();
                }

                return View(device);
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not load intersection device from the API: {ex.Message}");
                return View("Error");
            }
        }
    }
}