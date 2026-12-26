using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.Globalization;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class InvoiceEditorPage : Page
{
    public InvoiceEditorPage()
    {
        InitializeComponent();

        var today = DateTime.Today;
        issued.Text = today.ToString("MMMM d, yyyy");
        due.Text = today.AddDays(30).ToString("MMMM d, yyyy");

        AddLine(new InvoiceLine { Description = "Cloud migration workshop", Quantity = 2, Price = 1450, TaxRate = "20%" });
        AddLine(new InvoiceLine { Description = "Network assessment, per site", Quantity = 5, Price = 380, TaxRate = "20%" });
        AddLine(new InvoiceLine { Description = "Rack server, 2U", Quantity = 3, Price = 2899.5, TaxRate = "10%" });
        AddLine(new InvoiceLine { Description = "Patch cable, 2 m", Quantity = 48, Price = 3.95, TaxRate = "10%" });
        AddLine(new InvoiceLine { Description = "Travel", Quantity = 1, Price = 412.8, TaxRate = "0%" });
    }

    public ObservableCollection<InvoiceLine> Lines { get; } = [];

    public List<string> TaxRates { get; } = ["0%", "10%", "20%"];

    private void AddLine(InvoiceLine line)
    {
        line.PropertyChanged += (_, _) => ShowTotals();
        Lines.Add(line);
        ShowTotals();
    }

    private void ShowTotals()
    {
        subtotal.Text = Money.Format(Lines.Sum(line => line.Amount));
        tax.Text = Money.Format(Lines.Sum(line => line.Tax));
        total.Text = Money.Format(Lines.Sum(line => line.Amount + line.Tax));
    }

    private void OnAddClicked(object sender, RoutedEventArgs e)
    {
        AddLine(new InvoiceLine { Description = "New line", Quantity = 1, TaxRate = "20%" });
        tableView.CurrentCellSlot = new TableViewCellSlot(Lines.Count - 1, 0);
    }

    private void OnRemoveClicked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: InvoiceLine line })
        {
            Lines.Remove(line);
            ShowTotals();
        }
    }
}

public static class Money
{
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("en-US");

    public static string Format(double value) => OrZero(value).ToString("C2", _culture);

    /// <summary>
    /// A NumberBox that was cleared has NaN as its value.
    /// </summary>
    public static double OrZero(double value) => double.IsNaN(value) ? 0 : value;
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
    public partial string TaxRate { get; set; } = "0%";

    public double Amount => Math.Round(Money.OrZero(Quantity) * Money.OrZero(Price), 2);

    public double Tax => Math.Round(Amount * int.Parse(TaxRate.TrimEnd('%')) / 100, 2);
}
