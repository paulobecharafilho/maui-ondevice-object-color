using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Extraction.Core.Tests;

public sealed class MainViewModelTests
{
    private readonly IExtractionService _service = Substitute.For<IExtractionService>();
    private readonly MainViewModel _viewModel;

    public MainViewModelTests() => _viewModel = new MainViewModel(_service) { Sentence = "I want a blue square" };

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
    public async Task ExtractCommand_WhileRunning_IsBusyAndDisabled()
    {
        var pending = new TaskCompletionSource<ExtractionResult>();
        Returns(pending.Task);

        var running = _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.True(_viewModel.ExtractCommand.IsRunning);
        Assert.False(_viewModel.ExtractCommand.CanExecute(null));

        pending.SetResult(new ExtractionResult("square", "blue"));
        await running;

        Assert.False(_viewModel.ExtractCommand.IsRunning);
        Assert.True(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("square", "blue")]
    [InlineData("car", "")]
    public async Task ExtractCommand_Result_FillsTheFieldsWithoutMessage(string @object, string color)
    {
        Returns(Task.FromResult(new ExtractionResult(@object, color)));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal((@object, color, ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
        await _service.Received(1).ExtractAsync("I want a blue square", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExtractCommand_NothingUnderstood_ShowsMessage()
    {
        Returns(Task.FromResult(ExtractionResult.Empty));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(("", "", MainViewModel.NotUnderstoodMessage), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task ExtractCommand_ModelMissing_ExplainsHowToProvideIt()
    {
        _service.ExtractAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModelFilesMissingException("/data/model", ["model.onnx", "tokenizer.json"]));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Contains("scripts/build-model.sh", _viewModel.Message);
        Assert.Contains("scripts/push-model.sh", _viewModel.Message);
        Assert.Contains("model.onnx, tokenizer.json", _viewModel.Message);
    }

    [Fact]
    public async Task ExtractCommand_RuntimeError_ShowsFailureWithoutDetailsAndCanRetry()
    {
        _service.ExtractAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("native detail"));

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(MainViewModel.FailedMessage, _viewModel.Message);
        Assert.True(_viewModel.ExtractCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExtractCommand_Canceled_LeavesTheScreenEmpty()
    {
        _service.ExtractAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        await _viewModel.ExtractCommand.ExecuteAsync(null);

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task Sentence_Edited_ClearsThePreviousResult()
    {
        Returns(Task.FromResult(new ExtractionResult("square", "blue")));
        await _viewModel.ExtractCommand.ExecuteAsync(null);

        _viewModel.Sentence = "I want a car";

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    [Fact]
    public async Task Sentence_EditedWhileRunning_DiscardsTheOutdatedResult()
    {
        var pending = new TaskCompletionSource<ExtractionResult>();
        Returns(pending.Task);
        var running = _viewModel.ExtractCommand.ExecuteAsync(null);

        _viewModel.Sentence = "I want a car";
        pending.SetResult(new ExtractionResult("square", "blue"));
        await running;

        Assert.Equal(("", "", ""), (_viewModel.Object, _viewModel.Color, _viewModel.Message));
    }

    private void Returns(Task<ExtractionResult> result) =>
        _service.ExtractAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(result);
}
