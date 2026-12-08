namespace Extraction.Core;

/// <summary>An empty string means the value was not found. Both empty means the sentence or the answer was not understood.</summary>
public sealed record ExtractionResult(string Object, string Color)
{
    public static ExtractionResult Empty { get; } = new(string.Empty, string.Empty);
}
