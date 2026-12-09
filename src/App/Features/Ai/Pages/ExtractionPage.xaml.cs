using ObjectColor.Features.Ai.ViewModels;

namespace ObjectColor.Features.Ai.Pages;

public partial class ExtractionPage : ContentPage
{
    public ExtractionPage(ExtractionViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
