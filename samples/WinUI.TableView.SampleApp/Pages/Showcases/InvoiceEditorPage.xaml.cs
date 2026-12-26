using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System.Collections.ObjectModel;
using System.ComponentModel;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class InvoiceEditorPage : Page
{
    public InvoiceEditorPage()
    {
        InitializeComponent();

        var today = DateTime.Today;
        issued.Text = today.ToString("MMMM d, yyyy");
        due.Text = today.AddDays(30).ToString("MMMM d, yyyy");

        AddLine(new InvoiceLine { Description = "Cloud migration workshop", Quantity = 2, Price = 1450, TaxRate = 20 });
        AddLine(new InvoiceLine { Description = "Network assessment, per site", Quantity = 5, Price = 380, TaxRate = 20 });
        AddLine(new InvoiceLine { Description = "Rack server, 2U", Quantity = 3, Price = 2899.5, TaxRate = 10 });
        AddLine(new InvoiceLine { Description = "Patch cable, 2 m", Quantity = 48, Price = 3.95, TaxRate = 10 });
        AddLine(new InvoiceLine { Description = "Travel", Quantity = 1, Price = 412.8, TaxRate = 0 });
    }

    public ObservableCollection<InvoiceLine> Lines { get; } = [];

    public List<int> TaxRates { get; } = [0, 10, 20];

    private void AddLine(InvoiceLine line)
    {
        line.PropertyChanged += OnLineChanged;
        Lines.Add(line);
        ShowTotals();
    }

    private void OnLineChanged(object? sender, PropertyChangedEventArgs e)
    {
        ShowTotals();
    }

    private void ShowTotals()
    {
        subtotal.Text = Format.Money(Lines.Sum(line => line.Amount));
        tax.Text = Format.Money(Lines.Sum(line => line.Tax));
        total.Text = Format.Money(Lines.Sum(line => line.Amount + line.Tax));
    }

    private void OnAddClicked(object sender, RoutedEventArgs e)
    {
        AddLine(new InvoiceLine { Description = "New line", Quantity = 1, TaxRate = 20 });
        tableView.CurrentCellSlot = new TableViewCellSlot(Lines.Count - 1, 0);
    }

    private void OnRemoveClicked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: InvoiceLine line })
        {
            line.PropertyChanged -= OnLineChanged;
            Lines.Remove(line);
            ShowTotals();
        }
    }
}

/// <summary>
/// A number column that shows its values as money.
/// </summary>
public sealed partial class MoneyColumn : TableViewNumberColumn
{
    private Binding? _moneyBinding;

    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var element = base.GenerateElement(cell, dataItem);

        element.SetBinding(TextBlock.TextProperty, _moneyBinding ??= new Binding { Path = Binding.Path, Converter = new MoneyConverter() });

        return element;
    }

    private sealed partial class MoneyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => Format.Money((double)value);

        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public sealed partial class InvoiceLine : ObservableObject
{
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Amount))]
    public partial double Quantity { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Amount))]
    public partial double Price { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Tax))]
    public partial int TaxRate { get; set; }

    public double Amount => Math.Round(Quantity * Price, 2);

    public double Tax => Math.Round(Amount * TaxRate / 100, 2);

    // A NumberBox that was cleared has NaN as its value.
    partial void OnQuantityChanged(double value)
    {
        if (double.IsNaN(value)) Quantity = 0;
    }

    partial void OnPriceChanged(double value)
    {
        if (double.IsNaN(value)) Price = 0;
    }
}
