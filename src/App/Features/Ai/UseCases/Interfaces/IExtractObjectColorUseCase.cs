using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Exceptions;

namespace ObjectColor.Features.Ai.UseCases.Interfaces;

public interface IExtractObjectColorUseCase
{
    /// <summary>The feature takes a short sentence; longer text is not understood and never reaches the model.</summary>
    const int MaxSentenceLength = 500;

    /// <summary>Extracts the object and color named in the sentence the user typed.</summary>
    /// <exception cref="ModelFilesMissingException">The model has not been provided on this device.</exception>
    /// <exception cref="OperationCanceledException"/>
    Task<ExtractionResultDto> ExecuteAsync(string sentence, CancellationToken cancellationToken = default);
}
