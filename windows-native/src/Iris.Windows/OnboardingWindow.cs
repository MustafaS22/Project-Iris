using Iris.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using Windows.Media.SpeechSynthesis;

namespace Iris.Windows;

/// Guided first-run setup, modeled on the Mac onboarding (macOS/DESIGN.md, WelcomeJourney): a standalone resizable
/// window with a quiet step rail and a live Iris face on the left, task content on the right and a fixed footer.
/// Every step is optional. Setup never forces a microphone prompt, an account, or a data import, and only the
/// answers the user checks on the review step become saved memories.
internal sealed class OnboardingWindow
{
    private readonly Window window = new();
    public event Action? Closed;
    public void Activate() => window.Activate();

    private static readonly Brush Ink = new SolidColorBrush(Colors.Black);
    private static readonly Brush Canvas = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20));
    private static readonly Brush Rail = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 26, 26, 26));
    private static readonly Brush Edge = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46));
    private static readonly Brush Surface = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 30, 30, 30));
    private static readonly Brush Text = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247));
    private static readonly Brush Muted = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 176, 176, 184));
    private static readonly Brush Clear = new SolidColorBrush(Colors.Transparent);
    private static readonly FontFamily Icons = new("Segoe Fluent Icons,Segoe MDL2 Assets");
    private static readonly string[] Presets = ["Apricot", "Lavender", "Sage", "Ocean"];

    private readonly MainWindow main;
    private readonly SolidColorBrush accent = new(global::Windows.UI.Color.FromArgb(255, 234, 188, 143));
    private readonly Grid root = new() { RequestedTheme = ElementTheme.Dark, Background = Canvas };
    private readonly StackPanel stepList = new() { Spacing = 4, Margin = new Thickness(16, 18, 16, 0) };
    private readonly StackPanel content = new() { Spacing = 18 };
    private readonly ScrollViewer contentScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock title = new() { FontSize = 30, FontWeight = Microsoft.UI.Text.FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock subtitle = new() { FontSize = 15, Foreground = Muted, TextWrapping = TextWrapping.Wrap };
    private readonly Button back, skip, next;
    private readonly Border leftEye = Eye(), rightEye = Eye();
    private readonly ScaleTransform leftLid = new(), rightLid = new();
    private readonly TranslateTransform gaze = new();
    private readonly DispatcherTimer blink = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly TextBox nameBox = Field("What should I call you?"), useBox = Field("What do you mostly use a computer for?"), mindBox = Field("Anything I should always keep in mind?");
    private readonly List<(string Title, string Subtitle, Func<UIElement> Build, Func<Task<bool>>? Leave)> steps = [];
    private readonly HashSet<string> done = [];
    private readonly Dictionary<string, CheckBox> memoryChecks = [];
    private int index;
    private bool reduceMotion;
    private bool closed;
    // step 2 fields
    private ComboBox provider = new();
    private TextBox endpoint = Field("Local endpoint"), model = Field("Model ID");
    private PasswordBox key = new() { Header = "API key", PlaceholderText = "Leave empty to keep a saved key", MinHeight = 44 };
    private TextBlock connection = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap };
    // step 3
    private string accentChoice = "Apricot";
    private readonly Slider hue = new() { Header = "Custom hue", Minimum = 0, Maximum = 359, Value = 210, MaxWidth = 440, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly ItemsRepeater themes = new() { Layout = new UniformGridLayout { MinItemWidth = 170, MinItemHeight = 136, MinRowSpacing = 12, MinColumnSpacing = 12 } };
    // steps 4 and 5
    private readonly TextBlock notchStatus = new() { FontSize = 15, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock floatingStatus = new() { FontSize = 15, TextWrapping = TextWrapping.Wrap };

    public OnboardingWindow(MainWindow main, int start)
    {
        this.main = main;
        window.Title = "Welcome to Iris";
        var settings = main.CurrentSettings;
        accentChoice = settings.Accent;
        accent.Color = MainWindow.ThemeColor(settings.Accent);
        reduceMotion = settings.ReduceMotion;
        if (accentChoice.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(accentChoice[4..], out var savedHue)) hue.Value = savedHue;

        back = Pill("Back", () => Go(index - 1), primary: false);
        skip = Link("Skip this step", () => { done.Remove(steps[index].Title); Go(index + 1); });
        next = Pill("Continue", () => _ = NextAsync(), primary: true);

        steps.Add(("A little about you", "Three quick questions. Skip anything personal; answers stay on this PC.", BuildAbout, null));
        steps.Add(("Connect your AI", "Iris needs a model to answer. Use a local server or your own API key. You can change this later in Settings.", BuildProvider, SaveProviderAsync));
        steps.Add(("Make it your own", "Pick an accent. It colors the eyes, your messages and focus.", BuildTheme, SaveThemeAsync));
        steps.Add(("Your first conversation", "Open the notch at the top of your display and ask a real question.", BuildNotch, null));
        steps.Add(("Take Iris with you", "Floating Iris stays over your desktop. Drag it, then type or speak to it.", BuildFloating, null));
        steps.Add(("What should I remember?", "Only the answers you check are saved as local memories. You can edit or forget them later.", BuildReview, SaveMemoriesAsync));
        steps.Add(("We’re ready", "Iris is ready when you are.", BuildReady, null));

        BuildShell();
        main.NotchToggled += OnNotch;
        main.FloatingToggled += OnFloating;
        window.Closed += (_, _) => { closed = true; blink.Stop(); main.NotchToggled -= OnNotch; main.FloatingToggled -= OnFloating; Closed?.Invoke(); };
        blink.Tick += (_, _) => Blink();
        if (!reduceMotion) blink.Start();
        window.Content = root;
        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(titleDrag);
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var bar = window.AppWindow.TitleBar;
            bar.ButtonBackgroundColor = Colors.Transparent;
            bar.ButtonInactiveBackgroundColor = Colors.Transparent;
            bar.ButtonForegroundColor = global::Windows.UI.Color.FromArgb(255, 245, 245, 247);
            bar.ButtonHoverBackgroundColor = global::Windows.UI.Color.FromArgb(255, 44, 44, 44);
        }
        var work = DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min(900, work.Width - 32);
        var height = Math.Min(740, work.Height - 32);
        window.AppWindow.MoveAndResize(new RectInt32(work.X + (work.Width - width) / 2, work.Y + (work.Height - height) / 2, width, height));
        Go(Math.Clamp(start, 0, steps.Count - 1));
    }

    private readonly Grid titleDrag = new() { Background = Clear, Height = 40, VerticalAlignment = VerticalAlignment.Top };

    // ------------------------------------------------------------ shell

    private void BuildShell()
    {
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(270) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(76) });

        var face = new Border { Width = 112, Height = 90, CornerRadius = new CornerRadius(36), Background = Ink, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(26, 0, 0, 0) };
        var eyes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransform = gaze };
        leftEye.RenderTransform = leftLid; rightEye.RenderTransform = rightLid;
        leftEye.RenderTransformOrigin = rightEye.RenderTransformOrigin = new global::Windows.Foundation.Point(.5, .5);
        leftEye.Background = rightEye.Background = accent;
        eyes.Children.Add(leftEye); eyes.Children.Add(rightEye);
        face.Child = eyes;
        AutomationProperties.SetName(face, "Iris");

        var brand = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(26, 52, 0, 0),
            Children = { new TextBlock { Text = "Iris", FontSize = 30, FontWeight = Microsoft.UI.Text.FontWeights.Black }, new TextBlock { Text = "welcome", FontSize = 13, Foreground = Muted, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 6) } }
        };
        var railScroll = new ScrollViewer { Content = new StackPanel { Children = { brand, new Border { Height = 20 }, face, stepList } }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var rail = new Border { Background = Rail, BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 1, 0), Child = railScroll };
        Grid.SetRowSpan(rail, 2);
        root.Children.Add(rail);

        var header = new StackPanel { Spacing = 8, Margin = new Thickness(44, 64, 44, 8), Children = { title, subtitle } };
        var body = new Grid { Margin = new Thickness(44, 0, 44, 0) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        contentScroll.Content = new StackPanel { Children = { content }, Margin = new Thickness(0, 12, 0, 20) };
        body.Margin = new Thickness(0);
        header.Margin = new Thickness(44, 64, 44, 8);
        Grid.SetColumn(body, 1);
        body.Children.Add(header);
        Grid.SetRow(contentScroll, 1);
        contentScroll.Margin = new Thickness(44, 0, 44, 0);
        body.Children.Add(contentScroll);
        root.Children.Add(body);

        var footer = new Grid { Background = Canvas, BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(44, 0, 44, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        back.VerticalAlignment = skip.VerticalAlignment = next.VerticalAlignment = VerticalAlignment.Center;
        footer.Children.Add(back);
        Grid.SetColumn(skip, 2); skip.Margin = new Thickness(0, 0, 14, 0); footer.Children.Add(skip);
        Grid.SetColumn(next, 3); footer.Children.Add(next);
        Grid.SetColumn(footer, 1); Grid.SetRow(footer, 1);
        root.Children.Add(footer);
        root.Children.Add(titleDrag);
        Grid.SetColumnSpan(titleDrag, 2);
    }

    private void RenderRail()
    {
        stepList.Children.Clear();
        for (var i = 0; i < steps.Count; i++)
        {
            var current = i == index;
            var complete = done.Contains(steps[i].Title);
            var marker = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(12), VerticalAlignment = VerticalAlignment.Center,
                Background = complete || current ? accent : new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 44, 44, 44)),
                Child = complete
                    ? new FontIcon { Glyph = "", FontSize = 12, FontFamily = Icons, Foreground = Ink }
                    : new TextBlock { Text = (i + 1).ToString(), FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = current ? Ink : Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var row = new Border
            {
                CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 9, 10, 9), Background = current ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 38, 38, 38)) : Clear,
                Child = new Grid
                {
                    ColumnSpacing = 12,
                    ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) } },
                    Children = { marker, Col(new TextBlock { Text = steps[i].Title, FontSize = 14, FontWeight = current ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal, Foreground = current ? Text : Muted, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }, 1) }
                }
            };
            AutomationProperties.SetName(row, $"Step {i + 1} of {steps.Count}: {steps[i].Title}" + (current ? ", current" : complete ? ", done" : ""));
            stepList.Children.Add(row);
        }
    }

    private async Task NextAsync()
    {
        next.IsEnabled = false;
        try
        {
            var step = steps[index];
            if (step.Leave is not null && !await step.Leave()) return;
            done.Add(step.Title);
            if (index == steps.Count - 1) { await main.CompleteOnboardingAsync(); window.Close(); return; }
            Go(index + 1);
        }
        finally { if (!closed) next.IsEnabled = true; }
    }

    private void Go(int target)
    {
        if (target < 0 || target >= steps.Count) return;
        index = target;
        var step = steps[index];
        title.Text = step.Title;
        subtitle.Text = step.Subtitle;
        content.Children.Clear();
        content.Children.Add(step.Build());
        back.IsEnabled = index > 0;
        var last = index == steps.Count - 1;
        skip.Visibility = last ? Visibility.Collapsed : Visibility.Visible;
        ((TextBlock)next.Content).Text = last ? "Start using Iris" : "Continue";
        RenderRail();
        contentScroll.ChangeView(null, 0, null, disableAnimation: true);
        window.DispatcherQueue.TryEnqueue(LookAtNext);
    }

    // ------------------------------------------------------------ steps

    private UIElement BuildAbout()
    {
        nameBox.MinHeight = useBox.MinHeight = mindBox.MinHeight = 44;
        mindBox.AcceptsReturn = true; mindBox.TextWrapping = TextWrapping.Wrap; mindBox.MinHeight = 88;
        return Card(new StackPanel { Spacing = 14, Children = { nameBox, useBox, mindBox } });
    }

    private UIElement BuildProvider()
    {
        var settings = main.CurrentSettings;
        provider = new ComboBox { Header = "Provider", MinWidth = 320, MinHeight = 44, Items = { new ComboBoxItem { Content = "Local / OpenAI-compatible" }, new ComboBoxItem { Content = "OpenAI API" }, new ComboBoxItem { Content = "Gemini API" } } };
        provider.SelectedIndex = (int)settings.Provider;
        endpoint.Text = settings.Endpoint;
        model.Text = settings.Model;
        endpoint.IsEnabled = provider.SelectedIndex == 0;
        provider.SelectionChanged += (_, _) => endpoint.IsEnabled = provider.SelectedIndex == 0;
        var check = Pill("Check connection", () => _ = CheckAsync(), primary: false);
        return Card(new StackPanel { Spacing = 14, Children = { provider, endpoint, model, key, check, connection } });
    }

    private async Task CheckAsync()
    {
        connection.Text = "Checking…";
        var candidate = main.CurrentSettings with { Provider = (ProviderKind)Math.Max(0, provider.SelectedIndex), Endpoint = endpoint.Text.Trim(), Model = model.Text.Trim() };
        var result = await main.ProbeProviderAsync(candidate, string.IsNullOrWhiteSpace(key.Password) ? null : key.Password.Trim());
        if (!closed) connection.Text = result;
    }

    private async Task<bool> SaveProviderAsync()
    {
        if (string.IsNullOrWhiteSpace(model.Text) && string.IsNullOrWhiteSpace(key.Password)) return true; // nothing entered: leave as is
        var error = await main.ApplyProviderAsync((ProviderKind)Math.Max(0, provider.SelectedIndex), endpoint.Text, model.Text, key.Password);
        if (error is not null) { connection.Text = error; return false; }
        key.Password = "";
        return true;
    }

    private UIElement BuildTheme()
    {
        hue.ValueChanged -= HueChanged;
        hue.ValueChanged += HueChanged;
        RenderThemes();
        return Card(new StackPanel { Spacing = 14, Children = { themes, hue } });
    }

    private void HueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs args)
    {
        accentChoice = "hue:" + (int)args.NewValue;
        RenderThemes();
    }

    private void RenderThemes()
    {
        var cards = new List<UIElement>();
        foreach (var name in Presets) cards.Add(ThemeCard(name, name));
        cards.Add(ThemeCard(accentChoice.StartsWith("hue:", StringComparison.Ordinal) ? accentChoice : "hue:" + (int)hue.Value, "Custom"));
        themes.ItemsSource = cards;
        accent.Color = MainWindow.ThemeColor(accentChoice);
        RenderRail();
    }

    private UIElement ThemeCard(string value, string label)
    {
        var selected = value == accentChoice || (label == "Custom" && accentChoice.StartsWith("hue:", StringComparison.Ordinal));
        var brush = new SolidColorBrush(MainWindow.ThemeColor(value));
        Border Dot(double w, double h) => new() { Width = w, Height = h, CornerRadius = new CornerRadius(w / 2), Background = brush };
        var preview = new Border
        {
            Height = 76, CornerRadius = new CornerRadius(10), Background = Canvas,
            Child = new StackPanel
            {
                Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new Border { Width = 78, Height = 15, CornerRadius = new CornerRadius(0, 0, 8, 8), Background = Ink, HorizontalAlignment = HorizontalAlignment.Center, Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { Dot(2.5, 5), Dot(2.5, 5) } } },
                    new Border { Width = 44, Height = 34, CornerRadius = new CornerRadius(14), Background = Ink, HorizontalAlignment = HorizontalAlignment.Center, Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { Dot(5, 11), Dot(5, 11) } } }
                }
            }
        };
        var caption = new Grid { Margin = new Thickness(2, 8, 2, 0) };
        caption.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (selected) caption.Children.Add(new FontIcon { Glyph = "", FontSize = 14, FontFamily = Icons, Foreground = brush, HorizontalAlignment = HorizontalAlignment.Right });
        var card = new Button
        {
            Content = new StackPanel { Children = { preview, caption } }, Padding = new Thickness(10), CornerRadius = new CornerRadius(14), HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Surface, BorderBrush = selected ? brush : Edge, BorderThickness = new Thickness(selected ? 2 : 1)
        };
        AutomationProperties.SetName(card, label + " theme" + (selected ? ", selected" : ""));
        card.Click += (_, _) =>
        {
            accentChoice = value;
            if (value.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(value[4..], out var h)) { hue.ValueChanged -= HueChanged; hue.Value = h; hue.ValueChanged += HueChanged; }
            RenderThemes();
        };
        return card;
    }

    private async Task<bool> SaveThemeAsync()
    {
        await main.ApplyAccentAsync(accentChoice);
        return true;
    }

    private UIElement BuildNotch()
    {
        notchStatus.Text = main.NotchOpen ? "The notch is open. Ask it something, then press Esc to collapse it." : "";
        var open = Pill("Open the notch for me", () => { main.OpenNotchFromOnboarding(); }, primary: false);
        return Card(new StackPanel
        {
            Spacing = 14,
            Children =
            {
                Keys("Ctrl", "Alt", "Space"),
                new TextBlock { Text = "Press the shortcut now. The notch drops from the top edge of your display, ready for a question. Press Esc or click away to collapse it. The same shortcut closes it.", FontSize = 14, Foreground = Muted, TextWrapping = TextWrapping.Wrap },
                open, notchStatus
            }
        });
    }

    private UIElement BuildFloating()
    {
        floatingStatus.Text = main.FloatingVisible ? "Floating Iris is on your desktop. Hover it for controls." : "";
        var show = Pill("Show floating Iris", () => main.ShowFloatingFromOnboarding(), primary: false);
        return Card(new StackPanel
        {
            Spacing = 14,
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, Children = { Keys("Ctrl", "Alt", "F"), Keys("Ctrl", "Alt", "T") } },
                new TextBlock { Text = "Ctrl + Alt + F shows or hides floating Iris. Ctrl + Alt + T opens a small box to type to it. Drag the face anywhere; it can roam slowly when you are not using it. You can turn all of this off in Settings.", FontSize = 14, Foreground = Muted, TextWrapping = TextWrapping.Wrap },
                show, floatingStatus
            }
        });
    }

    private UIElement BuildReview()
    {
        memoryChecks.Clear();
        var panel = new StackPanel { Spacing = 10 };
        void Add(string label, string value, Func<string, string> sentence)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            var check = new CheckBox { Content = $"{label}: {value.Trim()}", IsChecked = true, FontSize = 14 };
            memoryChecks[sentence(value.Trim())] = check;
            panel.Children.Add(check);
        }
        Add("Name", nameBox.Text, value => $"The user likes to be called {value}.");
        Add("Mostly uses a computer for", useBox.Text, value => $"The user mostly uses a computer for {value}.");
        Add("Keep in mind", mindBox.Text, value => $"Keep in mind: {value}");
        if (memoryChecks.Count == 0)
            panel.Children.Add(new TextBlock { Text = "You did not share anything, so nothing will be remembered. That is fine.", FontSize = 14, Foreground = Muted, TextWrapping = TextWrapping.Wrap });
        return Card(panel);
    }

    private async Task<bool> SaveMemoriesAsync()
    {
        await main.AddMemoriesAsync(memoryChecks.Where(entry => entry.Value.IsChecked == true).Select(entry => entry.Key));
        // The interview draft is not kept: clear the fields once the user has decided what to remember.
        nameBox.Text = useBox.Text = mindBox.Text = "";
        return true;
    }

    private UIElement BuildReady()
    {
        var settings = main.CurrentSettings;
        var voices = 0;
        try { voices = SpeechSynthesizer.AllVoices.Count; } catch (Exception) { /* readiness only */ }
        var panel = new StackPanel { Spacing = 12 };
        void Row(bool ok, string good, string pending)
        {
            panel.Children.Add(new Grid
            {
                ColumnSpacing = 12,
                ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) } },
                Children =
                {
                    new FontIcon { Glyph = ok ? "" : "", FontSize = 16, FontFamily = Icons, Foreground = ok ? accent : new SolidColorBrush(Colors.Orange), VerticalAlignment = VerticalAlignment.Center },
                    Col(new TextBlock { Text = ok ? good : pending, FontSize = 14, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 1)
                }
            });
        }
        Row(!string.IsNullOrWhiteSpace(settings.Model), $"{ProviderName(settings.Provider)} is set up with {settings.Model}.", "Connect an AI in Settings › AI before your first question.");
        Row(true, "Your accent is chosen. Change it any time in Settings › Appearance.", "");
        Row(done.Contains(steps[3].Title) || notchTried, "You opened the notch.", "Try Ctrl + Alt + Space or click the notch at the top of your display.");
        Row(done.Contains(steps[4].Title) || floatingTried, "You showed floating Iris.", "Try Ctrl + Alt + F whenever you want Iris on your desktop.");
        Row(voices > 0, "A Windows voice is available for Read aloud.", "Install a voice in Windows Settings › Time & language › Speech to hear replies.");
        panel.Children.Add(new TextBlock { Text = "Everything here is optional and can be changed later in Settings. Replay this setup from Settings › Appearance.", FontSize = 13, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        return Card(panel);
    }

    private static string ProviderName(ProviderKind kind) => kind switch { ProviderKind.OpenAI => "OpenAI", ProviderKind.Gemini => "Gemini", _ => "Your local model" };

    // ------------------------------------------------------------ real shortcut feedback

    private bool notchTried, floatingTried;

    private void OnNotch()
    {
        if (closed) return;
        notchTried = true;
        window.DispatcherQueue.TryEnqueue(() =>
        {
            notchStatus.Text = main.NotchOpen ? "That worked. The notch is open. Ask it something, then press Esc." : "Collapsed. Press the shortcut again any time.";
            done.Add(steps[3].Title);
            RenderRail();
        });
    }

    private void OnFloating()
    {
        if (closed) return;
        floatingTried = main.FloatingVisible || floatingTried;
        window.DispatcherQueue.TryEnqueue(() =>
        {
            floatingStatus.Text = main.FloatingVisible ? "That worked. Floating Iris is on your desktop. Hover it for controls." : "Hidden. Press Ctrl + Alt + F to bring it back.";
            if (main.FloatingVisible) { done.Add(steps[4].Title); RenderRail(); }
        });
    }

    // ------------------------------------------------------------ motion

    private void Blink()
    {
        if (reduceMotion || closed) return;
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

    // The face looks toward the main action, like the Mac coach that follows real control bounds.
    private void LookAtNext()
    {
        if (closed || reduceMotion) { gaze.X = gaze.Y = 0; return; }
        try
        {
            var origin = leftEye.TransformToVisual(root).TransformPoint(new global::Windows.Foundation.Point(0, 0));
            var target = next.TransformToVisual(root).TransformPoint(new global::Windows.Foundation.Point(next.ActualWidth / 2, next.ActualHeight / 2));
            var dx = target.X - origin.X;
            var dy = target.Y - origin.Y;
            var distance = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            gaze.X = dx / distance * 9;
            gaze.Y = dy / distance * 7;
        }
        catch (Exception) { gaze.X = gaze.Y = 0; }
    }

    // ------------------------------------------------------------ helpers

    private static Border Eye() => new() { Width = 18, Height = 30, CornerRadius = new CornerRadius(9) };

    private static TextBox Field(string header) => new() { Header = header, MinHeight = 44 };

    private static T Col<T>(T element, int column) where T : FrameworkElement
    {
        Grid.SetColumn(element, column);
        return element;
    }

    private static Border Card(UIElement child) => new()
    {
        Child = child, Padding = new Thickness(22), CornerRadius = new CornerRadius(18), Background = Surface, BorderBrush = Edge, BorderThickness = new Thickness(1)
    };

    private static UIElement Keys(params string[] names)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        for (var i = 0; i < names.Length; i++)
        {
            if (i > 0) row.Children.Add(new TextBlock { Text = "+", Foreground = Muted, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new Border
            {
                Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 44, 44, 44)), BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6, 12, 6),
                Child = new TextBlock { Text = names[i], FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold }
            });
        }
        return row;
    }

    private Button Pill(string label, Action action, bool primary)
    {
        var text = new TextBlock { Text = label, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = primary ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 16, 24, 39)) : Text };
        var button = new Button
        {
            Content = text, CornerRadius = new CornerRadius(22), MinHeight = 40, Padding = new Thickness(20, 0, 20, 0), BorderThickness = new Thickness(primary ? 0 : 1),
            Background = primary ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 180, 214, 255)) : Surface, BorderBrush = Edge
        };
        button.Resources["ButtonBackgroundPointerOver"] = primary ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 200, 225, 255)) : new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 42, 42, 42));
        button.Resources["ButtonBackgroundPressed"] = primary ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 160, 200, 250)) : Surface;
        button.Resources["ButtonBackgroundDisabled"] = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 36, 36, 36));
        button.Click += (_, _) => action();
        AutomationProperties.SetName(button, label);
        return button;
    }

    private static Button Link(string label, Action action)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = label, FontSize = 14, Foreground = Muted }, Background = Clear, BorderThickness = new Thickness(0), Padding = new Thickness(8, 6, 8, 6)
        };
        button.Resources["ButtonBackgroundPointerOver"] = Clear;
        button.Resources["ButtonBackgroundPressed"] = Clear;
        button.Click += (_, _) => action();
        return button;
    }
}
