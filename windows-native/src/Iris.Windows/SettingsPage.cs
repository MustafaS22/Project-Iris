using System.Diagnostics;
using Iris.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Media.SpeechSynthesis;

namespace Iris.Windows;

// Settings sections: Appearance (theme previews, custom hue, presence), Voice, AI, Computer and Privacy.
public sealed partial class MainWindow
{
    private static readonly string[] AccentPresets = ["Apricot", "Lavender", "Sage", "Ocean"];
    private string accentChoice = "Apricot";
    private string settingsTab = "appearance";
    private bool updatingSettings;
    private readonly Dictionary<string, ToggleSwitch> appToggles = [];

    // ------------------------------------------------------------ sections

    private void SettingsTabClick(object sender, RoutedEventArgs args)
    {
        settingsTab = (string)((FrameworkElement)sender).Tag;
        ShowSettingsTab();
    }

    private void ShowSettingsTab()
    {
        SetAppearance.Visibility = settingsTab == "appearance" ? Visibility.Visible : Visibility.Collapsed;
        SetVoice.Visibility = settingsTab == "voice" ? Visibility.Visible : Visibility.Collapsed;
        SetAi.Visibility = settingsTab == "ai" ? Visibility.Visible : Visibility.Collapsed;
        SetComputer.Visibility = settingsTab == "computer" ? Visibility.Visible : Visibility.Collapsed;
        SetPrivacy.Visibility = settingsTab == "privacy" ? Visibility.Visible : Visibility.Collapsed;
        foreach (var (button, key) in new[] { (SetTabAppearance, "appearance"), (SetTabVoice, "voice"), (SetTabAi, "ai"), (SetTabComputer, "computer"), (SetTabPrivacy, "privacy") })
        {
            var on = key == settingsTab;
            button.Foreground = on ? KnowledgeForeground : KnowledgeSecondary;
            button.BorderBrush = on ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247)) : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        if (settingsTab == "voice") PopulateVoices();
        if (settingsTab == "privacy") DataPath.Text = "Stored in " + DataDirectory();
    }

    private static string DataDirectory() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AriZe", "Iris");
    private static readonly Brush KnowledgeForeground = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247));
    private static readonly Brush KnowledgeSecondary = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 176, 176, 184));

    // ------------------------------------------------------------ appearance

    private void BuildThemeCards()
    {
        var cards = new List<UIElement>();
        foreach (var name in AccentPresets) cards.Add(ThemeCard(name, name, accentChoice == name));
        var custom = accentChoice.StartsWith("hue:", StringComparison.Ordinal);
        cards.Add(ThemeCard(custom ? accentChoice : "hue:" + (int)HueSlider.Value, "Custom", custom));
        ThemeGrid.ItemsSource = cards;
    }

    private UIElement ThemeCard(string value, string label, bool selected)
    {
        var color = ThemeColor(value);
        var brush = new SolidColorBrush(color);
        Border Eye(double w, double h) => new() { Width = w, Height = h, CornerRadius = new CornerRadius(w / 2), Background = brush };
        var notch = new Border
        {
            Width = 78, Height = 16, CornerRadius = new CornerRadius(0, 0, 8, 8), Background = new SolidColorBrush(Microsoft.UI.Colors.Black), HorizontalAlignment = HorizontalAlignment.Center,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { Eye(2.5, 5), Eye(2.5, 5) } }
        };
        var face = new Border
        {
            Width = 46, Height = 36, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(Microsoft.UI.Colors.Black), HorizontalAlignment = HorizontalAlignment.Center,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { Eye(5, 11), Eye(5, 11) } }
        };
        var stage = new Border
        {
            Height = 78, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20)),
            Child = new StackPanel { Spacing = 8, Children = { notch, face } }
        };
        var title = new Grid { Margin = new Thickness(2, 8, 2, 0) };
        title.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        if (selected)
            title.Children.Add(new FontIcon { Glyph = "", FontSize = 14, Foreground = brush, HorizontalAlignment = HorizontalAlignment.Right, FontFamily = new FontFamily("Segoe Fluent Icons,Segoe MDL2 Assets") });
        var card = new Button
        {
            Content = new StackPanel { Children = { stage, title } }, Padding = new Thickness(10), CornerRadius = new CornerRadius(14), HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 30, 30, 30)),
            BorderBrush = selected ? brush : new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)), BorderThickness = new Thickness(selected ? 2 : 1), Tag = value
        };
        AutomationProperties.SetName(card, label + " theme" + (selected ? ", selected" : ""));
        card.Click += (_, _) =>
        {
            accentChoice = (string)card.Tag;
            if (accentChoice.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(accentChoice[4..], out var hue)) { updatingSettings = true; HueSlider.Value = hue; updatingSettings = false; }
            BuildThemeCards();
        };
        return card;
    }

    private void HueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs args)
    {
        if (updatingSettings || ThemeGrid is null) return;
        accentChoice = "hue:" + (int)args.NewValue;
        BuildThemeCards();
    }

    private string AccentValue()
    {
        if (accentChoice.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(accentChoice[4..], out var hue) && hue is >= 0 and <= 359) return accentChoice;
        return AccentPresets.Contains(accentChoice) ? accentChoice : "Apricot";
    }

    private static global::Windows.UI.Color HueColor(int hue)
    {
        // HSL with fixed saturation and lightness so every hue stays readable on the charcoal surfaces.
        const double s = .62, l = .72;
        var c = (1 - Math.Abs(2 * l - 1)) * s;
        var h = hue / 60.0;
        var x = c * (1 - Math.Abs(h % 2 - 1));
        var (r, g, b) = h switch { < 1 => (c, x, 0.0), < 2 => (x, c, 0.0), < 3 => (0.0, c, x), < 4 => (0.0, x, c), < 5 => (x, 0.0, c), _ => (c, 0.0, x) };
        var m = l - c / 2;
        return global::Windows.UI.Color.FromArgb(255, (byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }

    // ------------------------------------------------------------ voice

    private void PopulateVoices()
    {
        if (VoicePicker.Items.Count > 0) return;
        try
        {
            foreach (var voice in SpeechSynthesizer.AllVoices.OrderBy(entry => entry.Language).ThenBy(entry => entry.DisplayName))
                VoicePicker.Items.Add(new ComboBoxItem { Content = $"{voice.DisplayName} · {voice.Language}", Tag = voice.Id });
            VoiceNote.Text = VoicePicker.Items.Count == 0 ? "No Windows voices are installed. Add one in Windows Settings › Time & language › Speech." : "";
        }
        catch (Exception) { VoiceNote.Text = "Iris could not list the installed Windows voices."; }
        SelectVoice(workspace.Settings.Voice);
    }

    private void SelectVoice(string id)
    {
        updatingSettings = true;
        VoicePicker.SelectedIndex = -1;
        for (var i = 0; i < VoicePicker.Items.Count; i++)
            if (VoicePicker.Items[i] is ComboBoxItem { Tag: string tag } && tag == id) VoicePicker.SelectedIndex = i;
        if (VoicePicker.SelectedIndex < 0 && VoicePicker.Items.Count > 0) VoicePicker.SelectedIndex = 0;
        updatingSettings = false;
    }

    private string VoiceId() => (VoicePicker.SelectedItem as ComboBoxItem)?.Tag as string ?? workspace.Settings.Voice;

    private async void PreviewVoice(object sender, RoutedEventArgs args)
    {
        try
        {
            speech.VoiceId = VoiceId();
            speech.Rate = RateSlider.Value;
            await speech.SpeakAsync("Hi, I’m Iris. This is how I sound when I read an answer to you.");
        }
        catch (Exception) { if (!closed) Show("Voice unavailable", "Check your installed Windows voices."); }
    }

    private async void OpenSpeechSettings(object sender, RoutedEventArgs args) => await LaunchSettings("ms-settings:privacy-speech");
    private async void OpenMicrophoneSettings(object sender, RoutedEventArgs args) => await LaunchSettings("ms-settings:privacy-microphone");

    private async Task LaunchSettings(string uri)
    {
        try { _ = await global::Windows.System.Launcher.LaunchUriAsync(new Uri(uri)); }
        catch (Exception) { if (!closed) Show("Windows Settings unavailable", "Open Windows Settings and search for the privacy page."); }
    }

    // ------------------------------------------------------------ AI

    private async void CheckConnection(object sender, RoutedEventArgs args)
    {
        ConnectionResult.Text = "Checking…";
        var candidate = workspace.Settings with
        {
            Provider = (ProviderKind)Math.Max(0, Provider.SelectedIndex), Endpoint = EndpointField.Text.Trim(), Model = ModelField.Text.Trim()
        };
        var text = await ProbeProviderAsync(candidate, string.IsNullOrWhiteSpace(ApiKey.Password) ? null : ApiKey.Password.Trim());
        if (!closed) ConnectionResult.Text = text;
    }

    /// Sends one tiny request through the normal chat client and describes the outcome in plain words.
    internal async Task<string> ProbeProviderAsync(Settings candidate, string? typedKey)
    {
        try
        {
            _ = ChatClient.Endpoint(candidate);
            var key = typedKey ?? vault.Read(candidate.Provider);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            var answered = false;
            await foreach (var piece in new ChatClient(http).StreamAsync(candidate, key, [new Message("user", "Reply with the single word OK.")], "", timeout.Token))
            {
                answered = piece.Length > 0;
                if (answered) break;
            }
            return answered ? $"Connected. {ProviderName_(candidate.Provider)} answered." : "The provider connected but returned no text.";
        }
        catch (OperationCanceledException) { return "No answer within 25 seconds."; }
        catch (Exception error) { return Present(error); }
    }

    private static string ProviderName_(ProviderKind kind) => kind switch { ProviderKind.OpenAI => "OpenAI", ProviderKind.Gemini => "Gemini", _ => "The local model" };

    // ------------------------------------------------------------ computer

    private void BuildComputerApps()
    {
        var disabled = workspace.Settings.DisabledApps.Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
        ComputerApps.Children.Clear();
        appToggles.Clear();
        foreach (var name in DesktopTools.Names)
        {
            var toggle = new ToggleSwitch { Header = name, IsOn = !disabled.Contains(name), OnContent = "Iris may open it", OffContent = "Blocked" };
            appToggles[name] = toggle;
            ComputerApps.Children.Add(toggle);
        }
        ApplyAllowedApps(disabled);
    }

    private string DisabledAppsValue() => string.Join('|', appToggles.Where(entry => !entry.Value.IsOn).Select(entry => entry.Key));

    private void ApplyAllowedApps(HashSet<string> disabled)
    {
        var allowed = DesktopTools.Names.Where(name => !disabled.Contains(name)).ToArray();
        AppTargets.ItemsSource = allowed;
        AppTargets.SelectedIndex = allowed.Length > 0 ? 0 : -1;
        OpenAppButton.IsEnabled = allowed.Length > 0 && desktopRequest is null;
        if (allowed.Length == 0) DesktopResult.Text = "Every app is blocked in Settings › Computer.";
    }

    // ------------------------------------------------------------ privacy

    private void OpenDataFolder(object sender, RoutedEventArgs args)
    {
        try { Directory.CreateDirectory(DataDirectory()); _ = Process.Start(new ProcessStartInfo(DataDirectory()) { UseShellExecute = true }); }
        catch (Exception) { Show("Folder unavailable", "Iris could not open its data folder."); }
    }

    private async Task<bool> ConfirmAsync(string title, string message, string action)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Shell.XamlRoot, Title = title, Content = message, PrimaryButtonText = action, CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Close
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary && !closed;
    }

    private async void ClearChats(object sender, RoutedEventArgs args)
    {
        if (chatRequest is not null) { Show("Chat is active", "Stop the current response first."); return; }
        if (!await ConfirmAsync("Clear all chats?", $"{workspace.Chats.Count} conversation(s) will be deleted from this PC. This cannot be undone.", "Clear chats")) return;
        workspace.Chats.Clear();
        UpdateHistory(null);
        await SaveAsync();
        Show("Chats cleared", "Your saved conversations were deleted.");
    }

    private async void ClearMemories(object sender, RoutedEventArgs args)
    {
        if (!await ConfirmAsync("Clear all memories?", $"{workspace.Memories.Count} memory item(s) will be deleted. This cannot be undone.", "Clear memories")) return;
        workspace.Memories.Clear();
        RenderMemories();
        await SaveAsync();
        Show("Memories cleared", "Iris no longer remembers saved details.");
    }

    private async void ClearAgents(object sender, RoutedEventArgs args)
    {
        if (agentRuns.Count > 0) { Show("Agents are busy", "Stop running tasks first."); return; }
        if (!await ConfirmAsync("Clear agent history?", "Saved agent tasks and their results will be deleted. This cannot be undone.", "Clear history")) return;
        workspace.Jobs.Clear();
        RenderAgents();
        await SaveAsync();
        Show("Agent history cleared", "Saved agent tasks were deleted.");
    }

    private async void ClearKnowledge(object sender, RoutedEventArgs args)
    {
        if (!knowledgeSaving) { Show("Knowledge protected", "Library changes are not saved while the library needs recovery."); return; }
        if (!await ConfirmAsync("Clear the knowledge library?", $"{knowledge.Items.Count} saved note(s) and file(s) will be deleted from this PC. This cannot be undone.", "Clear library")) return;
        knowledge.Items.Clear();
        knowledgeSelected = null;
        RenderKnowledge();
        await SaveKnowledgeAsync();
        Show("Library cleared", "Your knowledge library is empty.");
    }

    private async void ClearStudy(object sender, RoutedEventArgs args)
    {
        if (!studySaving) { Show("Study protected", "Study changes are not saved while the library needs recovery."); return; }
        if (!await ConfirmAsync("Clear saved study work?", $"{study.Items.Count} saved deck(s), map(s) and summaries will be deleted. This cannot be undone.", "Clear study")) return;
        study.Items.Clear();
        ClearStudyResult();
        await SaveStudyAsync();
        Show("Study cleared", "Saved study work was deleted.");
    }

    private async void ClearAllKeys(object sender, RoutedEventArgs args)
    {
        if (!await ConfirmAsync("Remove all saved keys?", "Provider API keys and the Workers AI token saved by Windows for your account will be deleted.", "Remove keys")) return;
        try
        {
            foreach (var kind in Enum.GetValues<ProviderKind>()) vault.Remove(kind);
            vault.RemoveImageToken();
            ApiKey.Password = "";
            CloudflareToken.Password = "";
            Show("Keys removed", "Saved credentials were deleted.");
        }
        catch (Exception) { Show("Keys not removed", "Windows denied the credential operation."); }
    }
}
