using Iris.Core;
using Microsoft.UI.Xaml;

namespace Iris.Windows;

// Surface for the guided setup window: the few actions it may perform on the live workspace.
public sealed partial class MainWindow
{
    private OnboardingWindow? onboarding;

    internal event Action? NotchToggled;
    internal event Action? FloatingToggled;

    internal Settings CurrentSettings => workspace.Settings;
    internal bool NotchOpen => presence.NotchOpen;
    internal bool FloatingVisible => floating.Visible;

    internal void ShowOnboarding(int step)
    {
        if (closed) return;
        if (onboarding is not null) { onboarding.Activate(); return; }
        onboarding = new OnboardingWindow(this, step);
        onboarding.Closed += (_, _) => onboarding = null;
        onboarding.Activate();
    }

    private void ReplayOnboarding(object sender, RoutedEventArgs args) => ShowOnboarding(0);

    internal void OpenNotchFromOnboarding() => presence.OpenNotch();
    internal void ShowFloatingFromOnboarding() => SetFloating(true, persist: true);

    /// Applies provider choices from setup. Returns an error message, or null when saved.
    internal async Task<string?> ApplyProviderAsync(ProviderKind provider, string endpoint, string model, string key)
    {
        if (!savingAllowed) return "Settings are not saved while the workspace needs recovery.";
        try
        {
            var candidate = workspace.Settings with { Provider = provider, Endpoint = endpoint.Trim(), Model = model.Trim() };
            if (!string.IsNullOrEmpty(candidate.Model)) _ = ChatClient.Endpoint(candidate);
            if (!string.IsNullOrWhiteSpace(key)) vault.Save(provider, key.Trim());
            workspace = workspace with { Settings = candidate };
            PopulateSettings();
            await SaveAsync();
            return null;
        }
        catch (Exception error) { return Present(error); }
    }

    internal async Task ApplyAccentAsync(string accent)
    {
        if (!savingAllowed || closed) return;
        workspace = workspace with { Settings = workspace.Settings with { Accent = accent } };
        PopulateSettings();
        await SaveAsync();
    }

    internal async Task AddMemoriesAsync(IEnumerable<string> texts)
    {
        if (!savingAllowed || closed) return;
        foreach (var text in texts.Select(value => value.Trim()).Where(value => value.Length is > 0 and <= 500))
        {
            if (workspace.Memories.Count >= 250) break;
            workspace.Memories.Insert(0, new(Guid.NewGuid(), text));
        }
        RenderMemories();
        await SaveAsync();
    }

    internal async Task CompleteOnboardingAsync()
    {
        if (!savingAllowed || closed) return;
        workspace = workspace with { Settings = workspace.Settings with { Onboarded = true } };
        await SaveAsync();
    }
}
