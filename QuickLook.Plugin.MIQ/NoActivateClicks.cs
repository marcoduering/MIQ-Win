using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace QuickLook.Plugin.MIQ;

/// <summary>
/// Keeps clicks inside <c>element</c> from taking keyboard input away from the
/// file manager (Explorer, OneCommander, …), so its arrow keys keep moving to the
/// next file. This mirrors macOS, where interacting with the Quick Look panel
/// doesn't take keyboard focus from Finder.
///
/// While the cursor is over the element, two things together (measured on
/// Windows 11 with Explorer; neither suffices alone):
/// <list type="number">
/// <item>WS_EX_NOACTIVATE on QuickLook's window. Without it, a click moves the
///   foreground to QuickLook's thread before WM_MOUSEACTIVATE is even sent.</item>
/// <item>MA_NOACTIVATE for WM_MOUSEACTIVATE. Without it, the click still
///   activates the window within its own thread, and about half a second later
///   the foreground follows to QuickLook.</item>
/// </list>
/// The style is cleared when the cursor leaves or the element unloads, so the
/// title bar and other plugins behave as before.
/// </summary>
internal static class NoActivateClicks
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;

    // GetWindowLong/SetWindowLong suffice for GWL_EXSTYLE (a 32-bit value) on x64 too.
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    internal static void Attach(FrameworkElement element)
    {
        // The window we set the style on (zero while the cursor is elsewhere), so
        // it is cleared on that same window even if the element is detached.
        IntPtr styled = IntPtr.Zero;
        HwndSource? hooked = null;

        HwndSourceHook hook = (IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            if (msg != WM_MOUSEACTIVATE || styled == IntPtr.Zero) return IntPtr.Zero;
            handled = true;
            return new IntPtr(MA_NOACTIVATE);
        };

        void ClearStyle()
        {
            if (styled == IntPtr.Zero) return;
            SetNoActivate(styled, false);
            styled = IntPtr.Zero;
        }

        element.Loaded += (_, _) =>
        {
            hooked?.RemoveHook(hook);
            hooked = PresentationSource.FromVisual(element) as HwndSource;
            hooked?.AddHook(hook);
        };
        element.Unloaded += (_, _) =>
        {
            ClearStyle();
            hooked?.RemoveHook(hook);
            hooked = null;
        };
        element.MouseEnter += (_, _) =>
        {
            if (styled != IntPtr.Zero) return;
            if (PresentationSource.FromVisual(element) is not HwndSource src) return;
            // Already set by someone else: leave it alone and don't clear it later.
            if ((GetWindowLong(src.Handle, GWL_EXSTYLE) & WS_EX_NOACTIVATE) != 0) return;
            SetNoActivate(src.Handle, true);
            styled = src.Handle;
        };
        element.MouseLeave += (_, _) => ClearStyle();
    }

    private static void SetNoActivate(IntPtr hwnd, bool on)
    {
        var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        var next = on ? ex | WS_EX_NOACTIVATE : ex & ~WS_EX_NOACTIVATE;
        if (next != ex) SetWindowLong(hwnd, GWL_EXSTYLE, next);
    }
}
