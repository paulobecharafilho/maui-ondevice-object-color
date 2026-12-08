namespace ObjectColor.Features.Ai.Exceptions;

public sealed class ModelFilesMissingException(string directory, IReadOnlyList<string> missingFiles)
    : Exception($"Model files missing in '{directory}': {string.Join(", ", missingFiles)}")
{
    public string Directory { get; } = directory;

    public IReadOnlyList<string> MissingFiles { get; } = missingFiles;
}
