using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ObjectColor.Features.Ai.Dto;
using ObjectColor.Features.Ai.Exceptions;
using ObjectColor.Features.Ai.UseCases.Interfaces;

namespace ObjectColor.Features.Ai.ViewModels;

/// <summary>State of the extraction screen.</summary>
public sealed partial class ExtractionViewModel(IExtractObjectColorUseCase extractObjectColor) : ObservableObject
{
    public const int MaxSentenceLength = IExtractObjectColorUseCase.MaxSentenceLength;
    public const string NotUnderstoodMessage = "I could not understand that. Try a short sentence such as \"I want a blue square\".";
    public const string FailedMessage = "The model failed to run. Try again; if it keeps failing, close the app, run scripts/push-model.sh and reopen it.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExtractCommand))]
    public partial string Sentence { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Object { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Color { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    private bool CanExtract() => !string.IsNullOrWhiteSpace(Sentence);

    // The generated command also refuses to start while it is already running.
    [RelayCommand(CanExecute = nameof(CanExtract))]
    private async Task ExtractAsync(CancellationToken cancellationToken)
    {
        Clear();
        var sentence = Sentence;
        IsBusy = true;
        try
        {
            // No ConfigureAwait(false): the properties below are bound to the UI.
            var result = await extractObjectColor.ExecuteAsync(sentence, cancellationToken);
            if (sentence != Sentence)
            {
                return;
            }

            (Object, Color) = (result.Object, result.Color);
            Message = result == ExtractionResultDto.Empty ? NotUnderstoodMessage : string.Empty;
        }
        catch (OperationCanceledException)
        {
            // The screen stays empty.
        }
        catch (ModelFilesMissingException error)
        {
            Message = "The model is not on this device yet. On your computer run scripts/build-model.sh, "
                + "then scripts/push-model.sh, and reopen the app.\n\n"
                + $"Missing: {string.Join(", ", error.MissingFiles)}";
        }
        catch (Exception)
        {
            // Native runtime errors have no common type and their text means nothing to the user.
            Message = FailedMessage;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // A result never stays next to a sentence it does not belong to.
    partial void OnSentenceChanged(string value) => Clear();

    private void Clear() => (Object, Color, Message) = (string.Empty, string.Empty, string.Empty);
}
