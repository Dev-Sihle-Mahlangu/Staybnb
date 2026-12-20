using System.Text.Json;

namespace Staybnb.Web.Services;

/// <summary>Typed view of CheckInProcess.StepsJson.</summary>
public class CheckInProcessSteps
{
    public List<string> Rules { get; set; } = new();
    public List<string> RequiredDocuments { get; set; } = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static CheckInProcessSteps Default() => new()
    {
        Rules = new List<string>
        {
            "Check-in is from 14:00 and check-out is by 10:00.",
            "No smoking inside the property.",
            "No parties or events. Please respect the neighbours and quiet hours (22:00 - 07:00).",
            "Only the guests named on the booking may stay overnight."
        },
        RequiredDocuments = new List<string> { "ID or Passport" }
    };

    public static CheckInProcessSteps Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new CheckInProcessSteps();
        try
        {
            return JsonSerializer.Deserialize<CheckInProcessSteps>(json, Options) ?? new CheckInProcessSteps();
        }
        catch (JsonException)
        {
            return new CheckInProcessSteps();
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Splits a multi-line textarea value into trimmed, non-empty, de-duplicated lines.</summary>
    public static List<string> SplitLines(string? text, int maxItems = 20, int maxLength = 200) =>
        (text ?? string.Empty)
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => l.Length > maxLength ? l[..maxLength] : l)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(maxItems)
            .ToList();
}
