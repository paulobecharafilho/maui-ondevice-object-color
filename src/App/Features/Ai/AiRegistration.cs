using ObjectColor.Features.Ai.Pages;
using ObjectColor.Features.Ai.Providers;
using ObjectColor.Features.Ai.Providers.Interfaces;
using ObjectColor.Features.Ai.Services;
using ObjectColor.Features.Ai.Services.Interfaces;
using ObjectColor.Features.Ai.UseCases;
using ObjectColor.Features.Ai.UseCases.Interfaces;
using ObjectColor.Features.Ai.ViewModels;

namespace ObjectColor.Features.Ai;

/// <summary>The feature's only entry point for the host.</summary>
public static class AiRegistration
{
    public static IServiceCollection RegisterAi(this IServiceCollection services) =>
        services.RegisterProviders().RegisterServices().RegisterUseCases().RegisterViewModels().RegisterPages();

    private static IServiceCollection RegisterViewModels(this IServiceCollection services) =>
        services.AddTransient<ExtractionViewModel>();

    // The page's Shell route is declared in AppShell.xaml.
    private static IServiceCollection RegisterPages(this IServiceCollection services) =>
        services.AddTransient<ExtractionPage>();

    private static IServiceCollection RegisterServices(this IServiceCollection services) =>
        services.AddSingleton<IExtractionService, ExtractionService>();

    private static IServiceCollection RegisterUseCases(this IServiceCollection services) =>
        services.AddTransient<IExtractObjectColorUseCase, ExtractObjectColorUseCase>();

    private static IServiceCollection RegisterProviders(this IServiceCollection services)
    {
        // Opts out of the runtime's telemetry. Must run before any native ONNX Runtime code does.
        Android.Systems.Os.Setenv("ORT_DISABLE_TELEMETRY", "1", true);

        // scripts/push-model.sh writes the model here.
        var modelDirectory = Path.Combine(FileSystem.AppDataDirectory, "model");

        return services.AddSingleton<ITextGenerator>(_ => new OnnxGenAiTextGenerator(modelDirectory));
    }
}
