using ObjectColor.Features.Ai.Exceptions;

namespace ObjectColor.Features.Ai.Providers;

public static class ModelFiles
{
    public static IReadOnlyList<string> Required { get; } =
        ["genai_config.json", "model.onnx", "model.onnx.data", "tokenizer.json", "tokenizer_config.json"];

    /// <summary>Throws when any required file is absent or empty. It does not detect truncated or corrupt content.</summary>
    /// <exception cref="ModelFilesMissingException"/>
    public static void EnsurePresent(string directory)
    {
        string[] missing = [.. Required.Where(name => new FileInfo(Path.Combine(directory, name)) is not { Exists: true, Length: > 0 })];
        if (missing.Length > 0)
        {
            throw new ModelFilesMissingException(directory, missing);
        }
    }
}
