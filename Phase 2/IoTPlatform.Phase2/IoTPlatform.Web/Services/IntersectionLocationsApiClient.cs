using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IoTPlatform.Web.Models;

namespace IoTPlatform.Web.Services;

// Typed HttpClient for /api/locations operations.
public class IntersectionLocationsApiClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _apiClient;

    public IntersectionLocationsApiClient(HttpClient apiClient)
    {
        _apiClient = apiClient;
    }

    // POST /api/locations -> 201 Created.
    public async Task<(bool Success, string? ErrorMessage)> CreateLocationAsync(
        IntersectionLocationViewModel location)
    {
        var request = new RegisterIntersectionRequest
        {
            LocationSerial = location.LocationSerial,
            Name = location.Name,
            Latitude = location.Latitude,
            Longitude = location.Longitude
        };

        var response = await _apiClient.PostAsJsonAsync(
            "api/locations",
            request,
            SerializerOptions);

        if (response.StatusCode == HttpStatusCode.Created || response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var errorText = await response.Content.ReadAsStringAsync();
        var message = string.IsNullOrWhiteSpace(errorText)
            ? $"API returned {(int)response.StatusCode} ({response.ReasonPhrase})."
            : errorText;

        return (false, message);
    }

    // GET /api/locations -> list of mapped ViewModels.
    public async Task<IReadOnlyList<IntersectionLocationViewModel>> GetAllLocationsAsync()
    {
        var response = await _apiClient.GetAsync("api/locations");
        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<List<IntersectionResponse>>(SerializerOptions);

        if (payload is null || payload.Count == 0)
        {
            return Array.Empty<IntersectionLocationViewModel>();
        }

        return payload.Select(item => new IntersectionLocationViewModel
        {
            LocationSerial = item.LocationSerial,
            Name = item.Name,
            Latitude = item.Latitude,
            Longitude = item.Longitude
        }).ToList();
    }

    // GET /api/locations/{id} -> mapped ViewModel or null on 404.
    public async Task<IntersectionLocationViewModel?> GetLocationAsync(string locationSerial)
    {
        var encodedSerial = Uri.EscapeDataString(locationSerial);
        var response = await _apiClient.GetAsync($"api/locations/{encodedSerial}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<IntersectionResponse>(SerializerOptions);

        if (payload is null)
        {
            return null;
        }

        return new IntersectionLocationViewModel
        {
            LocationSerial = payload.LocationSerial,
            Name = payload.Name,
            Latitude = payload.Latitude,
            Longitude = payload.Longitude
        };
    }
}

public class RegisterIntersectionRequest
{
    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }
}

public class IntersectionResponse
{
    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("northSouthVehicle")]
    public string? NorthSouthVehicle { get; set; }

    [JsonPropertyName("eastWestVehicle")]
    public string? EastWestVehicle { get; set; }
}