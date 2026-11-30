using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using WinRT.Interop;

namespace Iris.Windows;

/// The Windows counterpart of the Mac floating companion (FloatingIrisController / FloatingMotion):
/// a draggable black face over the desktop, a hover control capsule, optional slow roaming and a small
/// typing panel. The face and capsule never take focus; only the typing panel does. Roaming follows the
/// Mac rules: starts after a quiet period, pauses near the pointer, while dragging, while Iris works or
/// speaks, with the controls open, or under Reduce Motion, and uses the same quintic ease.
internal sealed class FloatingCompanion
{
    private const double FaceWidth = 148, FaceHeight = 108, ControlsWidth = 232, ControlsHeight = 44;
    private readonly Window face = new();
    private readonly Window controls = new();
    private readonly Window typing = new();
    private readonly Brush accent;
    private readonly Func<bool> busy;
    private readonly Action<string> ask;
    private readonly Action dictate;
    private readonly Action stop;
    private readonly Action openChat;
    private readonly Border leftEye, rightEye;
    private readonly ScaleTransform leftLid = new(), rightLid = new();
    private readonly TranslateTransform gaze = new();
    private readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly DispatcherTimer blink = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly Button roamButton, voiceButton;
    private readonly TextBox typingBox = new();
    private readonly Random random = new();
    private (PointInt32 Start, PointInt32 End, long Started, double Seconds)? flight;
    private PointInt32? dragOrigin;
    private (int X, int Y)? dragPointer;
    private long nextRoam;
    private long lastInteraction;
    private bool visible, controlsVisible, roaming = true, reduceMotion, closed;
    private bool pressedOnFace, dragged;
    private DispatcherTimer? hideControls;
    private (double X, double Y) look;

    public bool Visible => visible;
    public bool Roaming => roaming;

    public FloatingCompanion(Brush accent, Func<bool> busy, Action<string> ask, Action dictate, Action stop, Action openChat)
    {
        this.accent = accent;
        this.busy = busy;
        this.ask = ask;
        this.dictate = dictate;
        this.stop = stop;
        this.openChat = openChat;

        leftEye = Eye(leftLid);
        rightEye = Eye(rightLid);
        var eyes = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, RenderTransform = gaze, Children = { leftEye, rightEye }
        };
        var surface = new Grid { Background = new SolidColorBrush(Colors.Black), Children = { eyes } };
        surface.PointerPressed += FacePressed;
        surface.PointerMoved += FaceMoved;
        surface.PointerReleased += FaceReleased;
        surface.PointerCanceled += (_, _) => EndDrag();
        surface.PointerEntered += (_, _) => { lastInteraction = Environment.TickCount64; ShowControls(); };
        surface.PointerExited += (_, _) => ScheduleHideControls();
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(surface, "Floating Iris. Drag to move; hover for controls.");
        face.Content = surface;
        Prepare(face, "Iris floating", noActivate: true);

