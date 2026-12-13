using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IoTPlatform.Web.Models;

namespace IoTPlatform.Web.Services;

// Typed HttpClient for /api/devices operations.
public class IntersectionDevicesApiClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _apiClient;

    public IntersectionDevicesApiClient(HttpClient apiClient)
    {
        _apiClient = apiClient;
    }

    // POST /api/devices -> 201 Created.
    public async Task<(bool Success, string? ErrorMessage)> CreateDeviceAsync(
        IntersectionDeviceViewModel device)
    {
        var request = new RegisterDeviceRequest
        {
            DeviceSerial = device.DeviceSerial,
            LocationSerial = device.LocationSerial,
            Name = device.Name,
            FacingDirection = device.FacingDirection,
            FirmwareVersion = device.FirmwareVersion
        };

        var response = await _apiClient.PostAsJsonAsync(
            "api/devices",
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

    // GET /api/devices -> list of mapped ViewModels.
    public async Task<IReadOnlyList<IntersectionDeviceViewModel>> GetAllDevicesAsync()
    {
        var response = await _apiClient.GetAsync("api/devices");
        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<List<DeviceResponse>>(SerializerOptions);

        if (payload is null || payload.Count == 0)
        {
            return Array.Empty<IntersectionDeviceViewModel>();
        }

        return payload.Select(item => new IntersectionDeviceViewModel
        {
            DeviceSerial = item.DeviceSerial,
            LocationSerial = item.LocationSerial,
            Name = item.Name,
            FacingDirection = item.FacingDirection,
            FirmwareVersion = item.FirmwareVersion,
            Status = item.Status
        }).ToList();
    }

    // GET /api/devices/{id} -> mapped ViewModel or null on 404.
    public async Task<IntersectionDeviceViewModel?> GetDeviceAsync(string deviceSerial)
    {
        var encodedSerial = Uri.EscapeDataString(deviceSerial);
        var response = await _apiClient.GetAsync($"api/devices/{encodedSerial}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<DeviceResponse>(SerializerOptions);

        if (payload is null)
        {
            return null;
        }

        return new IntersectionDeviceViewModel
        {
            DeviceSerial = payload.DeviceSerial,
            LocationSerial = payload.LocationSerial,
            Name = payload.Name,
            FacingDirection = payload.FacingDirection,
            FirmwareVersion = payload.FirmwareVersion,
            Status = payload.Status
        };
    }
}

public class RegisterDeviceRequest
{
    [JsonPropertyName("deviceSerial")]
    public string DeviceSerial { get; set; } = string.Empty;

    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("facingDirection")]
    public string FacingDirection { get; set; } = string.Empty;

    [JsonPropertyName("firmwareVersion")]
    public string FirmwareVersion { get; set; } = string.Empty;
}

public class DeviceResponse
{
    [JsonPropertyName("deviceSerial")]
    public string DeviceSerial { get; set; } = string.Empty;

    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("facingDirection")]
    public string FacingDirection { get; set; } = string.Empty;

    [JsonPropertyName("firmwareVersion")]
    public string FirmwareVersion { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}