using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyStylingPage : Page
{
    public HierarchyStylingPage()
    {
        Catalog = CatalogNode.CreateCatalog();

        InitializeComponent();
    }

    public List<CatalogNode> Catalog { get; }

    public static string GetGlyph(bool isProduct) => isProduct ? "\uE7BF" : "\uE8B7";

    public static FontWeight GetWeight(bool isProduct) => isProduct ? FontWeights.Normal : FontWeights.SemiBold;

    private void OnExpanderStyleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        // Null brings back the default expander.
        tableView.HierarchyExpanderStyle = expanderStyle.SelectedIndex switch
        {
            1 => (Style)Resources["PlusMinusExpanderStyle"],
            2 => (Style)Resources["TriangleExpanderStyle"],
            _ => null
        };
    }

    private void OnAlternateRowsToggled(object sender, RoutedEventArgs e)
    {
        tableView.AlternateRowBackground = alternateRows.IsOn
            ? (Brush)Application.Current.Resources["SubtleFillColorTertiaryBrush"]
            : null;
    }

    private void OnGridLinesToggled(object sender, RoutedEventArgs e)
    {
        tableView.GridLinesVisibility = gridLines.IsOn ? TableViewGridLinesVisibility.All : TableViewGridLinesVisibility.None;
    }
}