        roamButton = Icon("", "Pause roaming", ToggleRoaming);
        voiceButton = Icon("", "Speak to Iris", () => { lastInteraction = Environment.TickCount64; dictate(); });
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                voiceButton,
                Icon("", "Type to Iris", ShowTyping),
                roamButton,
                Icon("", "Open full chat", () => { Hide(); openChat(); }),
                Icon("", "Hide floating Iris", Hide)
            }
        };
        var dock = new Grid { Background = new SolidColorBrush(Colors.Black), Children = { row } };
        dock.PointerEntered += (_, _) => { lastInteraction = Environment.TickCount64; hideControls?.Stop(); };
        dock.PointerExited += (_, _) => ScheduleHideControls();
        controls.Content = dock;
        Prepare(controls, "Iris floating controls", noActivate: true);

        typingBox.PlaceholderText = "Message Iris…";
        typingBox.AcceptsReturn = false;
        typingBox.MaxLength = 4000;
        typingBox.FontSize = 15;
        typingBox.PreviewKeyDown += TypingKey;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(typingBox, "Message Iris");
        var send = Icon("", "Send", SendTyping);
        var typingRow = new Grid { Padding = new Thickness(14, 10, 8, 10), ColumnSpacing = 6 };
        typingRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        typingRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        typingRow.Children.Add(typingBox);
        Grid.SetColumn(send, 1);
        typingRow.Children.Add(send);
        typing.Content = new Grid { Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20)), Children = { typingRow } };
        Prepare(typing, "Iris typing", noActivate: false);
        typing.Activated += (_, args) => { if (args.WindowActivationState == WindowActivationState.Deactivated) typing.AppWindow.Hide(); };

        tick.Tick += (_, _) => Step();
        blink.Tick += (_, _) => Blink();
        face.Closed += (_, _) => closed = true;
    }

    private Border Eye(ScaleTransform lid) => new()
    {
        Width = 20, Height = 32, CornerRadius = new CornerRadius(10), Background = accent,
        RenderTransformOrigin = new global::Windows.Foundation.Point(.5, .5), RenderTransform = lid
    };

    private Button Icon(string glyph, string name, Action action)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = glyph, FontSize = 15, FontFamily = new FontFamily("Segoe Fluent Icons,Segoe MDL2 Assets") },
            Width = 38, Height = 36, Padding = new Thickness(0), CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0), UseSystemFocusVisuals = false, FocusVisualPrimaryThickness = new Thickness(0), FocusVisualSecondaryThickness = new Thickness(0)
        };
        button.Resources["ButtonBackgroundPointerOver"] = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 38, 38, 38));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name);
        ToolTipService.SetToolTip(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    public void Configure(bool allowMotion, bool roam)
    {
        reduceMotion = !allowMotion;
        roaming = roam;
        roamButton.Content = new FontIcon
        {
            Glyph = roaming ? "" : "", FontSize = 15, FontFamily = new FontFamily("Segoe Fluent Icons,Segoe MDL2 Assets")
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(roamButton, roaming ? "Pause roaming" : "Resume roaming");
        ToolTipService.SetToolTip(roamButton, roaming ? "Pause roaming" : "Resume roaming");
        if (reduceMotion) { flight = null; blink.Stop(); gaze.X = gaze.Y = 0; }
        else if (visible) blink.Start();
    }

    /// Raised when the user pauses or resumes roaming from the dock, so the setting persists.
    public event Action<bool>? RoamingChanged;

    public void Toggle() { if (visible) Hide(); else Show(); }

    public void Show()
    {
        if (closed) return;
        var scale = Scale();
        var area = Area(null);
        var size = new SizeInt32((int)(FaceWidth * scale), (int)(FaceHeight * scale));
        var origin = new PointInt32(area.X + area.Width - size.Width - (int)(30 * scale), area.Y + area.Height - size.Height - (int)(130 * scale));
        face.AppWindow.MoveAndResize(new RectInt32(origin.X, origin.Y, size.Width, size.Height));
        Round(face, size.Width, size.Height, 44 * scale);
        face.AppWindow.Show(false);
        visible = true;
        lastInteraction = Environment.TickCount64;
        nextRoam = Environment.TickCount64 + 7000;
        tick.Start();
        if (!reduceMotion) blink.Start();
    }

    public void Hide()
    {
        visible = false;
        tick.Stop();
        blink.Stop();
        flight = null;
        HideControlsNow();
        if (!closed) { face.AppWindow.Hide(); typing.AppWindow.Hide(); }
    }

    public void ShowTyping()
    {
        if (closed) return;
        if (!visible) Show();
        HideControlsNow();
        flight = null;
        var scale = Scale();
        var f = face.AppWindow.Position;
        var fs = face.AppWindow.Size;
        var area = Area(f);
        var width = (int)(400 * scale);
        var height = (int)(60 * scale);
        // Choose a free side: right of the face unless that would leave the display.
        var x = f.X + fs.Width + (int)(10 * scale);
        if (x + width > area.X + area.Width) x = f.X - width - (int)(10 * scale);
        x = Math.Clamp(x, area.X, Math.Max(area.X, area.X + area.Width - width));
        var y = Math.Clamp(f.Y + (fs.Height - height) / 2, area.Y, Math.Max(area.Y, area.Y + area.Height - height));
        typing.AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
        Round(typing, width, height, 22 * scale);
        typing.AppWindow.Show(true);
        typingBox.Text = "";
        typingBox.Focus(FocusState.Programmatic);
    }

    private void TypingKey(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == global::Windows.System.VirtualKey.Enter) { args.Handled = true; SendTyping(); }
        else if (args.Key == global::Windows.System.VirtualKey.Escape) { args.Handled = true; typing.AppWindow.Hide(); }
    }

    private void SendTyping()
    {
        var text = typingBox.Text.Trim();
        if (text.Length is < 1 or > 4000) return;
        typing.AppWindow.Hide();
        ask(text);
    }

    private void ToggleRoaming()
    {
        Configure(!reduceMotion, !roaming);
        RoamingChanged?.Invoke(roaming);
    }

    // ---- Drag: one owner moves the face, using real screen coordinates ----

    private void FacePressed(object sender, PointerRoutedEventArgs args)
    {
        if (!GetCursorPos(out var p)) return;
        ((UIElement)sender).CapturePointer(args.Pointer);
        pressedOnFace = true;
        dragged = false;
        dragPointer = (p.X, p.Y);
        dragOrigin = face.AppWindow.Position;
        flight = null;
        lastInteraction = Environment.TickCount64;
    }

    private void FaceMoved(object sender, PointerRoutedEventArgs args)
    {
        if (!pressedOnFace || dragPointer is not { } start || dragOrigin is not { } origin || !GetCursorPos(out var p)) return;
        var dx = p.X - start.X;
        var dy = p.Y - start.Y;
        if (!dragged && Math.Abs(dx) + Math.Abs(dy) < 4) return;
        dragged = true;
        HideControlsNow();
        var size = face.AppWindow.Size;
        var area = Area(origin);
        var x = Math.Clamp(origin.X + dx, area.X, Math.Max(area.X, area.X + area.Width - size.Width));
        var y = Math.Clamp(origin.Y + dy, area.Y, Math.Max(area.Y, area.Y + area.Height - size.Height));
        var previous = face.AppWindow.Position;
        face.AppWindow.Move(new PointInt32(x, y));
        // Gaze follows actual (clamped) movement, as in FloatingDragGaze.
        look = ((x - previous.X) * 3.0, (y - previous.Y) * 3.0);
    }

    private void FaceReleased(object sender, PointerRoutedEventArgs args)
    {
        ((UIElement)sender).ReleasePointerCapture(args.Pointer);
        var wasDrag = dragged;
        EndDrag();
        if (!wasDrag) { if (controlsVisible) HideControlsNow(); else ShowControls(); }
    }

    private void EndDrag()
    {
        pressedOnFace = false;
        dragOrigin = null;
        dragPointer = null;
        dragged = false;
        look = (0, 0);
        lastInteraction = Environment.TickCount64;
        nextRoam = lastInteraction + 9000;
    }

    // ---- Hover dock ----

    private void ShowControls()
    {
        if (closed || !visible) return;
        hideControls?.Stop();
        var scale = Scale();
        var f = face.AppWindow.Position;
        var fs = face.AppWindow.Size;
        var area = Area(f);
        var width = (int)(ControlsWidth * scale);
        var height = (int)(ControlsHeight * scale);
        var x = Math.Clamp(f.X + (fs.Width - width) / 2, area.X, Math.Max(area.X, area.X + area.Width - width));
        var y = f.Y + fs.Height + (int)(6 * scale);
        if (y + height > area.Y + area.Height) y = f.Y - height - (int)(6 * scale); // flip above near the bottom edge
        controls.AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
        Round(controls, width, height, height / 2.0);
        controls.AppWindow.Show(false);
        controlsVisible = true;
    }

    private void ScheduleHideControls()
    {
        hideControls?.Stop();
        hideControls = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        hideControls.Tick += (_, _) =>
        {
            hideControls?.Stop();
            if (!PointerOver(face.AppWindow) && !PointerOver(controls.AppWindow)) HideControlsNow();
        };
        hideControls.Start();
    }

    private void HideControlsNow()
    {
        hideControls?.Stop();
        controlsVisible = false;
        if (!closed) controls.AppWindow.Hide();
    }

    private static bool PointerOver(AppWindow window)
    {
        if (!window.IsVisible || !GetCursorPos(out var p)) return false;
        var pos = window.Position;
        var size = window.Size;
        return p.X >= pos.X && p.X < pos.X + size.Width && p.Y >= pos.Y && p.Y < pos.Y + size.Height;
    }

    // ---- Per-frame: roaming flights and gaze ----

    private void Step()
    {
        if (closed || !visible) return;
        var now = Environment.TickCount64;
        var nearby = false;
        if (GetCursorPos(out var cursor))
        {
            var pos = face.AppWindow.Position;
            var size = face.AppWindow.Size;
            var scale = Scale();
            var px = 85 * scale;
            var py = 65 * scale;
            nearby = cursor.X >= pos.X - px && cursor.X < pos.X + size.Width + px && cursor.Y >= pos.Y - py && cursor.Y < pos.Y + size.Height + py;
            if (!reduceMotion && nearby && !dragged) PointerGaze(cursor, pos, size);
        }
        var buttons = (GetAsyncKeyState(0x01) & 0x8000) != 0;
        if (nearby || controlsVisible) lastInteraction = now;
        var interrupted = reduceMotion || pressedOnFace || nearby || controlsVisible || buttons || busy() || typing.AppWindow.IsVisible;
        if (interrupted) flight = null;

        if (flight is { } current)
        {
            var t = Math.Clamp((now - current.Started) / 1000.0 / Math.Max(.01, current.Seconds), 0, 1);
            var eased = t * t * t * (t * (t * 6 - 15) + 10);
            var x = (int)Math.Round(current.Start.X + (current.End.X - current.Start.X) * eased);
            var y = (int)Math.Round(current.Start.Y + (current.End.Y - current.Start.Y) * eased);
            face.AppWindow.Move(new PointInt32(x, y));
            // Look in the direction of travel, fading in at departure and out at arrival.
            var dx = current.End.X - current.Start.X;
            var dy = current.End.Y - current.Start.Y;
            var distance = Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (distance > 1 && t > 0 && t < 1)
            {
                var strength = Math.Min(Ease(t / .12), Ease((1 - t) / .15));
                look = (dx / distance * 9 * strength, dy / distance * 6 * strength);
            }
            if (t >= 1) { flight = null; nextRoam = now + random.Next(8000, 14000); look = (0, 0); }
        }
        else if (roaming && !interrupted && now >= nextRoam && now - lastInteraction > 4000)
        {
            var pos = face.AppWindow.Position;
            var size = face.AppWindow.Size;
            var area = Area(pos);
            var scale = Scale();
            PointInt32 target = random.Next(0, 3) == 0
                ? new(area.X + random.Next(0, Math.Max(1, area.Width - size.Width)), area.Y + random.Next(0, Math.Max(1, area.Height - size.Height)))
                : new(pos.X + random.Next(-(int)(240 * scale), (int)(240 * scale)), pos.Y + random.Next(-(int)(120 * scale), (int)(120 * scale)));
            target = new(Math.Clamp(target.X, area.X, Math.Max(area.X, area.X + area.Width - size.Width)),
                Math.Clamp(target.Y, area.Y, Math.Max(area.Y, area.Y + area.Height - size.Height)));
            var travel = Math.Sqrt(Math.Pow(target.X - pos.X, 2) + Math.Pow(target.Y - pos.Y, 2)) / scale;
            flight = (pos, target, now, Math.Max(2.4, Math.Min(6, travel / 230)));
        }
        else if (!nearby && !pressedOnFace) look = (look.X * .85, look.Y * .85);

        // Frame-rate-independent easing toward the target gaze.
        gaze.X += (look.X - gaze.X) * .25;
        gaze.Y += (look.Y - gaze.Y) * .25;
    }

    private void PointerGaze((int X, int Y) cursor, PointInt32 pos, SizeInt32 size)
    {
        var dx = cursor.X - (pos.X + size.Width / 2.0);
        var dy = cursor.Y - (pos.Y + size.Height / 2.0);
        var distance = Math.Sqrt(dx * dx + dy * dy);
        var influence = Math.Clamp(1 - (distance - 40) / 260, 0, 1);
        if (distance < 1) { look = (0, 0); return; }
        look = (dx / distance * 9 * influence, dy / distance * 6 * influence);
    }

    private static double Ease(double value)
    {
        var x = Math.Clamp(value, 0, 1);
        return x * x * x * (x * (x * 6 - 15) + 10);
    }

    // Mac cadence: a brief blink every 15 seconds.
    private void Blink()
    {
        if (reduceMotion || !visible) return;
        var board = new Storyboard();
        foreach (var lid in new[] { leftLid, rightLid })
        {
            var close = new DoubleAnimation { From = 1, To = .1, Duration = TimeSpan.FromMilliseconds(80), AutoReverse = true, EnableDependentAnimation = true };
            Storyboard.SetTarget(close, lid);
            Storyboard.SetTargetProperty(close, "ScaleY");
            board.Children.Add(close);
        }
        board.Begin();
    }

    // ---- Window plumbing ----

    private static void Prepare(Window window, string title, bool noActivate)
    {
        window.Title = title;
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = presenter.IsMaximizable = presenter.IsMinimizable = false;
        window.AppWindow.SetPresenter(presenter);
        window.AppWindow.IsShownInSwitchers = false;
        window.AppWindow.Closing += (_, args) => { args.Cancel = true; window.AppWindow.Hide(); };
        var handle = WindowNative.GetWindowHandle(window);
        var none = 1; // DWMWCP_DONOTROUND
        _ = DwmSetWindowAttribute(handle, 33, ref none, sizeof(int));
        var noBorder = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        _ = DwmSetWindowAttribute(handle, 34, ref noBorder, sizeof(int));
        var style = GetWindowLongPtr(handle, -20).ToInt64() | 0x80; // WS_EX_TOOLWINDOW: no taskbar button
        if (noActivate) style |= 0x08000000; // WS_EX_NOACTIVATE: never steal focus from the user's app
        _ = SetWindowLongPtr(handle, -20, new IntPtr(style));
        // The 1-pixel white edge seen on the face and typing panel is the window class background brush showing
        // around the XAML surface; make it black.
        _ = SetClassLongPtr(handle, -10, GetStockObject(4)); // GCLP_HBRBACKGROUND, BLACK_BRUSH
    }

    private static void Round(Window window, int width, int height, double radius)
    {
        var handle = WindowNative.GetWindowHandle(window);
        var region = CreateRoundRectRgn(0, 0, width + 1, height + 1, (int)(radius * 2), (int)(radius * 2));
        _ = SetWindowRgn(handle, region, true); // the system owns the region after this call
    }

    private double Scale() => Math.Max(96u, GetDpiForWindow(WindowNative.GetWindowHandle(face))) / 96.0;

    private RectInt32 Area(PointInt32? near)
    {
        var rect = near is { } p
            ? new RectInt32(p.X, p.Y, 1, 1)
            : new RectInt32(face.AppWindow.Position.X, face.AppWindow.Position.Y, 1, 1);
        return DisplayArea.GetFromRect(rect, DisplayAreaFallback.Primary).WorkArea;
    }

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    private static bool GetCursorPos(out (int X, int Y) point)
    {
        var ok = GetCursorPosNative(out var p);
        point = (p.X, p.Y);
        return ok;
    }

    [DllImport("user32", EntryPoint = "GetCursorPos")] private static extern bool GetCursorPosNative(out POINT point);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(nint hwnd, int index, IntPtr value);
    [DllImport("user32")] private static extern int SetWindowRgn(nint hwnd, nint region, bool redraw);
    [DllImport("user32", EntryPoint = "SetClassLongPtrW")] private static extern IntPtr SetClassLongPtr(nint hwnd, int index, IntPtr value);
    [DllImport("gdi32")] private static extern IntPtr GetStockObject(int index);
    [DllImport("gdi32")] private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
    [DllImport("dwmapi")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
