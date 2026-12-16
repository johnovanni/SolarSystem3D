using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.App.Views;

/// <summary>
/// The message about an event. It is a polite live region, named by the whole message: a screen reader reads each new message when it has
/// finished what it was saying.
/// </summary>
public partial class MissionMessage : UserControl
{
    private static readonly DependencyProperty MessageProperty = DependencyProperty.Register("Message", typeof(Core.Missions.MissionMessage), typeof(MissionMessage),
        new PropertyMetadata(null, (d, e) => ((MissionMessage)d).OnMessageChanged((Core.Missions.MissionMessage?)e.NewValue)));

    public MissionMessage()
    {
        InitializeComponent();
        SetBinding(MessageProperty, nameof(MissionsViewModel.Message));
    }

    private void OnMessageChanged(Core.Missions.MissionMessage? message)
    {
        AutomationProperties.SetName(this, message is null ? "" : string.Join(". ", new[] { message.Title, message.DateText, message.Text }.Where(t => t != "")));
        if (message is null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => // once it is on screen
            (UIElementAutomationPeer.FromElement(this) ?? UIElementAutomationPeer.CreatePeerForElement(this))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged));
    }
}
