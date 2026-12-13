using IoTPlatform.Web.Models;
using IoTPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IoTPlatform.Web.Controllers
{
    public class IntersectionLocationsController : Controller
    {
        private readonly IntersectionLocationsApiClient _locationsClient;

        public IntersectionLocationsController(IntersectionLocationsApiClient locationsClient)
        {
            _locationsClient = locationsClient;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var locations = await _locationsClient.GetAllLocationsAsync();
                return View(locations.ToList());
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not load intersection locations from the API: {ex.Message}");
                return View("Error");
            }
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new IntersectionLocationViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(IntersectionLocationViewModel location)
        {
            if (!ModelState.IsValid)
            {
                return View(location);
            }

            try
            {
                var (success, errorMessage) = await _locationsClient.CreateLocationAsync(location);

                if (success)
                {
                    ViewData["StatusMessage"] =
                        $"Location '{location.LocationSerial}' was registered with the API.";
                    ModelState.Clear();
                    return View(new IntersectionLocationViewModel());
                }

                ModelState.AddModelError(
                    string.Empty,
                    errorMessage ?? "Unable to save intersection location.");
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not reach the API: {ex.Message}");
            }

            return View(location);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string locationSerial)
        {
            if (string.IsNullOrWhiteSpace(locationSerial))
            {
                return BadRequest();
            }

            try
            {
                var location = await _locationsClient.GetLocationAsync(locationSerial);

                if (location == null)
                {
                    return NotFound();
                }

                return View(location);
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Could not load intersection location from the API: {ex.Message}");
                return View("Error");
            }
        }
    }
}