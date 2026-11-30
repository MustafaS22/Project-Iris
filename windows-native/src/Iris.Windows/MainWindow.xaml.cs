using System.Text;
using Iris.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Iris.Windows;

public sealed partial class MainWindow : Window
{
    private readonly HttpClient http = new(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(15) });
    private readonly StateStore store;
    private readonly UserVault vault;
    private readonly SemaphoreSlim saveGate = new(1);
    private readonly Dictionary<Guid, CancellationTokenSource> agentRuns = [];
    private readonly NativeSpeech speech = new();
    private readonly DesktopPresence presence;
    private readonly FloatingCompanion floating;
    private bool speakNextReply;
    private bool sendAfterDictation;
    private Workspace workspace = Workspace.Empty();
    private Conversation? selected;
    private CancellationTokenSource? chatRequest;
    private CancellationTokenSource? desktopRequest;
    private CancellationTokenSource? imageRequest;
    private CancellationTokenSource? captureRequest;
    private CancellationTokenSource? mcpRequest;
    private McpClient? mcp;
    private Uri? mcpEndpoint;
    private byte[]? lastImage;
    private (string Name, string Text)? attachment;
    private bool started;
    private bool savingAllowed = true;
    private bool updatingHistory;
    private bool dictating;
    private bool closed;

    public SolidColorBrush Accent { get; } = new(global::Windows.UI.Color.FromArgb(255, 234, 188, 143));
    // Low-alpha accent fills used for the user's bubble and New conversation, as on the Mac.
    public SolidColorBrush AccentTint { get; } = new(global::Windows.UI.Color.FromArgb(38, 234, 188, 143));
    public SolidColorBrush AccentEdge { get; } = new(global::Windows.UI.Color.FromArgb(70, 234, 188, 143));
    private readonly DispatcherTimer faceBlink = new() { Interval = TimeSpan.FromSeconds(15) };
    private bool reduceMotion;

    public MainWindow()
    {
        InitializeComponent();
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AriZe", "Iris");
        store = new(Path.Combine(path, "workspace.json"));
        vault = new(Path.Combine(path, "credentials"));
        // Fit the preferred size inside the work area: a fixed 1030x730 ran off-screen on a
        // small Windows 11 ARM64 VM display (observed Nov 30, 2026).
        var work = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min(1030, work.Width);
        var height = Math.Min(730, work.Height);
        AppWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(
            work.X + (work.Width - width) / 2, work.Y + (work.Height - height) / 2, width, height));
        var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Iris.ico");
        if (File.Exists(icon)) AppWindow.SetIcon(icon);
        // One charcoal title row like the Mac's integrated header; system caption buttons stay native.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleDrag);
        if (Microsoft.UI.Windowing.AppWindowTitleBar.IsCustomizationSupported())
        {
            var bar = AppWindow.TitleBar;
            bar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            bar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
            bar.ButtonForegroundColor = global::Windows.UI.Color.FromArgb(255, 245, 245, 247);
            bar.ButtonHoverBackgroundColor = global::Windows.UI.Color.FromArgb(255, 44, 44, 44);
            bar.ButtonInactiveForegroundColor = global::Windows.UI.Color.FromArgb(255, 126, 126, 134);
        }
        faceBlink.Tick += (_, _) => BlinkFace();
        presence = new(this, Accent);
        floating = new(Accent, () => chatRequest is not null || dictating, AskFromFloating, DictateFromFloating,
            () => chatRequest?.Cancel(), OpenChatFromFloating);
        presence.NotchChanged += () => NotchToggled?.Invoke();
        presence.FloatingRequested += () => SetFloating(!floating.Visible, persist: true);
        presence.TypingRequested += () => { SetFloating(true, persist: true); floating.ShowTyping(); };
        floating.RoamingChanged += async roam =>
        {
            workspace = workspace with { Settings = workspace.Settings with { Roaming = roam } };
            RoamingToggle.IsOn = roam;
            await SaveAsync();
        };
        ShortcutStatus.Text = presence.HasShortcut ? "Ctrl+Alt+Space opens the notch. Ctrl+Alt+F shows floating Iris and Ctrl+Alt+T opens its typing panel." : "Ctrl+Alt+Space is unavailable. Click the notch at the top of the display.";
        Closed += (_, _) =>
        {
            closed = true;
            faceBlink.Stop();
            studyRequest?.Cancel();
            floating.Hide();
            chatRequest?.Cancel();
            desktopRequest?.Cancel();
            imageRequest?.Cancel();
            captureRequest?.Cancel();
            mcpRequest?.Cancel();
            foreach (var running in agentRuns.Values) running.Cancel();
            speech.Dispose();
            presence.Dispose();
            http.Dispose();
        };
    }

    private async void Start(object sender, RoutedEventArgs args)
    {
        if (started) return;
        started = true;
        try { workspace = await store.LoadAsync(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            savingAllowed = false;
            Show("Workspace protected", "Saved data could not be read. Iris will keep the original file and will not save changes in this session.");
        }
        if (closed) return;
        Navigation.SelectedItem = ChatItem;
        PopulateSettings();
        UpdateHistory(workspace.Chats.FirstOrDefault());
        RenderMemories();
        RenderAgents();
        await LoadKnowledgeAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AriZe", "Iris"));
        await LoadStudyAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AriZe", "Iris"));
        // First run: a new workspace with no chats and no model configured starts the guided setup once.
        if (!workspace.Settings.Onboarded && workspace.Chats.Count == 0 && string.IsNullOrWhiteSpace(workspace.Settings.Model) && savingAllowed) ShowOnboarding(0);
    }

    private void Navigate(object sender, SelectionChangedEventArgs args)
    {
        if ((Navigation.SelectedItem as ListViewItem)?.Tag is string tag) ShowPage(tag);
    }

    private void OpenSettings(object sender, RoutedEventArgs args)
    {
        Navigation.SelectedItem = null;
        ShowPage("settings");
    }

    private void ToggleSidebar(object sender, RoutedEventArgs args)
    {
        var hide = Sidebar.Visibility == Visibility.Visible;
        Sidebar.Visibility = hide ? Visibility.Collapsed : Visibility.Visible;
        SidebarColumn.Width = hide ? new GridLength(0) : new GridLength(290);
        ShowSidebarButton.Visibility = hide ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowPage(string tag)
    {
        PageTitle.Text = tag switch
        {
            "agents" => "Agents", "memory" => "Memory", "knowledge" => "Knowledge", "study" => "Study", "computer" => "Computer", "images" => "Images",
            "mcp" => "Connections", "settings" => "Settings", _ => "Chat"
        };
        ChatActions.Visibility = tag == "chat" ? Visibility.Visible : Visibility.Collapsed;
        ChatPage.Visibility = tag == "chat" ? Visibility.Visible : Visibility.Collapsed;
        AgentsPage.Visibility = tag == "agents" ? Visibility.Visible : Visibility.Collapsed;
        MemoryPage.Visibility = tag == "memory" ? Visibility.Visible : Visibility.Collapsed;
        KnowledgePage.Visibility = tag == "knowledge" ? Visibility.Visible : Visibility.Collapsed;
        StudyPage.Visibility = tag == "study" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "study" && started) ShowStudyTab();
        if (tag == "knowledge" && started) RenderKnowledge();
        ComputerPage.Visibility = tag == "computer" ? Visibility.Visible : Visibility.Collapsed;
        ImagePage.Visibility = tag == "images" ? Visibility.Visible : Visibility.Collapsed;
        McpPage.Visibility = tag == "mcp" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ChooseChat(object sender, SelectionChangedEventArgs args)
    {
        if (updatingHistory) return;
        if (chatRequest is not null) { UpdateHistory(selected); return; }
        selected = History.SelectedItem as Conversation;
        SetAttachment(null);
        if (selected is not null) Navigation.SelectedItem = ChatItem;
        RenderChat();
    }

    // Enter sends, Shift+Enter inserts a line break (Mac composer behavior).
    private void ComposerKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs args)
    {
        if (args.Key != global::Windows.System.VirtualKey.Enter) return;
        var shift = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.Shift);
        if (shift.HasFlag(global::Windows.UI.Core.CoreVirtualKeyStates.Down)) return;
        args.Handled = true;
        if (SendButton.IsEnabled) Send(SendButton, new RoutedEventArgs());
    }

    private void SetBusy(bool busy)
    {
        StopButton.IsEnabled = busy;
        StopButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        SendButton.IsEnabled = !busy;
    }

    private void NewChat(object sender, RoutedEventArgs args)
    {
        if (chatRequest is not null) { Show("Chat is active", "Stop the current response first."); return; }
        Composer.Text = "";
        SetAttachment(null);
        Navigation.SelectedItem = ChatItem;
        UpdateHistory(null);
        Composer.Focus(FocusState.Programmatic);
    }

    private async void DeleteChat(object sender, RoutedEventArgs args)
    {
        if (selected is null || chatRequest is not null) return;
        var conversation = selected;
        var dialog = new ContentDialog
        {
            XamlRoot = Shell.XamlRoot, Title = "Delete this conversation?",
            Content = conversation.Title, PrimaryButtonText = "Delete", CloseButtonText = "Cancel"
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || chatRequest is not null) return;
        workspace.Chats.Remove(conversation);
        UpdateHistory(workspace.Chats.FirstOrDefault());
        await SaveAsync();
    }

    private async void Send(object sender, RoutedEventArgs args)
    {
        if (closed || !started || chatRequest is not null) return;
        var prompt = Composer.Text.Trim();
        if (prompt.Length is < 1 or > 12000) { Show("Message length", "Enter a message of 1 to 12,000 characters."); return; }
        if (prompt.StartsWith("@image ", StringComparison.OrdinalIgnoreCase))
        {
            if (prompt.Length > 2055) { Show("Image prompt length", "Use up to 2,048 characters after @image."); return; }
            Navigation.SelectedItem = ImageItem;
            ImagePrompt.Text = prompt[7..];
            Composer.Text = "";
            await CreateImageAsync();
            return;
        }
        if (prompt.StartsWith("@document ", StringComparison.OrdinalIgnoreCase))
            prompt = "Write a complete standalone document in Markdown.\n\n" + prompt[10..];
        string? key;
        var settings = workspace.Settings;
        try { _ = ChatClient.Endpoint(settings); key = vault.Read(settings.Provider); }
        catch (Exception error) { Show("Check Settings", error.Message); return; }

        var target = selected;
        if (target is null)
        {
            if (workspace.Chats.Count >= 100) { Show("History is full", "Export and remove an older conversation before starting another."); return; }
            target = new(Guid.NewGuid(), prompt.Length > 55 ? prompt[..55] + "…" : prompt, []);
            workspace.Chats.Insert(0, target);
        }
        var references = AssistantContext.RelevantMemory(prompt, workspace.Memories) + KnowledgeReferences(prompt);
        if (attachment is { } textFile)
            references += $"\nExplicitly attached text ({textFile.Name}):\n{textFile.Text}";
        target.Messages.Add(new("user", attachment is { } file ? prompt + $"\n\n[Attached {file.Name}]" : prompt));
        Composer.Text = "";
        SetAttachment(null);
        using var source = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        chatRequest = source;
        SetBusy(true);
        UpdateEyes(18);
        UpdateHistory(target);
        streamingText = "";
        RaiseChatUpdated();
        Greeting.Visibility = Visibility.Collapsed;
        TranscriptScroll.Visibility = Visibility.Visible;
        var live = AppendMessage(new("assistant", "Working…"));
        var output = new StringBuilder();
        try
        {
            await SaveAsync();
            await foreach (var delta in new ChatClient(http).StreamAsync(settings, key, target.Messages, references, source.Token))
            {
                output.Append(delta);
                streamingText = output.ToString();
                live(streamingText);
                RaiseChatUpdated();
                ScrollToEnd();
            }
            target.Messages.Add(new("assistant", output.ToString()));
            if (speakNextReply && !closed)
            {
                try { await speech.SpeakAsync(Markdown.Plain(output.ToString())); }
                catch (Exception) { Show("Voice unavailable", "Check your installed Windows voices."); }
            }
        }
        catch (OperationCanceledException)
        {
            if (output.Length > 0) target.Messages.Add(new("assistant", output + "\n\n[Response stopped]"));
            if (!closed) Show("Response stopped", "You can send another message.");
        }
        catch (Exception error)
        {
            if (output.Length > 0) target.Messages.Add(new("assistant", output + "\n\n[Response interrupted]"));
            if (!closed) Show("Response interrupted", Present(error));
        }
        finally
        {
            chatRequest = null;
            speakNextReply = false;
            streamingText = null;
            if (!closed)
            {
                SetBusy(false);
                UpdateEyes(24);
                RenderChat();
                RaiseChatUpdated();
                await SaveAsync();
            }
        }
    }

    private void StopChat(object sender, RoutedEventArgs args) => chatRequest?.Cancel();

    private async void StartAgent(object sender, RoutedEventArgs args)
    {
        if (closed || !started) return;
        var task = AgentObjective.Text.Trim();
        if (task.Length is < 1 or > 12000) { Show("Agent objective", "Enter a task of 1 to 12,000 characters."); return; }
        if (agentRuns.Count >= 2) { Show("Agents are busy", "Stop or finish a task before starting another."); return; }
        if (workspace.Jobs.Count >= 60) { Show("Agent history is full", "Remove an older task before starting another."); return; }
        var settings = workspace.Settings;
        string? key;
        try { _ = ChatClient.Endpoint(settings); key = vault.Read(settings.Provider); }
        catch (Exception error) { Show("Check Settings", error.Message); return; }
        var name = task.Length > 38 ? task[..38] + "…" : task;
        var job = new AgentJob(Guid.NewGuid(), name, task, JobStatus.Running);
        workspace.Jobs.Insert(0, job);
        AgentObjective.Text = "";
        using var token = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        agentRuns.Add(job.Id, token);
        RenderAgents();
        await SaveAsync();
        var answer = new StringBuilder();
        try
        {
            var context = AssistantContext.RelevantMemory(task, workspace.Memories);
            var request = new Message("user", "Work through this assignment and report your findings or draft.\n\n" + task);
            await foreach (var text in new ChatClient(http).StreamAsync(settings, key, [request], context, token.Token))
                answer.Append(text);
            FinishJob(job, JobStatus.Completed, answer.ToString());
        }
        catch (OperationCanceledException) { FinishJob(job, JobStatus.Stopped, answer.ToString()); }
        catch (Exception error) { FinishJob(job, JobStatus.Failed, Present(error)); }
        finally
        {
            agentRuns.Remove(job.Id);
            if (!closed) { RenderAgents(); await SaveAsync(); }
        }
    }

    private void FinishJob(AgentJob job, JobStatus status, string output)
    {
        var index = workspace.Jobs.FindIndex(item => item.Id == job.Id);
        if (index >= 0) workspace.Jobs[index] = job with { Status = status, Result = output };
    }

    private async void SaveMemory(object sender, RoutedEventArgs args)
    {
        var text = MemoryEntry.Text.Trim();
        if (text.Length is < 1 or > 500) { Show("Memory length", "Enter 1 to 500 characters."); return; }
        if (workspace.Memories.Count >= 250) { Show("Memory is full", "Remove an entry before adding another."); return; }
        workspace.Memories.Insert(0, new(Guid.NewGuid(), text));
        MemoryEntry.Text = "";
        RenderMemories();
        await SaveAsync();
    }

    private void RenderMemories()
    {
        MemoryList.Children.Clear();
        foreach (var memory in workspace.Memories)
        {
            var stack = new StackPanel { Spacing = 8 };
            stack.Children.Add(new TextBlock { Text = memory.Text, TextWrapping = TextWrapping.Wrap });
            var remove = new Button { Content = "Forget" };
            remove.Click += async (_, _) => { workspace.Memories.Remove(memory); RenderMemories(); await SaveAsync(); };
            stack.Children.Add(remove);
            MemoryList.Children.Add(Card(stack));
        }
    }

    private void RenderAgents()
    {
        AgentList.Children.Clear();
        foreach (var job in workspace.Jobs)
        {
            var stack = new StackPanel { Spacing = 9 };
            stack.Children.Add(new TextBlock { Text = job.Name + " · " + job.Status, TextWrapping = TextWrapping.Wrap, FontSize = 16 });
            if (job.Result.Length > 0)
                stack.Children.Add(new TextBlock { Text = job.Result, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            var button = new Button { Content = job.Status == JobStatus.Running ? "Stop" : "Remove" };
            button.Click += async (_, _) =>
            {
                if (agentRuns.TryGetValue(job.Id, out var token)) token.Cancel();
                else { workspace.Jobs.RemoveAll(item => item.Id == job.Id); RenderAgents(); await SaveAsync(); }
            };
            stack.Children.Add(button);
            AgentList.Children.Add(Card(stack));
        }
    }

    private void UpdateHistory(Conversation? chat)
    {
        updatingHistory = true;
        selected = chat;
        History.ItemsSource = workspace.Chats.ToArray();
        History.SelectedItem = chat;
        updatingHistory = false;
        RenderChat();
    }

    private void RenderChat()
    {
        Transcript.Children.Clear();
        var hasMessages = selected?.Messages.Count > 0;
        Greeting.Visibility = hasMessages ? Visibility.Collapsed : Visibility.Visible;
        TranscriptScroll.Visibility = hasMessages ? Visibility.Visible : Visibility.Collapsed;
        if (selected is null) return;
        foreach (var message in selected.Messages.TakeLast(60)) AppendMessage(message);
        ScrollToEnd();
    }

    /// Adds a message to the transcript and returns a setter that re-renders its text while it streams.
    private Action<string> AppendMessage(Message message)
    {
        var secondary = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 176, 176, 184));
        var foreground = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247));
        var view = MarkdownView.Create();
        var current = message.Text;
        var lastDraw = 0L;
        void Draw(string text, bool force)
        {
            current = text;
            var now = Environment.TickCount64;
            if (!force && now - lastDraw < 70) return; // streaming: at most ~14 redraws a second
            lastDraw = now;
            MarkdownView.Render(view, text, foreground, secondary, Accent, 16, note => Show(note, ""));
        }
        Draw(message.Text, true);
        if (message.Role == "user")
        {
            // Mac: right-aligned warm bubble tinted with the accent.
            Transcript.Children.Add(new Border
            {
                Child = view, Padding = new Thickness(20, 13, 20, 13), CornerRadius = new CornerRadius(18),
                Background = AccentTint, BorderBrush = AccentEdge, BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Right, MaxWidth = 720
            });
            return text => Draw(text, true);
        }
        // Mac: small static eye mark beside a charcoal answer card with an accent action.
        var stack = new StackPanel { Spacing = 12 };
        stack.Children.Add(view);
        var speak = new Button
        {
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), Padding = new Thickness(0),
            Foreground = Accent, Content = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 7,
                Children =
                {
                    new FontIcon { Glyph = "\uE767", FontSize = 14, Foreground = Accent },
                    new TextBlock { Text = "Read aloud", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = Accent }
                }
            }
        };
        AutomationProperties.SetName(speak, "Read aloud");
        speak.Click += async (_, _) =>
        {
            try { await speech.SpeakAsync(Markdown.Plain(current)); }
            catch (Exception) { if (!closed) Show("Voice unavailable", "Check your installed Windows voices."); }
        };
        stack.Children.Add(speak);
        var row = new Grid { ColumnSpacing = 14, HorizontalAlignment = HorizontalAlignment.Stretch };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 18, 0, 0), VerticalAlignment = VerticalAlignment.Top,
            Children = { Eye(5, 11), Eye(5, 11) }
        });
        var card = Card(stack);
        card.HorizontalAlignment = HorizontalAlignment.Left;
        card.MaxWidth = 900;
        Grid.SetColumn(card, 1);
        row.Children.Add(card);
        Transcript.Children.Add(row);
        return text => Draw(text, false);
    }

    private Border Eye(double width, double height) => new()
    {
        Width = width, Height = height, CornerRadius = new CornerRadius(width / 2), Background = Accent
    };

    private void ScrollToEnd() => DispatcherQueue.TryEnqueue(() =>
        TranscriptScroll.ChangeView(null, TranscriptScroll.ScrollableHeight, null, disableAnimation: true));

    private static Border Card(UIElement content) => new()
    {
        Child = content, Padding = new Thickness(22, 18, 22, 16), CornerRadius = new CornerRadius(18),
        Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 30, 30, 30)),
        BorderBrush = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)), BorderThickness = new Thickness(1)
    };

    private void SetAttachment((string Name, string Text)? file)
    {
        attachment = file;
        AttachmentLabel.Text = file is { } selection ? "Attached · " + selection.Name : "";
        AttachmentRow.Visibility = file is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RemoveAttachment(object sender, RoutedEventArgs args) => SetAttachment(null);

    private async void Attach(object sender, RoutedEventArgs args)
    {
        if (chatRequest is not null) return;
        try
        {
            var picker = new FileOpenPicker();
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            foreach (var ext in new[] { ".txt", ".md", ".csv", ".json" }) picker.FileTypeFilter.Add(ext);
            var file = await picker.PickSingleFileAsync();
            if (file is null || closed) return;
            await using var input = await file.OpenStreamForReadAsync();
            if (input.Length > 32768) { Show("File too large", "Choose a text file of at most 32 KiB."); return; }
            using var reader = new StreamReader(input);
            var text = await reader.ReadToEndAsync();
            if (!closed && chatRequest is null) SetAttachment((file.Name, text));
        }
        catch (Exception) { if (!closed) Show("Attachment unavailable", "Iris could not read the selected text file."); }
    }

    private async void CaptureWindow(object sender, RoutedEventArgs args)
    {
        if (captureRequest is not null || chatRequest is not null || closed) return;
        using var source = new CancellationTokenSource();
        captureRequest = source;
        try
        {
            var text = await WindowCapture.ReadSelectedWindowAsync(WindowNative.GetWindowHandle(this), source.Token);
            if (text is null || closed || chatRequest is not null) return;
            if (text.Length == 0) { Show("No text found", "The selected content may be protected or contain no readable text."); return; }
            SetAttachment(("Selected screen text", text));
            Show("Screen text attached", "Review the selection and send it with a question. Iris attaches extracted text.");
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (!closed) Show("Capture unavailable", Present(error)); }
        finally { captureRequest = null; }
    }

    private async void AttachScreenshot(object sender, RoutedEventArgs args)
    {
        if (chatRequest is not null || closed) return;
        try
        {
            var picker = new FileOpenPicker();
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg", ".bmp" }) picker.FileTypeFilter.Add(ext);
            var file = await picker.PickSingleFileAsync();
            if (file is null || closed) return;
            var text = await DesktopTools.ReadScreenshotAsync(file);
            if (closed || chatRequest is not null) return;
            if (text.Length == 0) { Show("No text found", "Try a sharper screenshot or attach text instead."); return; }
            SetAttachment(($"OCR · {file.Name}", text));
        }
        catch (Exception error)
        {
            if (!closed) Show("Screenshot unavailable", error is InvalidDataException or InvalidOperationException
                ? error.Message : "Windows could not read text from the selected image.");
        }
    }

    private async void OpenApp(object sender, RoutedEventArgs args)
    {
        if (desktopRequest is not null || AppTargets.SelectedItem is not string app) return;
        using var source = new CancellationTokenSource();
        desktopRequest = source;
        OpenAppButton.IsEnabled = false;
        StopDesktopButton.IsEnabled = true;
        DesktopResult.Text = "Opening " + app + "…";
        presence.SetWorking(true);
        UpdateEyes(18);
        try
        {
            var observed = await DesktopTools.OpenAndObserveAsync(app, source.Token);
            if (!closed) DesktopResult.Text = observed
                ? $"Observed {app} in the foreground."
                : $"Asked Windows to open {app}, but Iris could not verify its window.";
        }
        catch (OperationCanceledException) { if (!closed) DesktopResult.Text = "Stopped checking the app window."; }
        catch (Exception) { if (!closed) DesktopResult.Text = $"Windows could not open {app}."; }
        finally
        {
            desktopRequest = null;
            if (!closed)
            {
                OpenAppButton.IsEnabled = true;
                StopDesktopButton.IsEnabled = false;
                presence.SetWorking(false);
                UpdateEyes(chatRequest is null ? 24 : 18);
            }
        }
    }

    private void StopDesktop(object sender, RoutedEventArgs args) => desktopRequest?.Cancel();

    private async void ExportChat(object sender, RoutedEventArgs args)
    {
        if (selected is null) return;
        var content = string.Join("\n\n", selected.Messages.Select(message => "## " + (message.Role == "user" ? "You" : "Iris") + "\n\n" + message.Text));
        try
        {
            var picker = new FileSavePicker { SuggestedFileName = "Iris conversation" };
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
            picker.FileTypeChoices.Add("Markdown", [".md"]);
            var file = await picker.PickSaveFileAsync();
            if (file is not null) await FileIO.WriteTextAsync(file, content);
        }
        catch (Exception) { if (!closed) Show("Export failed", "Iris could not write the selected file."); }
    }

    private async void Dictate(object sender, RoutedEventArgs args)
    {
        if (dictating || closed) return;
        dictating = true;
        VoiceButton.IsEnabled = false;
        UpdateEyes(30);
        try
        {
            var transcript = await speech.DictateAsync();
            if (!closed && transcript.Length > 0)
            {
                Composer.Text = (Composer.Text + " " + transcript).Trim();
                if (sendAfterDictation) { speakNextReply = true; sendAfterDictation = false; dictating = false; Send(SendButton, new RoutedEventArgs()); }
            }
        }
        catch (Exception) { if (!closed) Show("Dictation unavailable", "Check Windows microphone access and speech settings."); }
        finally
        {
            dictating = false;
            sendAfterDictation = false;
            if (!closed) { VoiceButton.IsEnabled = true; UpdateEyes(chatRequest is null ? 24 : 18); }
        }
    }

    private void ProviderChanged(object sender, SelectionChangedEventArgs args)
    {
        if (EndpointField is not null) EndpointField.IsEnabled = Provider.SelectedIndex == 0;
        if (ApiKey is not null) ApiKey.Password = "";
    }

    private void PopulateSettings()
    {
        var settings = workspace.Settings;
        Provider.SelectedIndex = (int)settings.Provider;
        EndpointField.Text = settings.Endpoint;
        ModelField.Text = settings.Model;
        CloudflareAccount.Text = settings.CloudflareAccount;
        updatingSettings = true;
        accentChoice = settings.Accent.StartsWith("hue:", StringComparison.Ordinal) || AccentPresets.Contains(settings.Accent) ? settings.Accent : "Apricot";
        if (accentChoice.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(accentChoice[4..], out var savedHue)) HueSlider.Value = savedHue;
        RateSlider.Value = Math.Clamp(settings.SpeechRate, 0.6, 1.6);
        updatingSettings = false;
        BuildThemeCards();
        BuildComputerApps();
        speech.VoiceId = settings.Voice;
        speech.Rate = settings.SpeechRate;
        if (VoicePicker.Items.Count > 0) SelectVoice(settings.Voice);
        ShowSettingsTab();
        CapsuleToggle.IsOn = settings.Capsule;
        MotionToggle.IsOn = settings.ReduceMotion;
        FloatingToggle.IsOn = settings.Floating;
        RoamingToggle.IsOn = settings.Roaming;
        var accent = ThemeColor(settings.Accent);
        Accent.Color = accent;
        AccentTint.Color = global::Windows.UI.Color.FromArgb(38, accent.R, accent.G, accent.B);
        AccentEdge.Color = global::Windows.UI.Color.FromArgb(70, accent.R, accent.G, accent.B);
        ProviderLabel.Text = settings.Provider switch { ProviderKind.OpenAI => "OpenAI", ProviderKind.Gemini => "Gemini", _ => "Local" };
        reduceMotion = settings.ReduceMotion;
        if (reduceMotion) { faceBlink.Stop(); Gaze.X = Gaze.Y = 0; } else faceBlink.Start();
        presence.Configure(settings.Capsule, settings.ReduceMotion);
        floating.Configure(!settings.ReduceMotion, settings.Roaming);
        if (started) SetFloating(settings.Floating, persist: false);
    }

    private async void SaveSettings(object sender, RoutedEventArgs args)
    {
        if (!savingAllowed) { Show("Workspace protected", "Settings will not be saved while the workspace needs recovery."); return; }
        var settings = new Settings((ProviderKind)Math.Max(0, Provider.SelectedIndex), EndpointField.Text.Trim(), ModelField.Text.Trim(),
            AccentValue(), CapsuleToggle.IsOn, MotionToggle.IsOn, CloudflareAccount.Text.Trim(), FloatingToggle.IsOn, RoamingToggle.IsOn,
            VoiceId(), Math.Round(RateSlider.Value, 2), DisabledAppsValue(), workspace.Settings.Onboarded);
        try
        {
            if (!string.IsNullOrEmpty(settings.Model)) _ = ChatClient.Endpoint(settings);
            if (!string.IsNullOrWhiteSpace(ApiKey.Password)) vault.Save(settings.Provider, ApiKey.Password.Trim());
            if (!string.IsNullOrWhiteSpace(CloudflareToken.Password)) vault.SaveImageToken(CloudflareToken.Password.Trim());
            ApiKey.Password = "";
            CloudflareToken.Password = "";
            workspace = workspace with { Settings = settings };
            PopulateSettings();
            await SaveAsync();
        }
        catch (Exception error) { Show("Settings not saved", Present(error)); }
    }

    private void ClearKey(object sender, RoutedEventArgs args)
    {
        try
        {
            vault.Remove((ProviderKind)Math.Max(0, Provider.SelectedIndex));
            ApiKey.Password = "";
            Show("Key removed", "The selected provider’s saved credential was removed.");
        }
        catch (Exception) { Show("Key not removed", "Windows denied the credential operation."); }
    }

    private async Task SaveAsync()
    {
        if (!savingAllowed || closed) return;
        await saveGate.WaitAsync();
        try { if (!closed) await store.SaveAsync(workspace); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        { if (!closed) Show("Save failed", "Iris could not write the workspace. Existing saved data was kept."); }
        finally { saveGate.Release(); }
    }

    private async void SetFloating(bool show, bool persist)
    {
        if (closed) return;
        if (show) floating.Show(); else floating.Hide();
        FloatingToggle.IsOn = show;
        if (persist) FloatingToggled?.Invoke(); // only a user action counts as trying it, not a settings refresh
        if (!persist || workspace.Settings.Floating == show) return;
        workspace = workspace with { Settings = workspace.Settings with { Floating = show } };
        await SaveAsync();
    }

    // Floating typing: send through the normal chat pipeline, then read the reply aloud (Mac: natural speech is
    // the floating output; full text stays in the desktop chat).
    private void AskFromFloating(string text) => AskFrom(text, true);

    private void DictateFromFloating()
    {
        if (closed || dictating || chatRequest is not null) return;
        sendAfterDictation = true;
        Dictate(VoiceButton, new RoutedEventArgs());
    }

    private void OpenChatFromFloating()
    {
        floating.Hide();
        FloatingToggle.IsOn = false;
        Activate();
    }

    // Callers pass the legacy 24 (idle) / 18 (busy) scale; the desktop face is drawn at Mac size.
    private void UpdateEyes(double height)
    {
        LeftEye.Height = RightEye.Height = height * 34 / 24;
        presence.SetEyeHeight(height * .45);
    }

    // Mac avatar motion: a quick blink on a 15-second cycle; none under Reduce Motion.
    private void BlinkFace()
    {
        if (reduceMotion || closed) return;
        var board = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
        foreach (var lid in new[] { LeftLid, RightLid })
        {
            var close = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = 1, To = 0.1, Duration = TimeSpan.FromMilliseconds(80), AutoReverse = true,
                EasingFunction = new Microsoft.UI.Xaml.Media.Animation.QuadraticEase()
            };
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(close, lid);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(close, "ScaleY");
            board.Children.Add(close);
        }
        board.Begin();
    }

    // Mac nearby-cursor gaze: eyes ease toward a pointer with soft radial falloff (~192 pt).
    private void TrackPointer(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs args)
    {
        if (reduceMotion || ChatPage.Visibility != Visibility.Visible || Face.ActualWidth == 0) return;
        var point = args.GetCurrentPoint(Face).Position;
        var dx = point.X - Face.ActualWidth / 2;
        var dy = point.Y - Face.ActualHeight / 2;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        var influence = Math.Clamp(1 - (distance - 60) / 420, 0, 1);
        var scale = distance < 1 ? 0 : influence / distance;
        Gaze.X += (dx * scale * 9 - Gaze.X) * 0.35;
        Gaze.Y += (dy * scale * 6 - Gaze.Y) * 0.35;
    }

    private void Show(string title, string text)
    {
        Notice.Title = title;
        Notice.Message = text;
        Notice.IsOpen = true;
    }

    private static string Present(Exception error) => error is ArgumentException or InvalidOperationException or HttpRequestException or InvalidDataException
        ? error.Message : "The operation could not finish. Check the provider or permission and try again.";

    internal static global::Windows.UI.Color ThemeColor(string theme) => theme.StartsWith("hue:", StringComparison.Ordinal) && int.TryParse(theme[4..], out var hue) && hue is >= 0 and <= 359
        ? HueColor(hue) : theme switch
    {
        "Lavender" => global::Windows.UI.Color.FromArgb(255, 192, 162, 246),
        "Sage" => global::Windows.UI.Color.FromArgb(255, 170, 201, 169),
        "Ocean" => global::Windows.UI.Color.FromArgb(255, 143, 190, 237),
        _ => global::Windows.UI.Color.FromArgb(255, 234, 188, 143)
    };
}
