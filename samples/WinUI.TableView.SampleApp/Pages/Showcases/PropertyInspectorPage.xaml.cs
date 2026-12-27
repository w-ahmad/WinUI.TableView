using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class PropertyInspectorPage : Page
{
    private const double NarrowWidth = 760;

    private readonly TextProperty _title = new("Content", "Title", "Weekend in the hills");
    private readonly TextProperty _text = new("Content", "Text", "Two nights, one long walk and a cabin with a stove.");
    private readonly ToggleProperty _showIcon = new("Content", "Show icon", true);
    private readonly NumberProperty _width = new("Layout", "Width", 320, 180, 460);
    private readonly NumberProperty _padding = new("Layout", "Padding", 24, 0, 60);
    private readonly ChoiceProperty _alignment = new("Layout", "Text alignment", 0, ["Left", "Center", "Right"]);
    private readonly ColorProperty _fill = new("Appearance", "Fill", 0);
    private readonly NumberProperty _cornerRadius = new("Appearance", "Corner radius", 16, 0, 48);
    private readonly NumberProperty _border = new("Appearance", "Border", 0, 0, 10);
    private readonly NumberProperty _opacity = new("Appearance", "Opacity", 100, 20, 100);

    public PropertyInspectorPage()
    {
        Properties = [_title, _text, _showIcon, _width, _padding, _alignment, _fill, _cornerRadius, _border, _opacity];

        InitializeComponent();

        foreach (var property in Properties)
        {
            property.PropertyChanged += (_, _) => UpdateCard();
        }

        tableView.GroupDescriptions.Add(new GroupDescription(nameof(InspectorProperty.Category), valueDelegate: item => (item as InspectorProperty)?.Category));
        tableView.FilterDescriptions.Add(new FilterDescription(null, IsMatch));
        UpdateCard();
    }

    public List<InspectorProperty> Properties { get; }

    private bool IsMatch(object? item)
    {
        return item is InspectorProperty property && property.Name.Contains(searchBox.Text, StringComparison.CurrentCultureIgnoreCase);
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        tableView.RefreshFilter();
    }

    private void UpdateCard()
    {
        var alignment = (HorizontalAlignment)_alignment.Value;

        cardTitle.Text = _title.Value;
        cardTitle.HorizontalAlignment = alignment;
        cardText.Text = _text.Value;
        cardText.HorizontalAlignment = alignment;
        cardText.TextAlignment = _alignment.Value switch { 0 => TextAlignment.Left, 1 => TextAlignment.Center, _ => TextAlignment.Right };
        cardIcon.HorizontalAlignment = alignment;
        cardIcon.Visibility = _showIcon.Value ? Visibility.Visible : Visibility.Collapsed;

        card.Width = _width.Value;
        card.Padding = new Thickness(_padding.Value);
        card.Background = ColorProperty.AllChoices[_fill.Value].Brush;
        card.CornerRadius = new CornerRadius(_cornerRadius.Value);
        card.BorderThickness = new Thickness(_border.Value);
        card.Opacity = _opacity.Value / 100;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // The inspector goes under the card when there is no room next to it.
        var isNarrow = e.NewSize.Width < NarrowWidth;

        inspectorColumn.Width = new GridLength(isNarrow ? 0 : 400);
        inspectorRow.Height = isNarrow ? new GridLength(1.4, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(inspector, isNarrow ? 0 : 1);
        Grid.SetRow(inspector, isNarrow ? 1 : 0);
    }
}

/// <summary>
/// Picks the editor of a property by the kind of its value.
/// </summary>
public sealed partial class PropertyTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Text { get; set; }

    public DataTemplate? Number { get; set; }

    public DataTemplate? Toggle { get; set; }

    public DataTemplate? Choice { get; set; }

    public DataTemplate? Color { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item switch
    {
        TextProperty => Text,
        NumberProperty => Number,
        ToggleProperty => Toggle,
        ChoiceProperty => Choice,
        ColorProperty => Color,
        _ => null
    };

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}

public abstract partial class InspectorProperty(string category, string name) : ObservableObject
{
    public string Category { get; } = category;

    public string Name { get; } = name;
}

public sealed partial class TextProperty(string category, string name, string value) : InspectorProperty(category, name)
{
    [ObservableProperty]
    public partial string Value { get; set; } = value;
}

public sealed partial class NumberProperty(string category, string name, double value, double minimum, double maximum) : InspectorProperty(category, name)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValueText))]
    public partial double Value { get; set; } = value;

    public string ValueText => $"{Value:0}";

    public double Minimum { get; } = minimum;

    public double Maximum { get; } = maximum;
}

public sealed partial class ToggleProperty(string category, string name, bool value) : InspectorProperty(category, name)
{
    [ObservableProperty]
    public partial bool Value { get; set; } = value;
}

public sealed partial class ChoiceProperty(string category, string name, int value, List<string> choices) : InspectorProperty(category, name)
{
    [ObservableProperty]
    public partial int Value { get; set; } = value;

    public List<string> Choices { get; } = choices;
}

public sealed partial class ColorProperty(string category, string name, int value) : InspectorProperty(category, name)
{
    public static List<ColorChoice> AllChoices { get; } =
    [
        new("Blue", Palette.Solid(Palette.Blue)), new("Teal", Palette.Solid(Palette.Teal)), new("Green", Palette.Solid(Palette.Green)),
        new("Orange", Palette.Solid(Palette.Orange)), new("Red", Palette.Solid(Palette.Red)), new("Purple", Palette.Solid(Palette.Purple))
    ];

    [ObservableProperty]
    public partial int Value { get; set; } = value;

    public List<ColorChoice> Choices => AllChoices;
}

public sealed class ColorChoice(string name, Brush brush)
{
    public string Name { get; } = name;

    public Brush Brush { get; } = brush;
}
