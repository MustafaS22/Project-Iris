using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using Windows.Graphics;
using WinRT.Interop;

namespace Iris.Windows;

/// The Windows counterpart of the Mac notch (NotchAppearance, IrisViews): a true-black surface fixed to the top
/// edge of the display. At rest it is a quiet pill with the Iris eyes on the left and a sparkle on the right. Click,
/// or Ctrl+Alt+Space, and it grows (0.32 s ease) into a panel: eyes, a Home / Chat / Agents mode pill, workspace,
/// settings and collapse controls, then Home or Chat. Its upper corners flare out into the display edge exactly like
/// IrisNotchShape. Escape or clicking elsewhere collapses it. The compact pill never takes keyboard focus.
internal sealed class NotchSurface
{
    private const double CompactWidth = 168, CompactHeight = 34, ExpandedWidth = 580, ExpandedHeight = 456;
    private const double Shoulder = 10, CompactRadius = 14, ExpandedRadius = 26, Seconds = 0.32;

    private static readonly Brush Ink = new SolidColorBrush(Colors.Black);
    private static readonly Brush Text = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247));
    private static readonly Brush Muted = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 176, 176, 184));
    private static readonly Brush Surface = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 34, 34, 34));
    private static readonly Brush Control = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 48, 48, 48));
    private static readonly Brush Edge = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 58, 58, 58));
    private static readonly Brush Clear = new SolidColorBrush(Colors.Transparent);
    private static readonly Brush Pill = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 180, 214, 255));
    private static readonly Brush PillText = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 16, 24, 39));
    private static readonly FontFamily Icons = new("Segoe Fluent Icons,Segoe MDL2 Assets");

    private readonly MainWindow main;
    private readonly Window window = new();
    private readonly Brush accent;
    private readonly Grid root = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, RequestedTheme = ElementTheme.Dark };
    private readonly Path shape = new() { Fill = Ink };
    private readonly Grid header = new() { Height = 38, VerticalAlignment = VerticalAlignment.Top };
    private readonly Border leftEye, rightEye;
    private readonly ScaleTransform leftLid = new(), rightLid = new();
    private readonly TranslateTransform gaze = new();
    private readonly StackPanel compactTail = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Height = 34 };
    private readonly TextBlock activity = new() { FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Medium, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 90 };
    private readonly Path sparkle = new();
    private readonly Grid controls = new() { Visibility = Visibility.Collapsed };
    private readonly Border modes = new();
    private readonly Grid body = new() { Margin = new Thickness(26, 52, 26, 20), Opacity = 0, Visibility = Visibility.Collapsed };
    private readonly DispatcherTimer frame = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly DispatcherTimer blink = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly TextBox input = new();
    private readonly ScrollViewer transcriptScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Disabled };
    private readonly StackPanel transcript = new() { Spacing = 14 };
    private readonly StackPanel home = new() { Spacing = 18 };
    private readonly Grid chat = new() { RowSpacing = 12, Visibility = Visibility.Collapsed };
    private readonly StackPanel chatGreeting = new() { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock providerLabel = new() { FontSize = 12, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button send;
    private readonly List<Button> modeButtons = [];
    private string tab = "home";
    private double progress;       // 0 compact, 1 expanded (eased on read)
    private double target;
    private long started;
    private long expandedAt;
    private double from;
    private bool reduceMotion, enabled, working, suppressed, closed;
    private (double X, double Y) look;

    public bool Expanded => target > 0;
    public event Action? ExpandedChanged;

    public NotchSurface(MainWindow main, Brush accent)
    {
        this.main = main;
        this.accent = accent;
        leftEye = Eye(leftLid);
        rightEye = Eye(rightLid);
        send = IconButton("", "Send", SubmitInput, 36);
        send.Background = Control;
        send.CornerRadius = new CornerRadius(18);

        BuildHeader();
        BuildHome();
        BuildChat();
        body.Children.Add(home);
        body.Children.Add(chat);

        root.Children.Add(shape);
        root.Children.Add(header);
        root.Children.Add(body);
        root.Width = CompactWidth;
        root.Height = CompactHeight;
        root.Tapped += (_, _) => { if (!Expanded) Expand("home"); };
        root.KeyDown += (_, args) => { if (args.Key == global::Windows.System.VirtualKey.Escape) { args.Handled = true; Collapse(); } };
        AutomationProperties.SetName(root, "Iris notch");
        ApplyShape(0);
        window.Content = root;
        WindowKit.Prepare(window, "Iris notch", noActivate: true);
        window.Activated += (_, args) =>
        {
            if (args.WindowActivationState == WindowActivationState.Deactivated && Expanded && Environment.TickCount64 - expandedAt > 400) Collapse();
        };
        window.AppWindow.Closing += (_, args) => { if (!closed) { args.Cancel = true; window.AppWindow.Hide(); } };
        frame.Tick += (_, _) => Animate();
        tick.Tick += (_, _) => Gaze();
        blink.Tick += (_, _) => Blink();
        main.ChatUpdated += () => { if (Expanded) RenderChat(); };
    }

    // ---------------------------------------------------------------- layout

    private Border Eye(ScaleTransform lid) => new()
    {
        Width = 6, Height = 11, CornerRadius = new CornerRadius(3), Background = accent,
        RenderTransformOrigin = new global::Windows.Foundation.Point(.5, .5), RenderTransform = lid
    };

    private void BuildHeader()
    {
        var eyes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center, RenderTransform = gaze, Children = { leftEye, rightEye } };
        var eyeHost = new Border { Width = 48, Height = 34, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(20, 0, 0, 0), Child = eyes, Background = Clear };
        eyeHost.Tapped += (_, args) => { args.Handled = true; if (Expanded) Collapse(); else Expand("home"); };
        AutomationProperties.SetName(eyeHost, "Iris");

        var star = new PathFigure { StartPoint = new global::Windows.Foundation.Point(6, 0), IsClosed = true };
        foreach (var (x, y) in new[] { (7.6, 4.4), (12.0, 6.0), (7.6, 7.6), (6.0, 12.0), (4.4, 7.6), (0.0, 6.0), (4.4, 4.4), (6.0, 0.0) })
            star.Segments.Add(new LineSegment { Point = new global::Windows.Foundation.Point(x, y) });
        sparkle.Data = new PathGeometry { Figures = { star } };
        sparkle.Fill = accent;
        sparkle.Width = 12;
        sparkle.Height = 12;
        sparkle.Stretch = Stretch.Uniform;
        sparkle.VerticalAlignment = VerticalAlignment.Center;
        sparkle.Margin = new Thickness(0, 0, 18, 0);
        compactTail.Children.Add(activity);
        compactTail.Children.Add(sparkle);
        compactTail.Margin = new Thickness(0, 0, 10, 0);

        var pill = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var (key, glyph, label) in new[] { ("home", "", "Home"), ("chat", "", "Chat with Iris"), ("agents", "", "Agents") })
        {
            var button = IconButton(glyph, label, () => { if (key == "agents") { main.OpenWorkspace("agents"); Collapse(); } else SelectTab(key, true); }, 32, 30);
            button.Tag = key;
            button.CornerRadius = new CornerRadius(15);
            modeButtons.Add(button);
            pill.Children.Add(button);
        }
        modes.Child = pill;
        modes.Background = Surface;
        modes.CornerRadius = new CornerRadius(18);
        modes.Padding = new Thickness(3);
        modes.HorizontalAlignment = HorizontalAlignment.Left;
        modes.VerticalAlignment = VerticalAlignment.Center;
        modes.Margin = new Thickness(74, 0, 0, 0);

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        tools.Children.Add(IconButton("", "Open workspace", () => { main.OpenWorkspace("chat"); Collapse(); }, 30, 30));
        tools.Children.Add(IconButton("", "Quick settings", () => { main.OpenWorkspace("settings"); Collapse(); }, 30, 30));
        tools.Children.Add(IconButton("", "Collapse Iris · Escape", () => Collapse(), 30, 30));
        controls.Children.Add(modes);
        controls.Children.Add(tools);

        header.Children.Add(compactTail);
        header.Children.Add(controls);
        header.Children.Add(eyeHost);
    }

    private void BuildHome()
    {
        var greeting = new TextBlock { FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Text };
        var date = new TextBlock { FontSize = 12, Foreground = Muted };
        home.Loaded += (_, _) => { greeting.Text = Greeting(); date.Text = DateTime.Now.ToString("dddd, MMM d"); };
        var ask = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Background = Pill, Foreground = PillText,
            CornerRadius = new CornerRadius(22), MinHeight = 42, Padding = new Thickness(18, 0, 18, 0), BorderThickness = new Thickness(0),
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children =
                { new FontIcon { Glyph = "", FontSize = 15, FontFamily = Icons, Foreground = PillText }, new TextBlock { Text = "New question", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = PillText } } }
        };
        Style(ask, Pill, new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 200, 225, 255)));
        ask.Click += (_, _) => { main.NewFromSurface(); SelectTab("chat", true); };
        var mic = IconButton("", "Speak to Iris", () => { Collapse(); main.DictateFromSurface(); }, 40, 40);
        mic.Background = Surface;
        mic.CornerRadius = new CornerRadius(20);
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(ask);
        Grid.SetColumn(mic, 1);
        row.Children.Add(mic);

        var recentTitle = new TextBlock { FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.Medium, Foreground = Text, TextTrimming = TextTrimming.CharacterEllipsis };
        var recent = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Surface, BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(12), Padding = new Thickness(14), Visibility = Visibility.Collapsed,
            Content = new Grid
            {
                ColumnSpacing = 12, ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }, new ColumnDefinition { Width = GridLength.Auto } },
                Children =
                {
                    new FontIcon { Glyph = "", FontSize = 15, FontFamily = Icons, Foreground = accent, VerticalAlignment = VerticalAlignment.Center },
                    InColumn(new StackPanel { Spacing = 3, Children = { new TextBlock { Text = "Continue your conversation", FontSize = 11, Foreground = Muted }, recentTitle } }, 1),
                    InColumn(new FontIcon { Glyph = "", FontSize = 11, FontFamily = Icons, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center }, 2)
                }
            }
        };
        Style(recent, Surface, Control);
        recent.Click += (_, _) => { main.ResumeRecentFromSurface(); SelectTab("chat", true); };
        refreshHome = () =>
        {
            var title = main.RecentTitle;
            recent.Visibility = title is null ? Visibility.Collapsed : Visibility.Visible;
            recentTitle.Text = title ?? "";
            status.Text = main.ProviderReady ? main.ProviderName + " ready" : "Connect your AI to start chatting";
            dot.Fill = main.ProviderReady ? accent : new SolidColorBrush(Colors.Orange);
            greeting.Text = Greeting();
            date.Text = DateTime.Now.ToString("dddd, MMM d");
        };
        var statusRow = new Grid { ColumnSpacing = 7 };
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.Children.Add(dot);
        Grid.SetColumn(status, 1);
        statusRow.Children.Add(status);
        var setup = LinkButton("Settings", () => { main.OpenWorkspace("settings"); Collapse(); });
        Grid.SetColumn(setup, 2);
        statusRow.Children.Add(setup);

        home.Children.Add(new StackPanel { Spacing = 7, Children = { greeting, date } });
        home.Children.Add(row);
        home.Children.Add(recent);
        home.Children.Add(statusRow);
    }

    private readonly TextBlock status = new() { FontSize = 11, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center };
    private readonly Microsoft.UI.Xaml.Shapes.Ellipse dot = new() { Width = 5, Height = 5, VerticalAlignment = VerticalAlignment.Center };
    private Action refreshHome = () => { };

    private void BuildChat()
    {
        chat.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        chat.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        chat.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        chatGreeting.Children.Add(new TextBlock { Text = "What’s on your mind?", FontSize = 26, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = Text, TextWrapping = TextWrapping.Wrap });
        chatGreeting.Children.Add(new TextBlock { Text = "Work through an idea, ask about your knowledge, or attach a file.", FontSize = 14, Foreground = Muted, TextWrapping = TextWrapping.Wrap });
        transcriptScroll.Content = transcript;
        transcriptScroll.Visibility = Visibility.Collapsed;
        chat.Children.Add(chatGreeting);
        chat.Children.Add(transcriptScroll);

        input.PlaceholderText = "Message Iris…";
        input.AcceptsReturn = true;
        input.TextWrapping = TextWrapping.Wrap;
        input.MinHeight = 44;
        input.MaxHeight = 96;
        input.FontSize = 15;
        input.BorderThickness = new Thickness(0);
        input.Background = Clear;
        input.Padding = new Thickness(10, 10, 10, 4);
        foreach (var key in new[] { "TextControlBackgroundFocused", "TextControlBackgroundPointerOver", "TextControlBorderBrushFocused", "TextControlBorderBrushPointerOver" })
            input.Resources[key] = Clear;
        input.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
        AutomationProperties.SetName(input, "Message Iris");
        input.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == global::Windows.System.VirtualKey.Escape) { args.Handled = true; Collapse(); return; }
            if (args.Key != global::Windows.System.VirtualKey.Enter) return;
            var shift = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.Shift);
            if (shift.HasFlag(global::Windows.UI.Core.CoreVirtualKeyStates.Down)) return;
            args.Handled = true;
            SubmitInput();
        };

        var mic = IconButton("", "Speak to Iris", () => { Collapse(); main.DictateFromSurface(); }, 36);
        var tools = new Grid { Margin = new Thickness(4, 0, 4, 4) };
        tools.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { mic } });
        send.HorizontalAlignment = HorizontalAlignment.Right;
        tools.Children.Add(send);
        var composer = new Border
        {
            Background = Surface, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(22), Padding = new Thickness(6, 2, 6, 2),
            Child = new StackPanel { Children = { input, tools } }
        };
        Grid.SetRow(composer, 1);
        chat.Children.Add(composer);

        var footer = new Grid { Margin = new Thickness(2, 0, 2, 0) };
        footer.Children.Add(providerLabel);
        var full = LinkButton("Full conversation", () => { main.OpenWorkspace("chat"); Collapse(); });
        full.HorizontalAlignment = HorizontalAlignment.Right;
        footer.Children.Add(full);
        Grid.SetRow(footer, 2);
        chat.Children.Add(footer);
    }

    // ---------------------------------------------------------------- state

    public void Configure(bool show, bool noMotion)
    {
        enabled = show;
        reduceMotion = noMotion;
        if (show && !noMotion) { blink.Start(); } else { blink.Stop(); gaze.X = gaze.Y = 0; }
        if (show) tick.Start(); else tick.Stop();
        if (!show && Expanded) Collapse(immediate: true);
        Refresh();
    }

    public void SetSuppressed(bool value)
    {
        suppressed = value;
        Refresh();
    }

    public void SetEyeHeight(double height) => leftEye.Height = rightEye.Height = Math.Max(4, height * 11 / 10.8);

    public void SetWorking(bool value)
    {
        working = value;
        shape.Stroke = value ? accent : null;
        shape.StrokeThickness = value ? 1.5 : 0;
        sparkle.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
        activity.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        activity.Text = "Working…";
        if (value) look = (0, -2);
    }

    public void Toggle()
    {
        if (!enabled) return;
        if (Expanded) Collapse(); else Expand("home");
    }

    public void Expand(string initialTab)
    {
        if (closed || !enabled) return;
        expandedAt = Environment.TickCount64;
        from = progress;
        target = 1;
        ExpandedChanged?.Invoke();
        started = Environment.TickCount64;
        // Mac IrisNotchBackground: black fading to a faint accent glow toward the bottom while expanded.
        var tint = accent is SolidColorBrush solid ? solid.Color : global::Windows.UI.Color.FromArgb(255, 234, 188, 143);
        shape.Fill = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(.5, 0), EndPoint = new global::Windows.Foundation.Point(.5, 1),
            GradientStops =
            {
                new GradientStop { Color = Colors.Black, Offset = 0 }, new GradientStop { Color = Colors.Black, Offset = .23 },
                new GradientStop { Color = global::Windows.UI.Color.FromArgb(255, (byte)(tint.R * .10), (byte)(tint.G * .10), (byte)(tint.B * .10)), Offset = 1 }
            }
        };
        WindowKit.SetNoActivate(window, false);
        Place(ExpandedWidth, ExpandedHeight);
        WindowKit.Show(window, true);
        window.Activate();
        controls.Visibility = Visibility.Visible;
        compactTail.Visibility = Visibility.Collapsed;
        body.Visibility = Visibility.Visible;
        SelectTab(initialTab, false);
        if (reduceMotion) { progress = 1; ApplyShape(1); } else frame.Start();
    }

    public void Collapse(bool immediate = false)
    {
        if (closed || target == 0 && progress == 0) return;
        from = progress;
        target = 0;
        ExpandedChanged?.Invoke();
        started = Environment.TickCount64;
        if (reduceMotion || immediate) { progress = 0; Finish(); } else frame.Start();
    }

    private void Finish()
    {
        frame.Stop();
        ApplyShape(progress);
        if (progress <= 0)
        {
            controls.Visibility = Visibility.Collapsed;
            body.Visibility = Visibility.Collapsed;
            compactTail.Visibility = Visibility.Visible;
            shape.Fill = Ink;
            WindowKit.SetNoActivate(window, true);
            Refresh();
        }
    }

    private void Animate()
    {
        var elapsed = (Environment.TickCount64 - started) / 1000.0;
        var step = Math.Clamp(elapsed / Seconds, 0, 1);
        var raw = from + (target - from) * step;
        progress = raw;
        ApplyShape(raw);
        if (step >= 1) Finish();
    }

    private void ApplyShape(double raw)
    {
        // Ease-out cubic reads like the Mac's response 0.32 / damping 0.9 spring without a visible overshoot.
        var eased = 1 - Math.Pow(1 - Math.Clamp(raw, 0, 1), 3);
        var width = CompactWidth + (ExpandedWidth - CompactWidth) * eased;
        var height = CompactHeight + (ExpandedHeight - CompactHeight) * eased;
        var radius = CompactRadius + (ExpandedRadius - CompactRadius) * eased;
        root.Width = width;
        root.Height = height;
        shape.Data = NotchGeometry(width, height, Shoulder, radius);
        var content = Math.Clamp((eased - .45) / .55, 0, 1);
        body.Opacity = content;
        controls.Opacity = Math.Clamp((eased - .15) / .5, 0, 1);
        if (raw >= 1 && content >= 1) RenderChat();
    }

    /// The same silhouette as IrisNotchShape: flared shoulders at the top, rounded lower corners.
    private static Geometry NotchGeometry(double w, double h, double shoulder, double bottom)
    {
        var r = Math.Min(Math.Max(0, shoulder), Math.Min(w / 4, h / 2));
        var b = Math.Min(Math.Max(0, bottom), Math.Min((w - 2 * r) / 2, h / 2));
        var left = r;
        var right = w - r;
        const double k = 0.55228475;
        var figure = new PathFigure { StartPoint = new global::Windows.Foundation.Point(0, 0), IsClosed = true, IsFilled = true };
        figure.Segments.Add(new LineSegment { Point = new global::Windows.Foundation.Point(w, 0) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new global::Windows.Foundation.Point(w - k * r, 0), Point2 = new global::Windows.Foundation.Point(right, r * (1 - k)), Point3 = new global::Windows.Foundation.Point(right, r)
        });
        figure.Segments.Add(new LineSegment { Point = new global::Windows.Foundation.Point(right, h - b) });
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = new global::Windows.Foundation.Point(right, h), Point2 = new global::Windows.Foundation.Point(right - b, h) });
        figure.Segments.Add(new LineSegment { Point = new global::Windows.Foundation.Point(left + b, h) });
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = new global::Windows.Foundation.Point(left, h), Point2 = new global::Windows.Foundation.Point(left, h - b) });
        figure.Segments.Add(new LineSegment { Point = new global::Windows.Foundation.Point(left, r) });
        figure.Segments.Add(new BezierSegment
        {
            Point1 = new global::Windows.Foundation.Point(left, r * (1 - k)), Point2 = new global::Windows.Foundation.Point(k * r, 0), Point3 = new global::Windows.Foundation.Point(0, 0)
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    // ---------------------------------------------------------------- window

    private void Place(double dipWidth, double dipHeight)
    {
        var scale = WindowKit.Scale(window);
        var display = DisplayArea.Primary.OuterBounds;
        var width = (int)Math.Ceiling(dipWidth * scale);
        var height = (int)Math.Ceiling(dipHeight * scale);
        WindowKit.MoveAndResize(window, new RectInt32(display.X + (display.Width - width) / 2, display.Y, width, height));
    }

    public void Refresh()
    {
        if (closed) return;
        if (Expanded) return;
        if (!enabled || suppressed) { window.AppWindow.Hide(); return; }
        Place(CompactWidth, CompactHeight);
        if (!window.AppWindow.IsVisible) WindowKit.Show(window, false);
    }

    public void Dispose()
    {
        closed = true;
        frame.Stop();
        tick.Stop();
        blink.Stop();
        window.Close();
    }

    // ---------------------------------------------------------------- content

    private void SelectTab(string key, bool focusInput)
    {
        tab = key == "chat" ? "chat" : "home";
        home.Visibility = tab == "home" ? Visibility.Visible : Visibility.Collapsed;
        chat.Visibility = tab == "chat" ? Visibility.Visible : Visibility.Collapsed;
        foreach (var button in modeButtons)
        {
            var on = (string)button.Tag == tab;
            button.Background = on ? Control : Clear;
            if (button.Content is FontIcon icon) icon.Foreground = on ? Text : Muted;
        }
        providerLabel.Text = main.ProviderName;
        refreshHome();
        RenderChat();
        if (tab == "chat" && focusInput) input.Focus(FocusState.Programmatic);
    }

    private void RenderChat()
    {
        var messages = main.CurrentMessages;
        var live = main.StreamingText;
        var empty = messages.Count == 0 && live is null;
        chatGreeting.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        transcriptScroll.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        transcript.Children.Clear();
        foreach (var message in messages.TakeLast(14)) transcript.Children.Add(Bubble(message.Text, message.Role == "user"));
        if (live is not null) transcript.Children.Add(Bubble(live.Length == 0 ? "Working…" : live, false));
        send.Content = new FontIcon { Glyph = main.Busy ? "" : "", FontSize = 14, FontFamily = Icons };
        AutomationProperties.SetName(send, main.Busy ? "Stop response" : "Send");
        providerLabel.Text = main.ProviderName;
        send.IsEnabled = true;
        transcriptScroll.UpdateLayout();
        transcriptScroll.ChangeView(null, transcriptScroll.ScrollableHeight, null, disableAnimation: true);
    }

    private UIElement Bubble(string text, bool user)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontSize = 14, Foreground = Text, LineHeight = 20 };
        if (user)
            return new Border
            {
                Child = block, Padding = new Thickness(16, 10, 16, 10), CornerRadius = new CornerRadius(16), HorizontalAlignment = HorizontalAlignment.Right, MaxWidth = 400,
                Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(38, 234, 188, 143)), BorderBrush = new SolidColorBrush(global::Windows.UI.Color.FromArgb(70, 234, 188, 143)), BorderThickness = new Thickness(1)
            };
        var view = MarkdownView.Create();
        MarkdownView.Render(view, text, Text, Muted, accent, 14);
        return new Border { Child = view, Padding = new Thickness(4, 2, 4, 2), HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 500 };
    }

    private void SubmitInput()
    {
        if (main.Busy) { main.StopFromSurface(); return; }
        var textValue = input.Text.Trim();
        if (textValue.Length is < 1 or > 12000) return;
        input.Text = "";
        main.AskFrom(textValue, false);
        RenderChat();
    }

    private static string Greeting()
    {
        var hour = DateTime.Now.Hour;
        return hour < 5 ? "Still up?" : hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
    }

    // ---------------------------------------------------------------- motion

    private void Blink()
    {
        if (reduceMotion || closed || !window.AppWindow.IsVisible) return;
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

    // Mac nearby-cursor gaze: ease toward a pointer within ~120 points, soft radial falloff, frame-rate independent.
    private void Gaze()
    {
        if (closed || reduceMotion || !window.AppWindow.IsVisible || !WindowKit.GetCursor(out var cursor)) return;
        var position = window.AppWindow.Position;
        var scale = WindowKit.Scale(window);
        var dx = cursor.X - (position.X + 26 * scale);
        var dy = cursor.Y - (position.Y + 17 * scale);
        var distance = Math.Sqrt(dx * dx + dy * dy) / scale;
        (double X, double Y) goal = working ? (0, -2) : (0, 0);
        if (distance is > 1 and < 120)
        {
            var influence = 1 - distance / 120;
            goal = (dx / distance * 2.6 * influence, dy / distance * 2.2 * influence);
        }
        look = goal;
        gaze.X += (look.X - gaze.X) * .22;
        gaze.Y += (look.Y - gaze.Y) * .22;
    }

    // ---------------------------------------------------------------- helpers

    private static T InColumn<T>(T element, int column) where T : FrameworkElement
    {
        Grid.SetColumn(element, column);
        return element;
    }

    private static Button IconButton(string glyph, string name, Action action, double size, double height = 0)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = glyph, FontSize = 14, FontFamily = Icons, Foreground = Muted },
            Width = size, Height = height > 0 ? height : size, Padding = new Thickness(0), Background = Clear, BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(size / 2), UseSystemFocusVisuals = false, FocusVisualPrimaryThickness = new Thickness(0), FocusVisualSecondaryThickness = new Thickness(0)
        };
        button.Resources["ButtonBackgroundPointerOver"] = Control;
        button.Resources["ButtonBackgroundPressed"] = Surface;
        AutomationProperties.SetName(button, name);
        ToolTipService.SetToolTip(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    private static Button LinkButton(string label, Action action)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = label, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Medium, Foreground = Text },
            Background = Clear, BorderThickness = new Thickness(0), Padding = new Thickness(4, 2, 4, 2), UseSystemFocusVisuals = false
        };
        button.Resources["ButtonBackgroundPointerOver"] = Clear;
        button.Resources["ButtonBackgroundPressed"] = Clear;
        button.Click += (_, _) => action();
        return button;
    }

    private static void Style(Button button, Brush rest, Brush hover)
    {
        button.Resources["ButtonBackground"] = rest;
        button.Resources["ButtonBackgroundPointerOver"] = hover;
        button.Resources["ButtonBackgroundPressed"] = rest;
        button.UseSystemFocusVisuals = false;
        button.FocusVisualPrimaryThickness = new Thickness(0);
        button.FocusVisualSecondaryThickness = new Thickness(0);
    }
}
