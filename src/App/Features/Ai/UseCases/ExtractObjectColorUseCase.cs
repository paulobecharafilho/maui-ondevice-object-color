using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Services.Interfaces;
using ObjectColor.Features.Ai.UseCases.Interfaces;

namespace ObjectColor.Features.Ai.UseCases;

public sealed class ExtractObjectColorUseCase(IExtractionService extraction) : IExtractObjectColorUseCase
{
    public async Task<ExtractionResultDto> ExecuteAsync(string sentence, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = sentence.Trim();
        if (text.Length is 0 or > IExtractObjectColorUseCase.MaxSentenceLength)
        {
            return ExtractionResultDto.Empty;
        }

        return await extraction.ExtractAsync(text, cancellationToken).ConfigureAwait(false);
    }
}
