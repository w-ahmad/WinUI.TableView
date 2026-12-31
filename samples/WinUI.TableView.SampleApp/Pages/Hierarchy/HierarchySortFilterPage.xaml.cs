using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchySortFilterPage : Page
{
    private readonly int _productCount;
    private string _search = string.Empty;
    private bool _inStockOnly;

    public HierarchySortFilterPage()
    {
        Catalog = CatalogNode.CreateCatalog();
        _productCount = Catalog.Sum(category => category.Children.Sum(group => group.Children.Count));

        InitializeComponent();

        // Asked about every item of the tree. An item that fails stays when an item below it passes.
        tableView.FilterDescriptions.Add(new FilterDescription(string.Empty, Matches));
        ShowCount();
    }

    public List<CatalogNode> Catalog { get; }

    private bool Matches(object? item)
    {
        return item is CatalogNode { IsProduct: true } product
            && (!_inStockOnly || product.Stock > 0)
            && (_search.Length == 0
                || product.Name.Contains(_search, StringComparison.OrdinalIgnoreCase)
                || product.Brand.Contains(_search, StringComparison.OrdinalIgnoreCase));
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        ApplyFilter();
    }

    private void OnFilterOptionChanged(object sender, RoutedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        _search = searchBox.Text.Trim();
        _inStockOnly = inStockOnly.IsChecked is true;

        tableView.RefreshFilter();

        if (_search.Length > 0 && expandMatches.IsOn)
        {
            tableView.ExpandAll();
        }

        ShowCount();
    }

    private void ShowCount()
    {
        var shown = Catalog.Sum(category => category.Children.Sum(group => group.Children.Count(Matches)));

        resultCount.Text = $"{shown:N0} of {_productCount:N0} products";
    }

    private void OnSortChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        tableView.SortDescriptions.Clear();

        switch (sortBy.SelectedIndex)
        {
            case 1:
                tableView.SortDescriptions.Add(new SortDescription(nameof(CatalogNode.Name), SortDirection.Ascending));
                break;
            case 2:
                tableView.SortDescriptions.Add(new SortDescription(nameof(CatalogNode.Sold), SortDirection.Descending));
                break;
            case 3:
                tableView.SortDescriptions.Add(new SortDescription(nameof(CatalogNode.Stock), SortDirection.Ascending));
                break;
        }
    }

    private void OnExpandAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.ExpandAll();
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.CollapseAll();
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class CatalogNode
{
    private static readonly (string Category, (string Group, string[] Products)[] Groups)[] Data =
    [
        ("Audio",
        [
            ("Headphones", ["Studio Over-Ear", "Travel Noise-Cancelling", "Sport Earbuds", "Open-Back Reference", "Kids Wired"]),
            ("Speakers", ["Bookshelf Pair", "Portable Mini", "Soundbar 3.1", "Party Tower", "Smart Speaker"]),
            ("Microphones", ["USB Podcast Mic", "Lavalier Wireless", "Studio Condenser"]),
        ]),
        ("Computers",
        [
            ("Laptops", ["Ultrabook 13", "Creator 16", "Gaming 17", "Student 14", "Business 15"]),
            ("Monitors", ["27\" 4K", "34\" Ultrawide", "24\" Office", "32\" Studio", "Portable 15\""]),
            ("Accessories", ["Mechanical Keyboard", "Ergonomic Mouse", "USB-C Dock", "Laptop Stand", "Webcam 1080p", "Travel Charger"]),
        ]),
        ("Home",
        [
            ("Kitchen", ["Espresso Machine", "Air Fryer", "Stand Mixer", "Electric Kettle", "Blender Pro"]),
            ("Cleaning", ["Robot Vacuum", "Cordless Stick Vacuum", "Steam Mop"]),
            ("Lighting", ["Smart Bulb 4-Pack", "Desk Lamp", "Light Strip 5 m", "Floor Lamp"]),
        ]),
        ("Outdoor",
        [
            ("Camping", ["2-Person Tent", "Sleeping Bag -5°C", "Camp Stove", "Headlamp", "Water Filter"]),
            ("Cycling", ["Road Helmet", "Bike Computer", "Floor Pump", "Pannier Bag"]),
        ]),
    ];

    private static readonly string[] Brands = ["Northwind", "Contoso", "Fabrikam", "Adatum", "Tailspin", "Litware"];

    public string Name { get; init; } = string.Empty;

    public string Brand { get; init; } = string.Empty;

    public bool IsProduct { get; init; }

    public decimal? Price { get; init; }

    public int Stock { get; set; }

    public int Sold { get; set; }

    public List<CatalogNode> Children { get; } = [];

    public static List<CatalogNode> CreateCatalog()
    {
        var random = new Random(11);
        var catalog = new List<CatalogNode>();

        foreach (var (categoryName, groups) in Data)
        {
            var category = new CatalogNode { Name = categoryName };
            catalog.Add(category);

            foreach (var (groupName, products) in groups)
            {
                var group = new CatalogNode { Name = groupName };
                category.Children.Add(group);

                foreach (var product in products)
                {
                    group.Children.Add(new CatalogNode
                    {
                        Name = product,
                        Brand = Brands[random.Next(Brands.Length)],
                        IsProduct = true,
                        Price = random.Next(15, 1800) + 0.99m,
                        Stock = random.Next(4) == 0 ? 0 : random.Next(1, 250),
                        Sold = random.Next(10, 5000)
                    });
                }

                // A parent shows the totals of what is below it.
                group.Stock = group.Children.Sum(x => x.Stock);
                group.Sold = group.Children.Sum(x => x.Sold);
            }

            category.Stock = category.Children.Sum(x => x.Stock);
            category.Sold = category.Children.Sum(x => x.Sold);
        }

        return catalog;
    }
}
