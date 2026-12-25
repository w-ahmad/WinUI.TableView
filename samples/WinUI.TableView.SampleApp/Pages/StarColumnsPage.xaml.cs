using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class StarColumnsPage : Page
{
    public StarColumnsPage()
    {
        InitializeComponent();
    }

    public static string Pixels(double width) => $"{width:0} px";

    private void OnEmailWeightChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (emailColumn is null) return;

        emailColumn.Width = new GridLength(e.NewValue, GridUnitType.Star);
        emailColumn.Header = $"Email ({e.NewValue:0.#}*)";
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel viewModel) return;

        viewModel.Items = [.. ExampleViewModel.ItemsList.Take(100)];
    }
}
