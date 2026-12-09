using System.Text;
using Microsoft.ML.OnnxRuntimeGenAI;
using ObjectColor.Features.Ai.Providers.Interfaces;

namespace ObjectColor.Features.Ai.Providers;

/// <summary>Runs the on-device model with ONNX Runtime GenAI. The model loads on first use and stays loaded.</summary>
public sealed class OnnxGenAiTextGenerator(string modelDirectory) : ITextGenerator, IDisposable
{
    private const int MaxNewTokens = 64;

    // The native objects are not shared between concurrent generations.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Model? _model;
    private Tokenizer? _tokenizer;

    public async Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => Generate(prompt, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _tokenizer?.Dispose();
        _model?.Dispose();
        _gate.Dispose();
    }

    private string Generate(string prompt, CancellationToken cancellationToken)
    {
        if (_model is null)
        {
            ModelFiles.EnsurePresent(modelDirectory);
            _model = new Model(modelDirectory);
        }

        _tokenizer ??= new Tokenizer(_model);

        // Qwen2.5 uses the ChatML format. Breaking "<|" keeps typed text from forging special tokens.
        var content = prompt.Replace("<|", "< |", StringComparison.Ordinal);
        using var input = _tokenizer.Encode($"<|im_start|>user\n{content}<|im_end|>\n<|im_start|>assistant\n");
        using var parameters = new GeneratorParams(_model);
        parameters.SetSearchOption("max_length", input[0].Length + MaxNewTokens);
        parameters.SetSearchOption("do_sample", false);

        using var generator = new Generator(_model, parameters);
        generator.AppendTokenSequences(input);

        using var stream = _tokenizer.CreateStream();
        var output = new StringBuilder();
        while (!generator.IsDone())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var length = generator.GetSequence(0).Length;
            generator.GenerateNextToken();

            // The end-of-turn step adds no token; the step that reaches max_length does.
            var sequence = generator.GetSequence(0);
            if (sequence.Length > length)
            {
                output.Append(stream.Decode(sequence[^1]));
            }
        }

        return output.ToString();
    }
}
