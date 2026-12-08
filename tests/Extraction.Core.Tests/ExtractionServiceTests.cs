using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Extraction.Core.Tests;

// The generator is faked: these tests prove parsing and grounding, not model quality.
public sealed class ExtractionServiceTests
{
    private readonly ITextGenerator _generator = Substitute.For<ITextGenerator>();

    [Theory]
    [InlineData("I want a blue square", """{"object": "square", "color": "blue"}""", "square", "blue")]
    [InlineData("I want a brown car", """{"object": "car", "color": "brown"}""", "car", "brown")]
    [InlineData("I want a car", """{"object": "car", "color": ""}""", "car", "")]
    public async Task ExtractAsync_ChallengeExamples_ReturnsBothFields(string sentence, string answer, string @object, string color)
    {
        Assert.Equal(new ExtractionResult(@object, color), await ExtractAsync(sentence, answer));
    }

    [Theory]
    [InlineData("""{"object": "car", "color": "red"}""")] // ungrounded color
    [InlineData("""{"object": "car"}""")]
    [InlineData("""{"object": "car", "color": null}""")]
    [InlineData("""{"object": "car", "color": 3}""")]
    [InlineData("""{"object": "car", "color": ["brown"]}""")]
    [InlineData("""{"object": "car", "color": "   "}""")]
    [InlineData("""{"object": "car", "color": "."}""")]
    [InlineData("""{"object": "car", "color": "\ud800"}""")]
    public async Task ExtractAsync_UnusableColor_LeavesOnlyColorEmpty(string answer)
    {
        Assert.Equal(new ExtractionResult("car", ""), await ExtractAsync("I want a car .", answer));
    }

    [Theory]
    [InlineData("I need a new laptop", "new")]
    [InlineData("I want a periwinkle dress", "dress")]
    [InlineData("hello there", "there")]
    [InlineData("I want a blorple car", "blorple")] // invented, or simply not in the list
    [InlineData("I want a red car", "red car")] // does not end in a color name
    public async Task ExtractAsync_GroundedWordThatIsNotAColor_LeavesColorEmpty(string sentence, string color)
    {
        Assert.Equal("", (await ExtractAsync(sentence, $$"""{"color": "{{color}}"}""")).Color);
    }

    [Theory]
    [InlineData("navy blue")]
    [InlineData("light green")]
    [InlineData("blue-green")]
    [InlineData("Grey")]
    [InlineData("periwinkle")]
    public async Task ExtractAsync_ColorEndingInAKnownName_IsKept(string color)
    {
        Assert.Equal(color, (await ExtractAsync($"I want a {color} sofa", $$"""{"color": "{{color}}"}""")).Color);
    }

    [Fact]
    public async Task ExtractAsync_UngroundedObject_LeavesOnlyObjectEmpty()
    {
        var result = await ExtractAsync("I want something blue", """{"object": "square", "color": "blue"}""");

        Assert.Equal(new ExtractionResult("", "blue"), result);
    }

    [Theory]
    [InlineData("I want a scarf", "car")]
    [InlineData("I want a cart", "car")]
    [InlineData("I want a car2", "car")]
    [InlineData("I want a s\u00ADcar", "car")] // invisible soft hyphen inside the word
    [InlineData("I want a car\U00020000", "car")] // letter outside the basic plane
    public async Task ExtractAsync_ValueOnlyInsideAnotherWord_IsRejected(string sentence, string value)
    {
        Assert.Equal(ExtractionResult.Empty, await ExtractAsync(sentence, $$"""{"object": "{{value}}"}"""));
    }

    [Theory]
    [InlineData("I want a Blue Square.", """{"object": "square", "color": "BLUE"}""", "Square", "Blue")]
    [InlineData("A dark blue sports car, please", """{"object": " sports car ", "color": "dark blue"}""", "sports car", "dark blue")]
    [InlineData("Cartoons show a car", """{"object": "car"}""", "car", "")]
    [InlineData("I want a 🔵blue car🚗", """{"object": "car", "color": "blue"}""", "car", "blue")]
    public async Task ExtractAsync_GroundedValue_IsShownAsWrittenInTheSentence(string sentence, string answer, string @object, string color)
    {
        Assert.Equal(new ExtractionResult(@object, color), await ExtractAsync(sentence, answer));
    }

