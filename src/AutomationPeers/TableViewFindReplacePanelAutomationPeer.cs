using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.TableView.Controls;

namespace WinUI.TableView.AutomationPeers;

/// <summary>
/// Exposes a <see cref="TableViewFindReplacePanel"/> to UI Automation as a group holding its boxes and buttons.
/// </summary>
public partial class TableViewFindReplacePanelAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TableViewFindReplacePanelAutomationPeer"/> class.
    /// </summary>
    /// <param name="owner">The panel the peer represents.</param>
    public TableViewFindReplacePanelAutomationPeer(TableViewFindReplacePanel owner) : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TableViewFindReplacePanel);
}
