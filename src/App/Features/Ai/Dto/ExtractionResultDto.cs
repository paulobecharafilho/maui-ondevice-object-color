namespace ObjectColor.Features.Ai.Dto;

/// <summary>An empty string means the value was not found. Both empty means the sentence or the answer was not understood.</summary>
public sealed record ExtractionResultDto(string Object, string Color)
{
    public static ExtractionResultDto Empty { get; } = new(string.Empty, string.Empty);
}
