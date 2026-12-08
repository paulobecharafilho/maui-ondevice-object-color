namespace ObjectColor.Features.Ai.Models;

/// <summary>The two values read from a model answer. An empty string means the value was not found.</summary>
internal sealed record ExtractedFields(string Object, string Color)
{
    public static ExtractedFields Empty { get; } = new(string.Empty, string.Empty);

    /// <summary>Keeps only values written in the sentence, and a color only when it ends in a known color name.</summary>
    public ExtractedFields SupportedBy(string sentence)
    {
        var color = Grounding.Ground(Color, sentence);

        return new ExtractedFields(
            Grounding.Ground(Object, sentence),
            ColorNames.EndsInColorName(color) ? color : string.Empty);
    }
}
