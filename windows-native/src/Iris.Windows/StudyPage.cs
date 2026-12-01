using System.Text;
using Iris.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Iris.Windows;

// Study: one request box per skill, a result viewer (flashcard practice, mind map outline, Markdown) and saved work.
// Generation uses the normal chat client, so cancellation, provider rules and the privacy note apply as in chat.
public sealed partial class MainWindow
{
    private StudyStore? studyStore;
    private StudyLibrary study = StudyLibrary.Empty();
    private bool studySaving = true;
    private readonly SemaphoreSlim studyGate = new(1);
    private string studyTab = "Flashcards";
    private CancellationTokenSource? studyRequest;
    private StudyItem? studyShown;            // saved item being viewed, or null for a fresh result
    private (StudyKind Kind, string Brief, string Reply)? studyFresh;
    private StudyArtifact? studyArtifact;
    private HashSet<int> studyKnown = [];
    private int studyCard;
    private bool studyRevealed;
    private static readonly Brush StudyText = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247));
    private static readonly Brush StudyMuted = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 176, 176, 184));

    private async Task LoadStudyAsync(string directory)
    {
        studyStore = new(Path.Combine(directory, "study.json"));
        try { study = await studyStore.LoadAsync(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            studySaving = false;
            Show("Study protected", "The saved study library could not be read. Iris kept the original file and will not save study changes in this session.");
        }
        ShowStudyTab();
    }

    private async Task SaveStudyAsync()
    {
        if (!studySaving || closed || studyStore is null) return;
        await studyGate.WaitAsync();
        try { await studyStore.SaveAsync(study); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        { if (!closed) Show("Study not saved", error is InvalidDataException ? error.Message : "Iris could not write the study library. Existing saved data was kept."); }
        finally { studyGate.Release(); }
    }

    // ------------------------------------------------------------ tabs

    private void StudyTabClick(object sender, RoutedEventArgs args)
    {
        studyTab = (string)((FrameworkElement)sender).Tag;
        ShowStudyTab();
    }

    private StudyKind CurrentKind => Enum.TryParse<StudyKind>(studyTab, out var kind) ? kind : StudyKind.Flashcards;

    private void ShowStudyTab()
    {
        if (closed) return;
        foreach (var (button, key) in new[] { (StudyTabFlash, "Flashcards"), (StudyTabMap, "MindMap"), (StudyTabSummary, "Summary"), (StudyTabDoubt, "Doubt"), (StudyTabPlan, "Plan"), (StudyTabSaved, "Saved") })
        {
            var on = key == studyTab;
            button.Foreground = on ? StudyText : StudyMuted;
            button.BorderBrush = on ? new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 245, 245, 247)) : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
        var saved = studyTab == "Saved";
        StudyBrief.Visibility = saved ? Visibility.Collapsed : Visibility.Visible;
        StudySavedCard.Visibility = saved ? Visibility.Visible : Visibility.Collapsed;
        if (!saved)
        {
            StudySkillTitle.Text = Iris.Core.Study.Title(CurrentKind);
            StudySkillSubtitle.Text = Iris.Core.Study.Subtitle(CurrentKind);
            FillStudyReferences();
            ClearStudyResult();
        }
        else { RenderStudySaved(); ClearStudyResult(); }
    }

    private void FillStudyReferences()
    {
        var keep = (StudyReference.SelectedItem as ComboBoxItem)?.Tag as Guid?;
        StudyReference.Items.Clear();
        StudyReference.Items.Add(new ComboBoxItem { Content = "None", Tag = Guid.Empty });
        foreach (var item in knowledge.Items.OrderByDescending(entry => entry.Added))
            StudyReference.Items.Add(new ComboBoxItem { Content = item.Title, Tag = item.Id });
        StudyReference.SelectedIndex = 0;
        if (keep is { } id && id != Guid.Empty)
            for (var i = 0; i < StudyReference.Items.Count; i++)
                if (StudyReference.Items[i] is ComboBoxItem { Tag: Guid tag } && tag == id) StudyReference.SelectedIndex = i;
    }

    private void ClearStudyResult()
    {
        studyShown = null;
        studyFresh = null;
        studyArtifact = null;
        StudyResultCard.Visibility = Visibility.Collapsed;
        StudyResult.Children.Clear();
    }

    // ------------------------------------------------------------ generate

    private async void StudyGo(object sender, RoutedEventArgs args)
    {
        if (closed || studyRequest is not null) return;
        var brief = StudyInput.Text.Trim();
        if (brief.Length is < 3) { Show("Add a request", "Type a topic or paste material first."); return; }
        var settings = workspace.Settings;
        string? key;
        try { _ = ChatClient.Endpoint(settings); key = vault.Read(settings.Provider); }
        catch (Exception error) { Show("Check Settings", error.Message); return; }

        string? reference = null;
        if ((StudyReference.SelectedItem as ComboBoxItem)?.Tag is Guid id && id != Guid.Empty)
            reference = knowledge.Items.FirstOrDefault(item => item.Id == id)?.Text;

        var kind = CurrentKind;
        using var source = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        studyRequest = source;
        StudyGenerate.IsEnabled = false;
        StudyStop.IsEnabled = true;
        StudyProgress.IsActive = true;
        StudyProgress.Visibility = Visibility.Visible;
        StudyStatus.Text = "Working…";
        ClearStudyResult();
        presence.SetWorking(true);
        var output = new StringBuilder();
        try
        {
            var prompt = Iris.Core.Study.Prompt(kind, brief, reference);
            var memory = AssistantContext.RelevantMemory(brief, workspace.Memories);
            var live = MarkdownView.Create();
            var structured = kind is StudyKind.Flashcards or StudyKind.MindMap;
            if (!structured) { StudyResultCard.Visibility = Visibility.Visible; StudyResult.Children.Add(live); StudySave.IsEnabled = false; StudyDelete.Visibility = Visibility.Collapsed; }
            var lastDraw = 0L;
            await foreach (var piece in new ChatClient(http).StreamAsync(settings, key, [new Message("user", prompt)], memory, source.Token))
            {
                output.Append(piece);
                var now = Environment.TickCount64;
                if (!structured && now - lastDraw > 80)
                {
                    lastDraw = now;
                    MarkdownView.Render(live, output.ToString(), StudyText, StudyMuted, Accent, 15, note => Show(note, ""));
                }
            }
            studyFresh = (kind, brief, output.ToString());
            ShowStudyResult(kind, output.ToString(), null);
            StudyStatus.Text = "";
            // TEMP diagnostic for the clipped scroll finding; remove after the cause is found.
            string Probe() => $"off {StudyPage.VerticalOffset:F0} view {StudyPage.ViewportHeight:F0} ext {StudyPage.ExtentHeight:F0} content {((FrameworkElement)StudyPage.Content).ActualHeight:F0} card {StudyResultCard.ActualHeight:F0} result {StudyResult.ActualHeight:F0} page {StudyPage.ActualHeight:F0} shell {Shell.ActualHeight:F0}";
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => StudyStatus.Text = "now: " + Probe());
            var probeTimer = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            probeTimer.Tick += (_, _) => { probeTimer.Stop(); StudyStatus.Text += "\nlater: " + Probe(); };
            probeTimer.Start();
        }
        catch (OperationCanceledException)
        {
            if (!closed) StudyStatus.Text = output.Length > 0 ? "Stopped. Partial text was not saved." : "Stopped.";
            ClearStudyResult();
        }
        catch (Exception error)
        {
            if (!closed) { StudyStatus.Text = Present(error); ClearStudyResult(); }
        }
        finally
        {
            studyRequest = null;
            presence.SetWorking(chatRequest is not null);
            if (!closed)
            {
                StudyGenerate.IsEnabled = true;
                StudyStop.IsEnabled = false;
                StudyProgress.IsActive = false;
                StudyProgress.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void StudyCancel(object sender, RoutedEventArgs args) => studyRequest?.Cancel();

    // ------------------------------------------------------------ results

    private void ShowStudyResult(StudyKind kind, string reply, StudyItem? saved)
    {
        studyShown = saved;
        StudyResultCard.Visibility = Visibility.Visible;
        StudyResult.Children.Clear();
        StudySave.Visibility = saved is null ? Visibility.Visible : Visibility.Collapsed;
        StudySave.IsEnabled = true;
        StudyDelete.Visibility = saved is null ? Visibility.Collapsed : Visibility.Visible;
        studyArtifact = kind is StudyKind.Flashcards or StudyKind.MindMap ? Iris.Core.Study.Parse(reply) : null;
        var note = Iris.Core.Study.Note(reply);

        if (kind == StudyKind.Flashcards && studyArtifact?.Cards is { } cards)
        {
            studyKnown = saved?.Known is { } known ? known.Where(i => i >= 0 && i < cards.Count).ToHashSet() : [];
            studyCard = 0;
            studyRevealed = false;
            if (note.Length > 0) StudyResult.Children.Add(new TextBlock { Text = note, Foreground = StudyMuted, TextWrapping = TextWrapping.Wrap, FontSize = 14 });
            var deck = new StackPanel { Spacing = 14 };
            StudyResult.Children.Add(deck);
            RenderCard(deck, cards);
            return;
        }
        if (kind == StudyKind.MindMap && studyArtifact is { Root: { } root, Branches: { } branches })
        {
            if (note.Length > 0) StudyResult.Children.Add(new TextBlock { Text = note, Foreground = StudyMuted, TextWrapping = TextWrapping.Wrap, FontSize = 14 });
            StudyResult.Children.Add(MindMapView(root, branches));
            return;
        }
        var view = MarkdownView.Create();
        var text = kind is StudyKind.Flashcards or StudyKind.MindMap
            ? "Iris could not read the " + (kind == StudyKind.Flashcards ? "deck" : "map") + " format, so here is the raw reply. Try Generate again.\n\n" + reply
            : reply;
        MarkdownView.Render(view, text, StudyText, StudyMuted, Accent, 15, n => Show(n, ""));
        StudyResult.Children.Add(view);
    }

    private void RenderCard(StackPanel host, List<StudyCard> cards)
    {
        host.Children.Clear();
        var card = cards[studyCard];
        var known = studyKnown.Contains(studyCard);
        host.Children.Add(new TextBlock { Text = $"Card {studyCard + 1} of {cards.Count} · {studyKnown.Count} known", FontSize = 13, Foreground = StudyMuted });
        var face = new StackPanel { Spacing = 14 };
        face.Children.Add(new TextBlock { Text = card.Question, FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        if (studyRevealed)
        {
            face.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 58, 58, 58)) });
            face.Children.Add(new TextBlock { Text = card.Answer, FontSize = 17, Foreground = Accent, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        }
        host.Children.Add(new Border
        {
            Child = face, Padding = new Thickness(26), MinHeight = 150, CornerRadius = new CornerRadius(16),
            Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20)), BorderBrush = known ? Accent : new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)), BorderThickness = new Thickness(known ? 2 : 1)
        });
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        Button B(string label, Action action, bool primary = false)
        {
            var button = new Button { Content = label, Style = (Style)Application.Current.Resources[primary ? "IrisPrimaryButton" : "IrisPillButton"] };
            button.Click += (_, _) => action();
            AutomationProperties.SetName(button, label);
            return button;
        }
        row.Children.Add(B("Previous", () => { studyCard = (studyCard - 1 + cards.Count) % cards.Count; studyRevealed = false; RenderCard(host, cards); }));
        row.Children.Add(B(studyRevealed ? "Hide answer" : "Show answer", () => { studyRevealed = !studyRevealed; RenderCard(host, cards); }, primary: !studyRevealed));
        if (studyRevealed)
        {
            row.Children.Add(B("Knew it", () => { studyKnown.Add(studyCard); Advance(host, cards); }, primary: true));
            row.Children.Add(B("Again", () => { studyKnown.Remove(studyCard); Advance(host, cards); }));
        }
        row.Children.Add(B("Next", () => Advance(host, cards, markNothing: true)));
        host.Children.Add(row);
    }

    private void Advance(StackPanel host, List<StudyCard> cards, bool markNothing = false)
    {
        studyCard = (studyCard + 1) % cards.Count;
        studyRevealed = false;
        RenderCard(host, cards);
        if (!markNothing && studyShown is not null) _ = PersistKnownAsync();
    }

    private async Task PersistKnownAsync()
    {
        if (studyShown is null) return;
        var index = study.Items.FindIndex(item => item.Id == studyShown.Id);
        if (index < 0) return;
        studyShown = study.Items[index] with { Known = studyKnown.Order().ToList() };
        study.Items[index] = studyShown;
        await SaveStudyAsync();
    }

    private UIElement MindMapView(string root, List<StudyBranch> branches)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(22), Padding = new Thickness(22, 10, 22, 10), Background = Accent,
            Child = new TextBlock { Text = root, FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 16, 24, 39)), TextWrapping = TextWrapping.Wrap }
        });
        foreach (var branch in branches)
        {
            var details = new StackPanel { Spacing = 4, Margin = new Thickness(0, 4, 0, 0) };
            foreach (var detail in branch.Details)
                details.Children.Add(new TextBlock { Text = "•  " + detail, FontSize = 14, Foreground = StudyMuted, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            var content = new StackPanel
            {
                Children = { new TextBlock { Text = branch.Title, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap }, details }
            };
            panel.Children.Add(new Border
            {
                Margin = new Thickness(26, 0, 0, 0), Padding = new Thickness(18, 12, 18, 12), CornerRadius = new CornerRadius(14), Child = content,
                Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20)), BorderBrush = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)), BorderThickness = new Thickness(1, 1, 1, 1)
            });
        }
        return panel;
    }

    // ------------------------------------------------------------ saved work

    private async void StudySaveClick(object sender, RoutedEventArgs args)
    {
        if (studyFresh is not { } fresh) return;
        if (!studySaving) { Show("Study protected", "Study changes are not saved while the library needs recovery."); return; }
        if (study.Items.Count >= StudyStore.MaxItems) { Show("Study is full", "Delete a saved item before adding another."); return; }
        var title = fresh.Brief.Length > 60 ? fresh.Brief[..60] + "…" : fresh.Brief;
        var item = new StudyItem(Guid.NewGuid(), fresh.Kind, title.Replace('\n', ' '), fresh.Brief, fresh.Reply, DateTimeOffset.Now, fresh.Kind == StudyKind.Flashcards ? studyKnown.Order().ToList() : null);
        study.Items.Insert(0, item);
        studyFresh = null;
        studyShown = item;
        StudySave.Visibility = Visibility.Collapsed;
        StudyDelete.Visibility = Visibility.Visible;
        StudyStatus.Text = "Saved. Find it under Saved.";
        await SaveStudyAsync();
    }

    private async void StudyDeleteClick(object sender, RoutedEventArgs args)
    {
        if (studyShown is not { } item || !studySaving) return;
        if (!await ConfirmAsync("Delete this saved item?", item.Title, "Delete")) return;
        study.Items.RemoveAll(entry => entry.Id == item.Id);
        ClearStudyResult();
        RenderStudySaved();
        await SaveStudyAsync();
    }

    private void RenderStudySaved()
    {
        StudySavedList.Children.Clear();
        StudySavedEmpty.Visibility = study.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var item in study.Items)
        {
            var kindLabel = Iris.Core.Study.Title(item.Kind);
            var button = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(16, 12, 16, 12),
                CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 20, 20, 20)),
                BorderBrush = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)),
                Content = new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        new TextBlock { Text = item.Title, FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                        new TextBlock { Text = kindLabel + " · " + item.Created.LocalDateTime.ToString("d MMMM yyyy"), FontSize = 12, Foreground = StudyMuted }
                    }
                }
            };
            AutomationProperties.SetName(button, item.Title + ", " + kindLabel);
            button.Click += (_, _) => { ShowStudyResult(item.Kind, item.Text, item); };
            StudySavedList.Children.Add(button);
        }
    }

    private void StudyToChat(object sender, RoutedEventArgs args)
    {
        var reply = studyShown?.Text ?? studyFresh?.Reply;
        if (string.IsNullOrEmpty(reply)) return;
        var text = Iris.Core.Study.Note(reply);
        if (text.Length == 0) text = Markdown.Plain(reply);
        SetAttachment((studyShown?.Title ?? "Study result", text.Length > 30000 ? text[..30000] : text));
        Navigation.SelectedItem = ChatItem;
        Composer.Focus(FocusState.Programmatic);
    }
}
