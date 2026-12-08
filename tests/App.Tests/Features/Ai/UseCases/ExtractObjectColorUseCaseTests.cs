using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Exceptions;
using ObjectColor.Features.Ai.Services.Interfaces;
using ObjectColor.Features.Ai.UseCases;
using ObjectColor.Features.Ai.UseCases.Interfaces;

namespace ObjectColor.Tests.Features.Ai.UseCases;

// The service is faked: these tests prove the rules on the typed sentence.
public sealed class ExtractObjectColorUseCaseTests
{
    private readonly IExtractionService _service = Substitute.For<IExtractionService>();
    private readonly ExtractObjectColorUseCase _useCase;

    public ExtractObjectColorUseCaseTests() => _useCase = new ExtractObjectColorUseCase(_service);

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n")]
    public async Task ExecuteAsync_BlankSentence_ReturnsEmptyWithoutRunningTheModel(string sentence)
    {
        var result = await _useCase.ExecuteAsync(sentence);

        Assert.Equal(ExtractionResultDto.Empty, result);
        await _service.DidNotReceiveWithAnyArgs().ExtractAsync(default!, default);
    }

    [Fact]
    public async Task ExecuteAsync_SentenceTooLong_ReturnsEmptyWithoutRunningTheModel()
    {
        var sentence = new string('a', IExtractObjectColorUseCase.MaxSentenceLength + 1);

        var result = await _useCase.ExecuteAsync(sentence);

        Assert.Equal(ExtractionResultDto.Empty, result);
        await _service.DidNotReceiveWithAnyArgs().ExtractAsync(default!, default);
    }

    [Fact]
    public async Task ExecuteAsync_SentenceAtTheLimit_IsProcessed()
    {
        var sentence = "car".PadLeft(IExtractObjectColorUseCase.MaxSentenceLength, '.');
        var expected = new ExtractionResultDto("car", "");
        _service.ExtractAsync(sentence, Arg.Any<CancellationToken>()).Returns(expected);

        var result = await _useCase.ExecuteAsync(sentence);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task ExecuteAsync_PaddedSentence_PassesItTrimmedWithTheToken()
    {
        using var source = new CancellationTokenSource();

        await _useCase.ExecuteAsync("  I want a car  ", source.Token);

        await _service.Received(1).ExtractAsync("I want a car", source.Token);
    }

    [Fact]
    public async Task ExecuteAsync_AlreadyCancelled_ThrowsWithoutRunningTheModel()
    {
        var canceled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _useCase.ExecuteAsync("I want a car", canceled));

        await _service.DidNotReceiveWithAnyArgs().ExtractAsync(default!, default);
    }

    [Fact]
    public async Task ExecuteAsync_ServiceFailure_IsNotSwallowed()
    {
        var failure = new ModelFilesMissingException("dir", ["model.onnx"]);
        _service.ExtractAsync(default!, default).ThrowsAsyncForAnyArgs(failure);

        var thrown = await Assert.ThrowsAsync<ModelFilesMissingException>(() => _useCase.ExecuteAsync("I want a car"));

        Assert.Same(failure, thrown);
    }
}
