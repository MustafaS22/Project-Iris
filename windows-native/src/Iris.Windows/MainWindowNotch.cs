using Iris.Core;
using Microsoft.UI.Xaml;

namespace Iris.Windows;

// Surface for the notch and floating companion: a read-only view of the chat state plus the few actions
// they may start. Everything goes through the normal Send pipeline, so cancellation, persistence and
// provider rules stay in one place.
public sealed partial class MainWindow
{
    private string? streamingText;

    internal event Action? ChatUpdated;
    internal void RaiseChatUpdated() => ChatUpdated?.Invoke();

    internal IReadOnlyList<Message> CurrentMessages => selected?.Messages ?? [];
    internal string? StreamingText => streamingText;
    internal bool Busy => chatRequest is not null || dictating;
    internal string? RecentTitle => workspace.Chats.FirstOrDefault()?.Title;
    internal string ProviderName => workspace.Settings.Provider switch { ProviderKind.OpenAI => "OpenAI", ProviderKind.Gemini => "Gemini", _ => "Local model" };
    internal bool ProviderReady => !string.IsNullOrWhiteSpace(workspace.Settings.Model);

    internal void StopFromSurface() => chatRequest?.Cancel();

    internal void AskFrom(string text, bool speak)
    {
        if (closed || !started || chatRequest is not null) return;
        Navigation.SelectedItem = ChatItem;
        UpdateHistory(selected);
        Composer.Text = text;
        speakNextReply = speak;
        Send(SendButton, new RoutedEventArgs());
    }

    internal void NewFromSurface()
    {
        if (chatRequest is null) NewChat(this, new RoutedEventArgs());
    }

    internal void ResumeRecentFromSurface()
    {
        if (chatRequest is not null || workspace.Chats.Count == 0) return;
        UpdateHistory(workspace.Chats[0]);
        RaiseChatUpdated();
    }

    internal void DictateFromSurface() => DictateFromFloating();

    internal void OpenWorkspace(string tag)
    {
        var item = Navigation.Items.OfType<Microsoft.UI.Xaml.Controls.ListViewItem>().FirstOrDefault(entry => entry.Tag as string == tag);
        if (item is not null) Navigation.SelectedItem = item; else if (tag == "settings") OpenSettings(this, new RoutedEventArgs());
        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter && presenter.State == Microsoft.UI.Windowing.OverlappedPresenterState.Minimized)
            presenter.Restore();
        Activate();
    }
}
