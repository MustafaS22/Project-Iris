using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;

namespace Iris.Windows;

/// A fully transparent window backdrop, so floating Iris surfaces are drawn as anti-aliased XAML shapes
/// with no rectangle, border or white edge behind them (the Mac panels are transparent NSPanels).
internal sealed class ClearBackdrop : SystemBackdrop
{
    private global::Windows.UI.Composition.Compositor? compositor;
    private static IntPtr systemQueue;

    // Windows.UI.Composition needs a Windows.System dispatcher queue on the thread; a WinUI 3 app only has the
    // Microsoft.UI one. Without it the first brush creation fails with E_ACCESSDENIED and the app crashes.
    private static void EnsureSystemDispatcherQueue()
    {
        if (global::Windows.System.DispatcherQueue.GetForCurrentThread() is not null || systemQueue != IntPtr.Zero) return;
        var options = new DispatcherQueueOptions { Size = Marshal.SizeOf<DispatcherQueueOptions>(), ThreadType = 2, ApartmentType = 0 };
        _ = CreateDispatcherQueueController(options, ref systemQueue);
    }

    [StructLayout(LayoutKind.Sequential)] private struct DispatcherQueueOptions { public int Size; public int ThreadType; public int ApartmentType; }
    [DllImport("CoreMessaging.dll")] private static extern int CreateDispatcherQueueController(DispatcherQueueOptions options, ref IntPtr controller);

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        EnsureSystemDispatcherQueue();
        compositor ??= new global::Windows.UI.Composition.Compositor();
        connectedTarget.SystemBackdrop = compositor.CreateColorBrush(global::Windows.UI.Color.FromArgb(0, 0, 0, 0));
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        disconnectedTarget.SystemBackdrop = null;
    }
}

internal static class WindowKit
{
    /// A borderless, topmost, taskbar-less, transparent window. noActivate windows never take focus.
    public static void Prepare(Window window, string title, bool noActivate)
    {
        window.Title = title;
        window.SystemBackdrop = new ClearBackdrop();
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = presenter.IsMaximizable = presenter.IsMinimizable = false;
        window.AppWindow.SetPresenter(presenter);
        window.AppWindow.IsShownInSwitchers = false;
        var handle = WindowNative.GetWindowHandle(window);
        // WinUI re-applies WS_DLGFRAME and WS_SYSMENU after any style change from outside (window.log in the VM showed
        // them surviving SetWindowLongPtr), so intercept the style change itself and remove the non-client area.
        SetWindowSubclass(handle, FrameGuard, 7, 0);
        var style = GetWindowLongPtr(handle, -20).ToInt64() | 0x80; // WS_EX_TOOLWINDOW: no taskbar button
        style = noActivate ? style | 0x08000000 : style & ~0x08000000L; // WS_EX_NOACTIVATE
        _ = SetWindowLongPtr(handle, -20, new IntPtr(style));
        // Pure popup: no caption, border, dialog frame or thick frame, so Windows draws no frame at all (the white
        // outline seen around the notch and floating face in the VM), then let DWM honor per-pixel alpha.
        var frame = GetWindowLongPtr(handle, -16).ToInt64();
        frame &= ~(0x00C00000L | 0x00800000L | 0x00400000L | 0x00040000L | 0x00020000L | 0x00010000L | 0x00080000L);
        frame |= 0x80000000L;
        _ = SetWindowLongPtr(handle, -16, new IntPtr(frame));
        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        _ = DwmExtendFrameIntoClientArea(handle, ref margins);
        _ = SetWindowPos(handle, 0, 0, 0, 0, 0, 0x0200 | 0x0001 | 0x0002 | 0x0010 | 0x0020); // FRAMECHANGED
        Polish(window);
    }

    /// DWM frame attributes are reset by style and frame changes, so apply them last, and again after every show.
    public static void Polish(Window window)
    {
        var handle = WindowNative.GetWindowHandle(window);
        StripFrame(handle);
        var none = 1; // DWMWCP_DONOTROUND
        _cornerResult = DwmSetWindowAttribute(handle, 33, ref none, sizeof(int));
        var noBorder = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE: no 1-pixel frame outline
        var border = DwmSetWindowAttribute(handle, 34, ref noBorder, sizeof(int));
        var noShadow = 1; // DWMNCRP_DISABLED
        var shadow = DwmSetWindowAttribute(handle, 2, ref noShadow, sizeof(int));
        Log($"{window.Title}: style=0x{GetWindowLongPtr(handle, -16).ToInt64():X} ex=0x{GetWindowLongPtr(handle, -20).ToInt64():X} corner={_cornerResult} border=0x{border:X} shadow=0x{shadow:X}");
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data);
    private static readonly SubclassProc FrameGuard = FrameGuardProc; // static: the delegate must outlive every window
    private const uint FrameBits = 0x00C00000 | 0x00800000 | 0x00400000 | 0x00040000 | 0x00080000 | 0x00020000 | 0x00010000;

