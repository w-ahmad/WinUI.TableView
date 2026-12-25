using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class RowHeaderTemplatePage : Page
{
    public RowHeaderTemplatePage()
    {
        InitializeComponent();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel viewModel) return;

        viewModel.Items = [.. ExampleViewModel.ItemsList.Take(40)];
    }

    private const string AvatarXaml = """
        <tv:TableView.RowHeaderTemplate>
            <DataTemplate x:DataType="local:ExampleModel">
                <Border Width="28" Height="28" Margin="10,4" CornerRadius="14"
                        Background="{x:Bind data:Palette.Avatar(Id)}">
                    <TextBlock Text="{x:Bind data:Format.Initials(FullName), Mode=OneWay}"
                               FontSize="11" FontWeight="SemiBold" Foreground="White"
                               HorizontalAlignment="Center" VerticalAlignment="Center" />
                </Border>
            </DataTemplate>
        </tv:TableView.RowHeaderTemplate>
        """;

    private const string StatusXaml = """
        <tv:TableView.RowHeaderTemplate>
            <DataTemplate x:DataType="local:ExampleModel">
                <Grid MinWidth="32">
                    <Ellipse Width="10" Height="10"
                             HorizontalAlignment="Center" VerticalAlignment="Center"
                             StrokeThickness="1.5"
                             Stroke="{ThemeResource ControlStrongStrokeColorDefaultBrush}" />
                    <Ellipse Width="10" Height="10"
                             HorizontalAlignment="Center" VerticalAlignment="Center"
                             Fill="{ThemeResource SystemFillColorSuccessBrush}"
                             Visibility="{x:Bind IsActive, Mode=OneWay}" />
                </Grid>
            </DataTemplate>
        </tv:TableView.RowHeaderTemplate>
        """;

    private void OnRowHeaderContentChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null || presenter is null) return;

        tableView.ShowRowNumbers = rowHeaderContent.SelectedIndex is 1;
        tableView.RowHeaderTemplate = rowHeaderContent.SelectedIndex switch
        {
            2 => (DataTemplate)Resources["AvatarHeaderTemplate"],
            3 => (DataTemplate)Resources["StatusHeaderTemplate"],
            _ => null
        };

        presenter.Xaml = rowHeaderContent.SelectedIndex switch
        {
            1 => """<tv:TableView ItemsSource="{Binding Items}" ShowRowNumbers="True" />""",
            2 => AvatarXaml,
            3 => StatusXaml,
            _ => """<tv:TableView ItemsSource="{Binding Items}" />"""
        };
    }
}
