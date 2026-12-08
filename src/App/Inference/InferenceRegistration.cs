using Extraction.Core;

namespace ObjectColor.Inference;

public static class InferenceRegistration
{
    public static IServiceCollection RegisterInference(this IServiceCollection services)
    {
        // Opts out of the runtime's telemetry. Must run before any native ONNX Runtime code does.
        Android.Systems.Os.Setenv("ORT_DISABLE_TELEMETRY", "1", true);

        // scripts/push-model.sh writes the model here.
        var modelDirectory = Path.Combine(FileSystem.AppDataDirectory, "model");

        return services.AddSingleton<ITextGenerator>(_ => new OnnxGenAiTextGenerator(modelDirectory));
    }
}
