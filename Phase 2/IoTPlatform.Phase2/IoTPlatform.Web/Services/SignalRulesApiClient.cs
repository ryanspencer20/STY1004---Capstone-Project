using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IoTPlatform.Web.Services;

// Typed HttpClient for /api/signal-rules parameter operations.
public class SignalRulesApiClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _apiClient;

    public SignalRulesApiClient(HttpClient apiClient)
    {
        _apiClient = apiClient;
    }

    // POST /api/signal-rules -> 201 Created.
    public async Task<bool> CreateRuleAsync(RegisterSignalRuleRequest request)
    {
        var response = await _apiClient
            .PostAsJsonAsync("api/signal-rules", request, SerializerOptions);

        return response.StatusCode == HttpStatusCode.Created
            || response.IsSuccessStatusCode;
    }

    // GET /api/signal-rules/{id}/{approach} -> 200 OK or null on 404.
    public async Task<SignalRuleResponse?> GetRuleAsync(
        string locationSerial,
        RuleApproach approach)
    {
        var encodedSerial = Uri.EscapeDataString(locationSerial);
        var route = $"api/signal-rules/{encodedSerial}/{approach}";

        var response = await _apiClient.GetAsync(route);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SignalRuleResponse>(SerializerOptions);
    }

    // GET /api/signal-rules -> 200 OK list of all signal rules.
    public async Task<List<SignalRuleResponse>> GetAllRulesAsync()
        {
            var response = await _apiClient.GetAsync("api/signal-rules");
            response.EnsureSuccessStatusCode();

            var rules = await response.Content
               .ReadFromJsonAsync<List<SignalRuleResponse>>(SerializerOptions);

          return rules ?? [];
        }

    // PATCH /api/signal-rules/{id}/{approach} -> updated rule or null on 404.
    public async Task<SignalRuleResponse?> UpdateRuleAsync(
        string locationSerial,
        RuleApproach approach,
        UpdateSignalRuleRequest request)
    {
        var encodedSerial = Uri.EscapeDataString(locationSerial);
        var route = $"api/signal-rules/{encodedSerial}/{approach}";

        var response = await _apiClient.PatchAsJsonAsync(route, request, SerializerOptions);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SignalRuleResponse>(SerializerOptions);
    }

    // DELETE /api/signal-rules/{id}/{approach} -> true on success.
    public async Task<bool> DeleteRuleAsync(
        string locationSerial,
        RuleApproach approach)
    {
        var encodedSerial = Uri.EscapeDataString(locationSerial);
        var route = $"api/signal-rules/{encodedSerial}/{approach}";

        var response = await _apiClient.DeleteAsync(route);
        return response.IsSuccessStatusCode;
    }
}

public enum RuleApproach
{
    NorthSouth = 0,
    EastWest = 1
}

public class RegisterSignalRuleRequest
{
    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("approach")]
    public RuleApproach Approach { get; set; }

    [JsonPropertyName("minGreenSeconds")]
    public int MinGreenSeconds { get; set; }

    [JsonPropertyName("maxGreenSeconds")]
    public int MaxGreenSeconds { get; set; }

    [JsonPropertyName("yellowSeconds")]
    public int YellowSeconds { get; set; }

    [JsonPropertyName("advancedGreenSeconds")]
    public int AdvancedGreenSeconds { get; set; }

    [JsonPropertyName("countOverrideThreshold")]
    public int CountOverrideThreshold { get; set; }

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }
}

public class SignalRuleResponse
{
    [JsonPropertyName("locationSerial")]
    public string LocationSerial { get; set; } = string.Empty;

    [JsonPropertyName("approach")]
    public RuleApproach Approach { get; set; }

    [JsonPropertyName("minGreenSeconds")]
    public int MinGreenSeconds { get; set; }

    [JsonPropertyName("maxGreenSeconds")]
    public int MaxGreenSeconds { get; set; }

    [JsonPropertyName("yellowSeconds")]
    public int YellowSeconds { get; set; }

    [JsonPropertyName("advancedGreenSeconds")]
    public int AdvancedGreenSeconds { get; set; }

    [JsonPropertyName("countOverrideThreshold")]
    public int CountOverrideThreshold { get; set; }

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }
}

public class UpdateSignalRuleRequest
{
    [JsonPropertyName("minGreenSeconds")]
    public int MinGreenSeconds { get; set; }

    [JsonPropertyName("maxGreenSeconds")]
    public int MaxGreenSeconds { get; set; }

    [JsonPropertyName("yellowSeconds")]
    public int YellowSeconds { get; set; }

    [JsonPropertyName("advancedGreenSeconds")]
    public int AdvancedGreenSeconds { get; set; }

    [JsonPropertyName("countOverrideThreshold")]
    public int CountOverrideThreshold { get; set; }

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }
}