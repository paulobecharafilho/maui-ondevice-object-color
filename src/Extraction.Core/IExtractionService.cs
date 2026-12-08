namespace Extraction.Core;

public interface IExtractionService
{
    /// <summary>Extracts the object and color named in the sentence. Values never come from outside the sentence.</summary>
    /// <exception cref="ModelFilesMissingException">The model has not been provided on this device.</exception>
    /// <exception cref="OperationCanceledException"/>
    Task<ExtractionResult> ExtractAsync(string sentence, CancellationToken cancellationToken = default);
}
