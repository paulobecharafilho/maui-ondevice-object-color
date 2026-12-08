using Extraction.Core;

namespace ObjectColor;

public static class ExtractionRegistration
{
    public static IServiceCollection RegisterExtraction(this IServiceCollection services) =>
        services.AddSingleton<IExtractionService, ExtractionService>();

    public static IServiceCollection RegisterScreens(this IServiceCollection services) =>
        services.AddTransient<MainViewModel>().AddTransient<MainPage>();
}
