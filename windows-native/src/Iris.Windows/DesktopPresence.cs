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
    private readonly Window capsule = new();
    private readonly Border left;
    private readonly Border right;
    private readonly Border activityBorder;
    private readonly Brush accent;
    private readonly ScaleTransform leftScale = new();
    private readonly ScaleTransform rightScale = new();
    private readonly DispatcherTimer blink = new() { Interval = TimeSpan.FromSeconds(5.1) };
    private readonly nint handle;
    private readonly SubclassProc subclass;
    private readonly WinEventProc foreground;
    private readonly nint eventHook;
    private bool enabled;
    private bool closing;

    public bool HasShortcut { get; }
    public bool HasFloatingShortcut { get; }
    // Ctrl+Alt+F summons the floating companion; Ctrl+Alt+T opens its typing panel (Mac: Control-Option-F / T).
    public event Action? FloatingRequested;
    public event Action? TypingRequested;

    public DesktopPresence(MainWindow main, Brush accent)
    {
        this.main = main;
        this.accent = accent;
        left = Eye(accent, leftScale);
        right = Eye(accent, rightScale);
        var eyes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Center };
        eyes.Children.Add(left);
        eyes.Children.Add(right);
        // Mac notch: true black, attached to the top edge, rounded lower corners, quiet when idle.
        var black = new SolidColorBrush(Microsoft.UI.Colors.Black);
        var button = new Button
        {
            Content = eyes, CornerRadius = new CornerRadius(0, 0, 16, 16), HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch, Background = black, BorderThickness = new Thickness(0), Padding = new Thickness(0, 2, 0, 0)
        };
        // No system focus rectangle: it drew a white square outline around the black notch.
        button.UseSystemFocusVisuals = false;
        button.FocusVisualPrimaryThickness = new Thickness(0);
        button.FocusVisualSecondaryThickness = new Thickness(0);
        button.Resources["ButtonBackgroundPointerOver"] = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 18, 18, 18));
        button.Resources["ButtonBackgroundPressed"] = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 24, 24, 24));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, "Open Iris");
        button.Click += (_, _) => BringForward();
        activityBorder = new Border
        {
            CornerRadius = new CornerRadius(0, 0, 18, 18), Background = black,
            Child = button
        };
        capsule.Content = new Grid { Children = { activityBorder }, Background = black, RequestedTheme = ElementTheme.Dark };
        capsule.Title = "Iris capsule";
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = presenter.IsMaximizable = presenter.IsMinimizable = false;
        capsule.AppWindow.SetPresenter(presenter);
        capsule.AppWindow.IsShownInSwitchers = false;
        // Remove Windows 11's rounded frame and 1-pixel light border so only the black notch shows.
        var capsuleHandle = WindowNative.GetWindowHandle(capsule);
        var noRound = 1; // DWMWCP_DONOTROUND
        _ = DwmSetWindowAttribute(capsuleHandle, 33, ref noRound, sizeof(int));
        var noBorder = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        _ = DwmSetWindowAttribute(capsuleHandle, 34, ref noBorder, sizeof(int));
        _ = SetClassLongPtr(capsuleHandle, -10, GetStockObject(4)); // black class brush: no white edge
        capsule.AppWindow.Closing += (_, args) =>
        {
            if (closing) return;
            args.Cancel = true;
            capsule.AppWindow.Hide();
        };
        blink.Tick += (_, _) => Blink();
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
        main.AppWindow.Changed += (_, args) => { if (args.DidPositionChange && enabled) Refresh(); };
    }

    public void Configure(bool show, bool reduceMotion)
    {
        enabled = show;
        if (show && !reduceMotion) blink.Start();
        else blink.Stop();
        Refresh();
    }

    public void SetEyeHeight(double height) => left.Height = right.Height = height;

    public void SetWorking(bool working)
    {
        activityBorder.BorderThickness = working ? new Thickness(1.5, 0, 1.5, 1.5) : new Thickness(0);
        activityBorder.BorderBrush = working ? accent : null;
    }

    private void Blink()
    {
        if (!capsule.AppWindow.IsVisible) return;
        foreach (var target in new[] { leftScale, rightScale })
        {
            var animation = new DoubleAnimation
            {
                To = 0.23, Duration = new Duration(TimeSpan.FromMilliseconds(85)), AutoReverse = true,
                EnableDependentAnimation = true
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, "ScaleY");
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin();
        }
    }

    private void BringForward()
    {
        if (closing) return;
        if (main.AppWindow.Presenter is OverlappedPresenter presenter && presenter.State == OverlappedPresenterState.Minimized)
            presenter.Restore();
        main.Activate();
    }

    private void Refresh()
    {
        if (closing) return;
        if (!enabled || ForegroundIsFullscreen()) { capsule.AppWindow.Hide(); return; }
        var area = DisplayArea.GetFromWindowId(main.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var scale = Math.Max(96u, GetDpiForWindow(handle)) / 96.0;
        var width = (int)Math.Round(124 * scale);
        var height = (int)Math.Round(34 * scale);
        capsule.AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - width) / 2, area.Y, width, height));
        if (!capsule.AppWindow.IsVisible) capsule.AppWindow.Show(false);
    }

    private bool ForegroundIsFullscreen()
    {
        var window = GetForegroundWindow();
        if (window == 0 || window == handle || window == WindowNative.GetWindowHandle(capsule)) return false;
        var area = DisplayArea.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(window), DisplayAreaFallback.None);
        if (area is null || !GetWindowRect(window, out var rect)) return false;
        var monitor = area.OuterBounds;
        return rect.Left <= monitor.X && rect.Top <= monitor.Y &&
            rect.Right >= monitor.X + monitor.Width && rect.Bottom >= monitor.Y + monitor.Height;
    }

    private nint HandleMessage(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == 0x0312 && wParam == 1)
        {
            main.DispatcherQueue.TryEnqueue(BringForward);
            return 0;
        }
        if (message == 0x0312 && wParam == 2) { main.DispatcherQueue.TryEnqueue(() => FloatingRequested?.Invoke()); return 0; }
        if (message == 0x0312 && wParam == 3) { main.DispatcherQueue.TryEnqueue(() => TypingRequested?.Invoke()); return 0; }
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private static Border Eye(Brush accent, ScaleTransform transform) => new()
    {
        Width = 5, Height = 11, CornerRadius = new CornerRadius(2.5), Background = accent,
        RenderTransform = transform, RenderTransformOrigin = new global::Windows.Foundation.Point(0.5, 0.5)
    };

    public void Dispose()
    {
        if (closing) return;
        closing = true;
        blink.Stop();
        if (eventHook != 0) UnhookWinEvent(eventHook);
        if (HasShortcut) UnregisterHotKey(handle, 1);
        if (HasFloatingShortcut) UnregisterHotKey(handle, 2);
        UnregisterHotKey(handle, 3);
        RemoveWindowSubclass(handle, subclass, 1);
        capsule.Close();
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data);
    private delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int objectId, int childId, uint thread, uint time);
    [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32", EntryPoint = "SetClassLongPtrW")] private static extern IntPtr SetClassLongPtr(nint hwnd, int index, IntPtr value);
    [DllImport("gdi32")] private static extern IntPtr GetStockObject(int index);
    [DllImport("dwmapi")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
    [DllImport("comctl32")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc callback, nuint id);
    [DllImport("comctl32")] private static extern nint DefSubclassProc(nint hwnd, uint message, nuint wParam, nint lParam);
    [DllImport("user32")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd, out WindowRect rectangle);
    [DllImport("user32")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc callback, uint process, uint thread, uint flags);
    [DllImport("user32")] private static extern bool UnhookWinEvent(nint hook);
}
