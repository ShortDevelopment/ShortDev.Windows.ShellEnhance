using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel;
using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace ShortDev.Windows.ShellEnhance;

sealed partial class PhysicalMonitor : IDisposable
{
    readonly PHYSICAL_MONITOR _native;
    private PhysicalMonitor(PHYSICAL_MONITOR handle)
        => _native = handle;

    public string Name { get; } = "Unknown Monitor";

    public unsafe (uint capabilities, uint supportedColorTemperatures) GetCapabilities()
    {
        uint capabilities, supportedColorTemperatures;
        if (GetMonitorCapabilities(_native.hPhysicalMonitor, &capabilities, &supportedColorTemperatures) <= 0)
            throw new Win32Exception();

        return (capabilities, supportedColorTemperatures);
    }

    public unsafe (uint min, uint max) BrightnessRange
    {
        get
        {
            uint min, current, max;
            if (GetMonitorBrightness(_native.hPhysicalMonitor, &min, &current, &max) <= 0)
                throw new Win32Exception();

            return (min, max);
        }
    }

    public unsafe uint Brightness
    {
        get
        {
            uint min, current, max;
            if (GetMonitorBrightness(_native.hPhysicalMonitor, &min, &current, &max) <= 0)
                throw new Win32Exception();

            return current;
        }
        set
        {
            if (SetMonitorBrightness(_native.hPhysicalMonitor, value) <= 0)
                throw new Win32Exception();
        }
    }

    #region Dispose Pattern
    private bool _isDisposed;
    void Dispose(bool isDeterministic)
    {
        if (_isDisposed)
            return;

        DestroyPhysicalMonitor(_native.hPhysicalMonitor);

        _isDisposed = true;
    }

    ~PhysicalMonitor()
        => Dispose(isDeterministic: false);

    public void Dispose()
    {
        Dispose(isDeterministic: true);
        GC.SuppressFinalize(this);
    }
    #endregion Dispose Pattern

    public static unsafe IEnumerable<PhysicalMonitor> Enumerate()
    {
        List<PHYSICAL_MONITOR> physicalMonitors = [];

        EnumDisplayMonitors(HDC.Null, null, EnumProc, (LPARAM)0);

        return physicalMonitors.Select(pm => new PhysicalMonitor(pm));

        BOOL EnumProc(HMONITOR param0, HDC param1, RECT* param2, LPARAM param3)
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(param0, out var count))
                throw new Win32Exception();

            Span<PHYSICAL_MONITOR> monitors = stackalloc PHYSICAL_MONITOR[(int)count];
            if (!GetPhysicalMonitorsFromHMONITOR(param0, monitors))
                throw new Win32Exception();

            physicalMonitors.AddRange(monitors);

            return true;
        }
    }
}

sealed partial class PhysicalMonitorViewModel : ObservableObject, IDisposable
{
    public string Name { get; }
    public int MinBrightness { get; }
    public int MaxBrightness { get; }

    readonly PhysicalMonitor _monitor;
    public PhysicalMonitorViewModel(PhysicalMonitor monitor)
    {
        _monitor = monitor;

        Name = monitor.Name;

        var (minBrightness, maxBrightness) = CatchOnError(() => monitor.BrightnessRange);
        MinBrightness = (int)minBrightness;
        MaxBrightness = (int)maxBrightness;
    }

    public int Brightness
    {
        get => (int)CatchOnError(() => _monitor.Brightness);
        set => CatchOnError(() => _monitor.Brightness = (uint)Math.Clamp(value, MinBrightness, MaxBrightness));
    }

    private T? CatchOnError<T>(Func<T> action, T? defaultValue = default)
    {
        try
        {
            var value = action();
            Error = null;
            return value;
        }
        catch (Exception ex)
        {
            Error = ex;
        }
        return defaultValue;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial Exception? Error { get; private set; }

    public bool HasError => Error is not null;

    public void Dispose()
        => _monitor.Dispose();
}
