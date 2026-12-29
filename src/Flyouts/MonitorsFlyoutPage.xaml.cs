using System.Collections.ObjectModel;
using Windows.Devices.Display;
using Windows.Devices.Enumeration;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace ShortDev.Windows.ShellEnhance.UI.Flyouts;

public sealed partial class MonitorsFlyoutPage : Page, IShellEnhanceFlyout
{
    public string IconAssetId
        => "bluetooth";

    public ushort IconId
        => 0xE7F4;

    readonly DeviceWatcher _watcher = DeviceInformation.CreateWatcher(DisplayMonitor.GetDeviceSelector());
    public MonitorsFlyoutPage()
    {
        InitializeComponent();
    }

    ObservableCollection<PhysicalMonitorViewModel> Monitors { get; } = [];
    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        _watcher.Added += OnMonitorAdded;
        _watcher.Start();

        foreach (var monitor in PhysicalMonitor.Enumerate())
            Monitors.Add(new PhysicalMonitorViewModel(monitor));

    }

    private void OnMonitorAdded(DeviceWatcher sender, DeviceInformation args)
    {

    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        _watcher.Stop();
        _watcher.Added -= OnMonitorAdded;

        foreach (var monitor in Monitors)
        {
            monitor.Dispose();
        }
        Monitors.Clear();
    }
}