    [Theory]
    [InlineData("Sure! Here is the JSON:\n```json\n{\n  \"object\": \"car\",\n  \"color\": \"brown\"\n}\n```\nDone.")]
    [InlineData("""{not json} {"object": "car", "color": "brown"}""")]
    [InlineData("""{"object": "car", "color": "brown"} {"object": "brown", "color": "car"}""")]
    [InlineData("""{"object": "car", "color": "brown"}}""")] // extra brace, as the real model sometimes answers
    public async Task ExtractAsync_SurroundingText_UsesTheFirstValidJsonObject(string answer)
    {
        Assert.Equal(new ExtractionResult("car", "brown"), await ExtractAsync("I want a brown car", answer));
    }

    [Theory]
    [InlineData("")]
    [InlineData("The object is a car and the color is brown.")]
    [InlineData("""{"object": "car", "color": "brown" """)]
    [InlineData("""["car", "brown"]""")]
    [InlineData("""{"item": "car"}""")]
    public async Task ExtractAsync_MalformedAnswer_ReturnsEmpty(string answer)
    {
        Assert.Equal(ExtractionResult.Empty, await ExtractAsync("I want a brown car", answer));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n")]
    public async Task ExtractAsync_BlankSentence_ReturnsEmptyWithoutRunningTheModel(string sentence)
    {
        Assert.Equal(ExtractionResult.Empty, await new ExtractionService(_generator).ExtractAsync(sentence));

        await _generator.DidNotReceiveWithAnyArgs().GenerateAsync(default!, default);
    }

    [Fact]
    public async Task ExtractAsync_SentenceTooLong_ReturnsEmptyWithoutRunningTheModel()
    {
        var sentence = new string('a', ExtractionService.MaxSentenceLength + 1);

        Assert.Equal(ExtractionResult.Empty, await new ExtractionService(_generator).ExtractAsync(sentence));

        await _generator.DidNotReceiveWithAnyArgs().GenerateAsync(default!, default);
    }

    [Fact]
    public async Task ExtractAsync_SentenceAtTheLimit_IsProcessed()
    {
        var sentence = "car".PadLeft(ExtractionService.MaxSentenceLength, '.');

        Assert.Equal(new ExtractionResult("car", ""), await ExtractAsync(sentence, """{"object": "car"}"""));
    }

    [Fact]
    public async Task ExtractAsync_SendsTheSentenceAsPlainTextAndForwardsTheToken()
    {
        using var source = new CancellationTokenSource();
        _generator.GenerateAsync(default!, default).ReturnsForAnyArgs("{}");

        await new ExtractionService(_generator).ExtractAsync("  I want a car  ", source.Token);

        await _generator.Received(1).GenerateAsync(
            Arg.Is<string>(prompt => prompt.Contains("\"object\"") && prompt.Contains("\"color\"")
                && prompt.EndsWith("Sentence: I want a car\nJSON:") && !prompt.Contains("<|")),
            source.Token);
    }

    [Fact]
    public async Task ExtractAsync_AlreadyCancelled_ThrowsWithoutRunningTheModel()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new ExtractionService(_generator).ExtractAsync("I want a car", new CancellationToken(canceled: true)));

        await _generator.DidNotReceiveWithAnyArgs().GenerateAsync(default!, default);
    }

    [Fact]
    public async Task ExtractAsync_GeneratorFailure_IsNotSwallowed()
    {
        var failure = new ModelFilesMissingException("dir", ["model.onnx"]);
        _generator.GenerateAsync(default!, default).ThrowsAsyncForAnyArgs(failure);

        var thrown = await Assert.ThrowsAsync<ModelFilesMissingException>(
            () => new ExtractionService(_generator).ExtractAsync("I want a car"));

        Assert.Same(failure, thrown);
    }

    private Task<ExtractionResult> ExtractAsync(string sentence, string answer)
    {
        _generator.GenerateAsync(default!, default).ReturnsForAnyArgs(answer);

        return new ExtractionService(_generator).ExtractAsync(sentence);
    }
}