    [StructLayout(LayoutKind.Sequential)] private struct StyleStruct { public uint Old; public uint New; }

    private static nint FrameGuardProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == 0x007C && unchecked((int)(long)wParam) == -16 && lParam != 0) // WM_STYLECHANGING, GWL_STYLE
        {
            var styles = Marshal.PtrToStructure<StyleStruct>(lParam);
            styles.New = (styles.New & ~FrameBits) | 0x80000000;
            Marshal.StructureToPtr(styles, lParam, false);
        }
        else if (message == 0x0083 && wParam != 0) return 0; // WM_NCCALCSIZE: the client area is the whole window
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    [DllImport("comctl32")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32")] private static extern nint DefSubclassProc(nint hwnd, uint message, nuint wParam, nint lParam);

    private static int _cornerResult;
    private static void Log(string line)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AriZe", "Iris");
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "window.log"), DateTime.Now.ToString("HH:mm:ss ") + line + Environment.NewLine);
        }
        catch (Exception) { /* diagnostics only */ }
    }

    /// WinUI re-adds WS_DLGFRAME and WS_SYSMENU when it shows a window (window.log: style 0x84480000), and
    /// WS_DLGFRAME draws the thin white frame seen around the notch and floating face. Remove them last.
    private static void StripFrame(nint handle)
    {
        var frame = GetWindowLongPtr(handle, -16).ToInt64();
        var stripped = (frame & ~(0x00C00000L | 0x00800000L | 0x00400000L | 0x00040000L | 0x00020000L | 0x00010000L | 0x00080000L)) | 0x80000000L;
        if (stripped == frame) return;
        _ = SetWindowLongPtr(handle, -16, new IntPtr(stripped));
        _ = SetWindowPos(handle, 0, 0, 0, 0, 0, 0x0200 | 0x0001 | 0x0002 | 0x0010 | 0x0020); // FRAMECHANGED
    }

    /// Whatever Windows draws at the window edge (a 1-2 pixel outline was seen in the VM) is removed by clipping the
    /// window to a rectangle inset by 2 pixels. Shapes are drawn well inside it.
    public static void MoveAndResize(Window window, global::Windows.Graphics.RectInt32 rect)
    {
        window.AppWindow.MoveAndResize(rect);
        StripFrame(WindowNative.GetWindowHandle(window));
    }

    [DllImport("user32")] private static extern int SetWindowRgn(nint hwnd, nint region, bool redraw);
    [DllImport("gdi32")] private static extern nint CreateRectRgn(int left, int top, int right, int bottom);

    public static void Show(Window window, bool activate)
    {
        window.AppWindow.Show(activate);
        Polish(window);
    }

    [StructLayout(LayoutKind.Sequential)] private struct Margins { public int Left, Right, Top, Bottom; }
    [DllImport("dwmapi")] private static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref Margins margins);
    [DllImport("user32")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

    public static void SetNoActivate(Window window, bool noActivate)
    {
        var handle = WindowNative.GetWindowHandle(window);
        var style = GetWindowLongPtr(handle, -20).ToInt64();
        style = noActivate ? style | 0x08000000 : style & ~0x08000000L;
        _ = SetWindowLongPtr(handle, -20, new IntPtr(style));
    }

    public static double Scale(Window window) => Math.Max(96u, GetDpiForWindow(WindowNative.GetWindowHandle(window))) / 96.0;

    public static bool GetCursor(out (int X, int Y) point)
    {
        var ok = GetCursorPos(out var p);
        point = (p.X, p.Y);
        return ok;
    }

    public static bool LeftButtonDown() => (GetAsyncKeyState(0x01) & 0x8000) != 0;

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [DllImport("user32")] private static extern bool GetCursorPos(out POINT point);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(nint hwnd, int index, IntPtr value);
    [DllImport("dwmapi")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
