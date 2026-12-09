using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Exceptions;
using ObjectColor.Features.Ai.UseCases.Interfaces;
using ObjectColor.Features.Ai.ViewModels;

namespace ObjectColor.Tests.Features.Ai.ViewModels;

public sealed class ExtractionViewModelTests
{
    private readonly IExtractObjectColorUseCase _useCase = Substitute.For<IExtractObjectColorUseCase>();
    private readonly ExtractionViewModel _viewModel;

    public ExtractionViewModelTests() => _viewModel = new ExtractionViewModel(_useCase) { Sentence = "I want a blue square" };

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ExtractCommand_BlankSentence_IsDisabled(string sentence)
    {
        _viewModel.Sentence = sentence;

        Assert.False(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Fact]
    public void Sentence_Typed_RefreshesTheCommand()
    {
        var changes = 0;
        _viewModel.ExtractCommand.CanExecuteChanged += (_, _) => changes++;

        _viewModel.Sentence = "I want a car";

        Assert.True(changes > 0);
        Assert.True(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExtractCommand_WhileRunning_IsDisabled()
    {
        var pending = new TaskCompletionSource<ExtractionResultDto>();
        Returns(pending.Task);

        var running = _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.True(_viewModel.ExtractCommand.IsRunning);
        Assert.False(_viewModel.ExtractCommand.CanExecute(null));

        pending.SetResult(new ExtractionResultDto("square", "blue"));
        await running;

        Assert.False(_viewModel.ExtractCommand.IsRunning);
        Assert.True(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("square", "blue")]
    [InlineData("car", "")]
    public async Task ExtractCommand_Result_FillsTheFieldsWithoutMessage(string @object, string color)
    {
        Returns(Task.FromResult(new ExtractionResultDto(@object, color)));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal((@object, color, ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
        await _useCase.Received(1).ExecuteAsync("I want a blue square", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExtractCommand_NothingUnderstood_ShowsMessage()
    {
        Returns(Task.FromResult(ExtractionResultDto.Empty));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(("", "", ExtractionViewModel.NotUnderstoodMessage), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task ExtractCommand_ModelMissing_ExplainsHowToProvideIt()
    {
        _useCase.ExecuteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModelFilesMissingException("/data/model", ["model.onnx", "tokenizer.json"]));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Contains("scripts/build-model.sh", _viewModel.Message);
        Assert.Contains("scripts/push-model.sh", _viewModel.Message);
        Assert.Contains("model.onnx, tokenizer.json", _viewModel.Message);
    }

    [Fact]
    public async Task ExtractCommand_RuntimeError_ShowsFailureWithoutDetailsAndCanRetry()
    {
        _useCase.ExecuteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("native detail"));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(ExtractionViewModel.FailedMessage, _viewModel.Message);
        Assert.True(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExtractCommand_Canceled_LeavesTheScreenEmpty()
    {
        _useCase.ExecuteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task Sentence_Edited_ClearsThePreviousResult()
    {
        Returns(Task.FromResult(new ExtractionResultDto("square", "blue")));
        await _viewModel.ExtractCommand.ExecuteAsync(null);

        _viewModel.Sentence = "I want a car";

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task Sentence_EditedWhileRunning_DiscardsTheOutdatedResult()
    {
        var pending = new TaskCompletionSource<ExtractionResultDto>();
        Returns(pending.Task);
        var running = _viewModel.ExtractCommand.ExecuteAsync(null);

        _viewModel.Sentence = "I want a car";
        pending.SetResult(new ExtractionResultDto("square", "blue"));
        await running;

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task ExtractCommand_WhileRunning_SetsIsBusyUntilItFinishes()
    {
        var pending = new TaskCompletionSource<ExtractionResultDto>();
        Returns(pending.Task);

        var running = _viewModel.ExtractCommand.ExecuteAsync(null);
        var busyWhileRunning = _viewModel.IsBusy;
        pending.SetResult(new ExtractionResultDto("square", "blue"));
        await running;

        Assert.True(busyWhileRunning);
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ExtractCommand_Failure_ResetsIsBusy()
    {
        var pending = new TaskCompletionSource<ExtractionResultDto>();
        Returns(pending.Task);

        var running = _viewModel.ExtractCommand.ExecuteAsync(null);
        var busyWhileRunning = _viewModel.IsBusy;
        pending.SetException(new InvalidOperationException());
        await running;

        Assert.True(busyWhileRunning);
        Assert.False(_viewModel.IsBusy);
    }

    private void Returns(Task<ExtractionResultDto> result) =>
        _useCase.ExecuteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(result);
}
