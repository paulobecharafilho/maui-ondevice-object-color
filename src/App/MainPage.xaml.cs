using System.Diagnostics;
using Extraction.Core;

namespace ObjectColor;

public partial class MainPage : ContentPage
{
    private const string LogTag = "ObjectColorProbe";
    private const string ProbePrompt =
        "Extract the object and color from this sentence as JSON with keys \"object\" and \"color\": I want a blue square";

    private readonly ITextGenerator _generator;

    public MainPage(ITextGenerator generator)
    {
        InitializeComponent();
        _generator = generator;
    }

    private async void OnGenerateClicked(object? sender, EventArgs e)
    {
        GenerateButton.IsEnabled = false;
        OutputLabel.Text = "Generating...";
        try
        {
            var watch = Stopwatch.StartNew();
            var text = await _generator.GenerateAsync(ProbePrompt);
            OutputLabel.Text = $"{watch.ElapsedMilliseconds} ms\n{text}";
        }
        catch (Exception error)
        {
            OutputLabel.Text = error.Message;
        }
        finally
        {
            GenerateButton.IsEnabled = true;
        }

        Android.Util.Log.Info(LogTag, OutputLabel.Text);
    }
}
