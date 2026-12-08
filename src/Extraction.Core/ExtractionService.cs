namespace Extraction.Core;

public sealed class ExtractionService(ITextGenerator generator) : IExtractionService
{
    /// <summary>The feature takes a short sentence; longer text is not understood and never reaches the model.</summary>
    public const int MaxSentenceLength = 500;

    public async Task<ExtractionResult> ExtractAsync(string sentence, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = sentence.Trim();
        if (text.Length is 0 or > MaxSentenceLength)
        {
            return ExtractionResult.Empty;
        }

        var answer = await generator.GenerateAsync(ExtractionPrompt.For(text), cancellationToken).ConfigureAwait(false);
        var parsed = ModelAnswerParser.Parse(answer);

        var color = Grounding.Ground(parsed.Color, text);

        return new ExtractionResult(
            Grounding.Ground(parsed.Object, text),
            ColorNames.EndsInColorName(color) ? color : string.Empty);
    }
}
