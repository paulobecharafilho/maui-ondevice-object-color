using ObjectColor.Features.Ai.Exceptions;
using ObjectColor.Features.Ai.Providers;

namespace ObjectColor.Tests.Features.Ai.Providers;

public sealed class ModelFilesTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("model-files-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void EnsurePresent_DirectoryDoesNotExist_ReportsEveryRequiredFile()
    {
        var absent = Path.Combine(_directory, "absent");

        var error = Assert.Throws<ModelFilesMissingException>(() => ModelFiles.EnsurePresent(absent));

        Assert.Equal(absent, error.Directory);
        Assert.Equal(ModelFiles.Required, error.MissingFiles);
    }

    [Fact]
    public void EnsurePresent_OneFileAbsent_ReportsOnlyThatFile()
    {
        WriteAllExcept("model.onnx.data");

        var error = Assert.Throws<ModelFilesMissingException>(() => ModelFiles.EnsurePresent(_directory));

        Assert.Equal(["model.onnx.data"], error.MissingFiles);
    }

    [Fact]
    public void EnsurePresent_EmptyFile_IsReportedAsMissing()
    {
        WriteAllExcept("model.onnx");
        File.WriteAllText(Path.Combine(_directory, "model.onnx"), string.Empty);

        var error = Assert.Throws<ModelFilesMissingException>(() => ModelFiles.EnsurePresent(_directory));

        Assert.Equal(["model.onnx"], error.MissingFiles);
    }

    [Fact]
    public void EnsurePresent_AllFilesPresent_DoesNotThrow()
    {
        WriteAllExcept(null);

        ModelFiles.EnsurePresent(_directory);
    }

    private void WriteAllExcept(string? skipped)
    {
        foreach (var name in ModelFiles.Required.Where(name => name != skipped))
        {
            File.WriteAllText(Path.Combine(_directory, name), "x");
        }
    }
}
