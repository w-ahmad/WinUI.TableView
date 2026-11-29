using Microsoft.UI.Xaml.Markup;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

/// <summary>
/// Gives the XAML framework the types the table view's own templates use. The XAML compiler of the app picks it up.
/// </summary>
public sealed partial class XamlMetadataProvider : IXamlMetadataProvider
{
    private readonly Core.WinUI_TableView_XamlTypeInfo.XamlMetaDataProvider _inner = new();

    /// <inheritdoc/>
    public IXamlType GetXamlType(Type type) => _inner.GetXamlType(type);

    /// <inheritdoc/>
    public IXamlType GetXamlType(string fullName) => _inner.GetXamlType(fullName);

    /// <inheritdoc/>
    public XmlnsDefinition[] GetXmlnsDefinitions() => _inner.GetXmlnsDefinitions();
}
