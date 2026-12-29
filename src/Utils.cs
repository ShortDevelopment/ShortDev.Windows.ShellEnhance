using Windows.UI.Xaml;

namespace ShortDev.Windows.ShellEnhance;

internal static class Utils
{
    extension(Window window)
    {
        public nint Hwnd => global::ShortDev.Uwp.FullTrust.Core.CoreWindowExtensions.get_Hwnd(window.CoreWindow);
    }
}
