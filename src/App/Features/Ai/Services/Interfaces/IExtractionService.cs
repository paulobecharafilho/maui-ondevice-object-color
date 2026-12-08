using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Exceptions;

namespace ObjectColor.Features.Ai.Services.Interfaces;

public interface IExtractionService
{
    /// <summary>Asks the model for the object and color. Values never come from outside the sentence.</summary>
    /// <exception cref="ModelFilesMissingException">The model has not been provided on this device.</exception>
    /// <exception cref="OperationCanceledException"/>
    Task<ExtractionResultDto> ExtractAsync(string sentence, CancellationToken cancellationToken = default);
}
