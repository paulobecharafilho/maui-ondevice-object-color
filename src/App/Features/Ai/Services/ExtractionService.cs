using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Providers.Interfaces;
using ObjectColor.Features.Ai.Services.Interfaces;

namespace ObjectColor.Features.Ai.Services;

public sealed class ExtractionService(ITextGenerator generator) : IExtractionService
{
    public async Task<ExtractionResultDto> ExtractAsync(string sentence, CancellationToken cancellationToken = default)
    {
        var answer = await generator.GenerateAsync(ExtractionPrompt.For(sentence), cancellationToken).ConfigureAwait(false);
        var fields = ModelAnswerParser.Parse(answer).SupportedBy(sentence);

        return new ExtractionResultDto(fields.Object, fields.Color);
    }
}
