using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using WinRT.Interop;

namespace Iris.Windows;

internal sealed class DesktopPresence : IDisposable
{
    private readonly MainWindow main;
    private readonly NotchSurface notch;
    private readonly nint handle;
    private readonly SubclassProc subclass;
    private readonly WinEventProc foreground;
    private readonly nint eventHook;
    private bool enabled;
    private bool closing;

    public bool HasShortcut { get; }
    public bool HasFloatingShortcut { get; }
    // Ctrl+Alt+Space opens or closes the notch (Mac: Control-Option-Space), Ctrl+Alt+F summons the floating
    // companion, Ctrl+Alt+T opens its typing panel (Mac: Control-Option-F / T).
    public event Action? FloatingRequested;
    public event Action? TypingRequested;
    public event Action? NotchChanged;
    public void OpenNotch() => notch.Expand("home");
    public bool NotchOpen => notch.Expanded;

    public DesktopPresence(MainWindow main, Brush accent)
    {
        this.main = main;
        notch = new NotchSurface(main, accent);
        notch.ExpandedChanged += () => NotchChanged?.Invoke();
        handle = WindowNative.GetWindowHandle(main);
        subclass = HandleMessage;
        HasShortcut = SetWindowSubclass(handle, subclass, 1, 0) && RegisterHotKey(handle, 1, 0x4003, 0x20);
        HasFloatingShortcut = RegisterHotKey(handle, 2, 0x4003, 0x46);
        _ = RegisterHotKey(handle, 3, 0x4003, 0x54);
        foreground = (_, _, hwnd, _, _, _, _) =>
        {
            if (hwnd != 0 && enabled) main.DispatcherQueue.TryEnqueue(Refresh);
        };
        eventHook = SetWinEventHook(3, 3, 0, foreground, 0, 0, 0);
    }

    public void Configure(bool show, bool reduceMotion)
    {
        enabled = show;
        notch.Configure(show, reduceMotion);
        Refresh();
    }

    public void SetEyeHeight(double height) => notch.SetEyeHeight(height);
    public void SetWorking(bool working) => notch.SetWorking(working);

    private void Refresh()
    {
        if (closing) return;
        notch.SetSuppressed(enabled && ForegroundIsFullscreen());
    }

    private bool ForegroundIsFullscreen()
    {
        var window = GetForegroundWindow();
        if (window == 0 || window == handle) return false;
        var area = DisplayArea.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(window), DisplayAreaFallback.None);
        if (area is null || !GetWindowRect(window, out var rect)) return false;
        var monitor = area.OuterBounds;
        return rect.Left <= monitor.X && rect.Top <= monitor.Y &&
            rect.Right >= monitor.X + monitor.Width && rect.Bottom >= monitor.Y + monitor.Height &&
            !IsDesktopShell(window);
    }

    // The desktop and taskbar cover the whole display; they are not full-screen apps.
    private static bool IsDesktopShell(nint window)
    {
        var name = new char[64];
        var length = GetClassName(window, name, name.Length);
        var value = length > 0 ? new string(name, 0, length) : "";
        return value is "Progman" or "WorkerW" or "Shell_TrayWnd";
    }

    private nint HandleMessage(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == 0x0312 && wParam == 1) { main.DispatcherQueue.TryEnqueue(notch.Toggle); return 0; }
        if (message == 0x0312 && wParam == 2) { main.DispatcherQueue.TryEnqueue(() => FloatingRequested?.Invoke()); return 0; }
        if (message == 0x0312 && wParam == 3) { main.DispatcherQueue.TryEnqueue(() => TypingRequested?.Invoke()); return 0; }
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    public void Dispose()
    {
        if (closing) return;
        closing = true;
        if (eventHook != 0) UnhookWinEvent(eventHook);
        if (HasShortcut) UnregisterHotKey(handle, 1);
        if (HasFloatingShortcut) UnregisterHotKey(handle, 2);
        UnregisterHotKey(handle, 3);
        RemoveWindowSubclass(handle, subclass, 1);
        notch.Dispose();
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data);
    private delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int objectId, int childId, uint thread, uint time);
    [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, char[] className, int maxCount);
    [DllImport("comctl32")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc callback, nuint id);
    [DllImport("comctl32")] private static extern nint DefSubclassProc(nint hwnd, uint message, nuint wParam, nint lParam);
    [DllImport("user32")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd, out WindowRect rectangle);
    [DllImport("user32")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc callback, uint process, uint thread, uint flags);
    [DllImport("user32")] private static extern bool UnhookWinEvent(nint hook);
}
