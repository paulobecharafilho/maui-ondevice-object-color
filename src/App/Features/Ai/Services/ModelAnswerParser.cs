using System.Text;
using System.Text.Json;
using ObjectColor.Features.Ai.Models;

namespace ObjectColor.Features.Ai.Services;

/// <summary>Model output is untrusted text: reads the first valid JSON object in it and ignores the rest.</summary>
internal static class ModelAnswerParser
{
    public static ExtractedFields Parse(string answer)
    {
        var utf8 = Encoding.UTF8.GetBytes(answer);
        for (var start = Array.IndexOf(utf8, (byte)'{'); start >= 0; start = Array.IndexOf(utf8, (byte)'{', start + 1))
        {
            try
            {
                var reader = new Utf8JsonReader(utf8.AsSpan(start));
                using var document = JsonDocument.ParseValue(ref reader);

                return new ExtractedFields(Text(document.RootElement, "object"), Text(document.RootElement, "color"));
            }
            catch (JsonException)
            {
                // Not an object from this brace; try the next one.
            }
        }

        return ExtractedFields.Empty;
    }

    private static string Text(JsonElement json, string name)
    {
        try
        {
            return json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()!
                : string.Empty;
        }
        catch (InvalidOperationException)
        {
            // An escaped lone surrogate is valid JSON syntax but not readable text.
            return string.Empty;
        }
    }
}
