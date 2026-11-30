using Iris.Core;
using Microsoft.UI;
using FontWeights = Microsoft.UI.Text.FontWeights;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

namespace Iris.Windows;

/// Draws Iris.Core.Markdown blocks as native, selectable WinUI text. Replies stream into it and re-render as text
/// arrives. Links open only after a click and only for http and https. Code blocks have a Copy button.
internal static class MarkdownView
{
    private static readonly FontFamily Mono = new("Cascadia Mono,Consolas");
    private static readonly FontFamily Icons = new("Segoe Fluent Icons,Segoe MDL2 Assets");

    public static StackPanel Create() => new() { Spacing = 10 };

    public static void Render(StackPanel host, string text, Brush foreground, Brush muted, Brush accent, double size, Action<string>? copied = null)
    {
        host.Children.Clear();
        foreach (var block in Markdown.Parse(text)) host.Children.Add(Draw(block, foreground, muted, accent, size, copied));
        if (host.Children.Count == 0) host.Children.Add(new TextBlock { Text = "", FontSize = size });
    }

    private static UIElement Draw(MdBlock block, Brush foreground, Brush muted, Brush accent, double size, Action<string>? copied)
    {
        switch (block.Kind)
        {
            case MdKind.Heading:
            {
                var scale = block.Level switch { 1 => 1.55, 2 => 1.35, 3 => 1.18, _ => 1.05 };
                var heading = Text(block.Spans, foreground, accent, size * scale, FontWeights.Bold);
                heading.Margin = new Thickness(0, block.Level <= 2 ? 6 : 2, 0, 0);
                return heading;
            }
            case MdKind.Bullet:
            case MdKind.Number:
            {
                var marker = new TextBlock
                {
                    Text = block.Kind == MdKind.Number ? block.Number + "." : block.Level % 2 == 0 ? "•" : "◦",
                    FontSize = size, Foreground = block.Kind == MdKind.Number ? muted : accent, VerticalAlignment = VerticalAlignment.Top, MinWidth = 22, TextAlignment = TextAlignment.Right
                };
                var row = new Grid { ColumnSpacing = 10, Margin = new Thickness(6 + block.Level * 22, 0, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var body = Text(block.Spans, foreground, accent, size, FontWeights.Normal);
                Grid.SetColumn(body, 1);
                row.Children.Add(marker);
                row.Children.Add(body);
                return row;
            }
            case MdKind.Quote:
            {
                var body = Text(block.Spans, muted, accent, size, FontWeights.Normal);
                return new Border { BorderBrush = accent, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(14, 2, 0, 2), Margin = new Thickness(4, 0, 0, 0), Child = body };
            }
            case MdKind.Rule:
                return new Border { Height = 1, Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 58, 58, 58)), Margin = new Thickness(0, 6, 0, 6) };
            case MdKind.Code:
                return CodeBlock(block, foreground, muted, copied);
            default:
                return Text(block.Spans, foreground, accent, size, FontWeights.Normal);
        }
    }

    private static TextBlock Text(IReadOnlyList<MdSpan> spans, Brush foreground, Brush accent, double size, global::Windows.UI.Text.FontWeight weight)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontSize = size, LineHeight = size * 1.5, Foreground = foreground, FontWeight = weight };
        foreach (var span in spans)
        {
            Inline run = new Run { Text = span.Text };
            if (span.Code)
            {
                var code = new Run { Text = " " + span.Text + " ", FontFamily = Mono, FontSize = size * .92, Foreground = foreground };
                var chip = new Span();
                chip.Inlines.Add(code);
                run = chip;
            }
            if (span.Bold) run = Style(run, bold: true);
            if (span.Italic) run = Style(run, italic: true);
            if (span.Link is { } url)
            {
                var link = new Hyperlink { NavigateUri = new Uri(url) };
                ToolTipService.SetToolTip(link, url);
                link.Inlines.Add(run);
                run = link;
            }
            block.Inlines.Add(run);
        }
        return block;
    }

    private static Inline Style(Inline inner, bool bold = false, bool italic = false)
    {
        if (inner is Run run)
        {
            if (bold) run.FontWeight = FontWeights.Bold;
            if (italic) run.FontStyle = global::Windows.UI.Text.FontStyle.Italic;
            return run;
        }
        var wrap = new Span();
        if (bold) wrap.FontWeight = FontWeights.Bold;
        if (italic) wrap.FontStyle = global::Windows.UI.Text.FontStyle.Italic;
        wrap.Inlines.Add(inner);
        return wrap;
    }

    private static UIElement CodeBlock(MdBlock block, Brush foreground, Brush muted, Action<string>? copied)
    {
        var code = new TextBlock { Text = block.Source, FontFamily = Mono, FontSize = 13, Foreground = foreground, IsTextSelectionEnabled = true, TextWrapping = TextWrapping.NoWrap };
        var scroll = new ScrollViewer { Content = code, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollMode = ScrollMode.Auto, Padding = new Thickness(0, 0, 0, 8) };
        var copy = new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 6,
                Children = { new FontIcon { Glyph = "", FontSize = 12, FontFamily = Icons, Foreground = muted }, new TextBlock { Text = "Copy", FontSize = 12, Foreground = muted } }
            },
            Background = new SolidColorBrush(Colors.Transparent), BorderThickness = new Thickness(0), Padding = new Thickness(6, 2, 6, 2), HorizontalAlignment = HorizontalAlignment.Right
        };
        AutomationProperties.SetName(copy, "Copy code");
        copy.Click += (_, _) =>
        {
            var package = new global::Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(block.Source);
            global::Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            copied?.Invoke("Code copied");
        };
        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        header.Children.Add(new TextBlock { Text = block.Language.Length > 0 ? block.Language : "code", FontSize = 12, Foreground = muted, VerticalAlignment = VerticalAlignment.Center });
        header.Children.Add(copy);
        return new Border
        {
            Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 16, 16, 16)), BorderBrush = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 46, 46, 46)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 8, 14, 4),
            Child = new StackPanel { Children = { header, scroll } }
        };
    }
}
