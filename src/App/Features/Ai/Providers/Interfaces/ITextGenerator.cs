using ObjectColor.Features.Ai.Exceptions;

namespace ObjectColor.Features.Ai.Providers.Interfaces;

/// <summary>The only runtime-specific seam: prompt in, raw model text out.</summary>
public interface ITextGenerator
{
    /// <summary>Generates a completion for a plain-text prompt. The implementation applies the model's chat format.</summary>
    /// <exception cref="ModelFilesMissingException">The model has not been provided on this device.</exception>
    Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default);
}
