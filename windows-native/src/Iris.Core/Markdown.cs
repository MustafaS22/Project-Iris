using System.Text;
using System.Text.RegularExpressions;

namespace Iris.Core;

public enum MdKind { Paragraph, Heading, Bullet, Number, Code, Quote, Rule }

/// An inline run. Link is set only for http and https destinations.
public sealed record MdSpan(string Text, bool Bold = false, bool Italic = false, bool Code = false, string? Link = null);

/// One block. Level is the heading level (1 to 6) or the list nesting depth; Number is the list number.
public sealed record MdBlock(MdKind Kind, IReadOnlyList<MdSpan> Spans, int Level = 0, int Number = 0, string Language = "", string Source = "");

/// A small, bounded Markdown reader for model replies: headings, paragraphs, bullet and numbered lists, block quotes,
/// fenced code, rules and bold, italic, inline code and links. It never fails on malformed or half-streamed text:
/// an unclosed fence is a code block, an unmatched marker stays literal. Raw HTML and images are shown as text.
public static partial class Markdown
{
    public const int MaxChars = 200_000;
    public const int MaxBlocks = 2_000;

    public static IReadOnlyList<MdBlock> Parse(string text)
    {
        if (text.Length > MaxChars) text = text[..MaxChars];
        var blocks = new List<MdBlock>();
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var paragraph = new List<string>();
        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            var joined = string.Join("\n", paragraph);
            blocks.Add(new MdBlock(MdKind.Paragraph, Inline(joined), Source: joined));
            paragraph.Clear();
        }

        for (var i = 0; i < lines.Length && blocks.Count < MaxBlocks; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimStart();
            var fence = Fence().Match(trimmed);
            if (fence.Success)
            {
                FlushParagraph();
                var marker = fence.Groups[1].Value;
                var language = fence.Groups[2].Value.Trim();
                var code = new List<string>();
                i++;
                while (i < lines.Length && !(lines[i].TrimStart().StartsWith(marker, StringComparison.Ordinal) && lines[i].Trim().All(c => c == marker[0])))
                    code.Add(lines[i++]);
                var body = string.Join("\n", code);
                blocks.Add(new MdBlock(MdKind.Code, [new MdSpan(body, Code: true)], Language: language.Length > 24 ? language[..24] : language, Source: body));
                continue;
            }
            if (trimmed.Length == 0) { FlushParagraph(); continue; }
            if (Rule().IsMatch(trimmed)) { FlushParagraph(); blocks.Add(new MdBlock(MdKind.Rule, [])); continue; }
            var heading = Heading().Match(trimmed);
            if (heading.Success)
            {
                FlushParagraph();
                var content = heading.Groups[2].Value.Trim().TrimEnd('#').Trim();
                blocks.Add(new MdBlock(MdKind.Heading, Inline(content), Level: heading.Groups[1].Length, Source: content));
                continue;
            }
            if (trimmed.StartsWith('>'))
            {
                FlushParagraph();
                var quote = new List<string> { trimmed.TrimStart('>').TrimStart() };
                while (i + 1 < lines.Length && lines[i + 1].TrimStart().StartsWith('>')) quote.Add(lines[++i].TrimStart().TrimStart('>').TrimStart());
                var joined = string.Join("\n", quote);
                blocks.Add(new MdBlock(MdKind.Quote, Inline(joined), Source: joined));
                continue;
            }
            var bullet = Bullet().Match(line);
            if (bullet.Success)
            {
                FlushParagraph();
                blocks.Add(new MdBlock(MdKind.Bullet, Inline(bullet.Groups[2].Value), Level: Depth(bullet.Groups[1].Value), Source: bullet.Groups[2].Value));
                continue;
            }
            var number = Numbered().Match(line);
            if (number.Success)
            {
                FlushParagraph();
                _ = int.TryParse(number.Groups[2].Value, out var value);
                blocks.Add(new MdBlock(MdKind.Number, Inline(number.Groups[3].Value), Level: Depth(number.Groups[1].Value), Number: Math.Clamp(value, 0, 9999), Source: number.Groups[3].Value));
                continue;
            }
            paragraph.Add(line.TrimEnd());
        }
        FlushParagraph();
        return blocks;
    }

    private static int Depth(string indent) => Math.Min(4, indent.Replace("\t", "  ").Length / 2);

    /// Plain text for speech and copying: no markers, no code fences, list items as sentences.
    public static string Plain(string text)
    {
        var builder = new StringBuilder();
        foreach (var block in Parse(text))
        {
            if (builder.Length > 0) builder.Append('\n');
            switch (block.Kind)
            {
                case MdKind.Rule: break;
                case MdKind.Code: builder.Append(block.Source); break;
                case MdKind.Number: builder.Append(block.Number).Append(". ").Append(string.Concat(block.Spans.Select(span => span.Text))); break;
                case MdKind.Bullet: builder.Append(string.Concat(block.Spans.Select(span => span.Text))); break;
                default: builder.Append(string.Concat(block.Spans.Select(span => span.Text))); break;
            }
        }
        return builder.ToString().Trim();
    }

    public static IReadOnlyList<MdSpan> Inline(string text)
    {
        var spans = new List<MdSpan>();
        var buffer = new StringBuilder();
        void Flush(bool bold = false, bool italic = false)
        {
            if (buffer.Length == 0) return;
            spans.Add(new MdSpan(buffer.ToString(), bold, italic));
            buffer.Clear();
        }

        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && "\\`*_{}[]()#+-.!|>~".Contains(text[i + 1])) { buffer.Append(text[i + 1]); i += 2; continue; }
            if (c == '`')
            {
                var ticks = 1;
                while (i + ticks < text.Length && text[i + ticks] == '`') ticks++;
                var close = text.IndexOf(new string('`', ticks), i + ticks, StringComparison.Ordinal);
                if (close > i + ticks - 1 && close >= 0)
                {
                    Flush();
                    spans.Add(new MdSpan(text[(i + ticks)..close].Trim(), Code: true));
                    i = close + ticks;
                    continue;
                }
            }
            if (c == '[')
            {
                var link = LinkAt(text, i);
                if (link is { } found)
                {
                    Flush();
                    var inner = Inline(found.Label);
                    foreach (var span in inner) spans.Add(span with { Link = found.Url });
                    i = found.End;
                    continue;
                }
            }
            if ((c == '*' || c == '_') && i + 1 < text.Length)
            {
                var bold = text[i + 1] == c;
                var marker = bold ? new string(c, 2) : c.ToString();
                var start = i + marker.Length;
                if (start < text.Length && !char.IsWhiteSpace(text[start]) && (c == '*' || BoundaryBefore(text, i)))
                {
                    var close = FindClose(text, start, marker, c);
                    if (close > start)
                    {
                        Flush();
                        foreach (var span in Inline(text[start..close]))
                            spans.Add(bold ? span with { Bold = true } : span with { Italic = true });
                        i = close + marker.Length;
                        continue;
                    }
                }
            }
            buffer.Append(c);
            i++;
        }
        Flush();
        return Merge(spans);
    }

    private static bool BoundaryBefore(string text, int index) => index == 0 || !char.IsLetterOrDigit(text[index - 1]);

    private static int FindClose(string text, int from, string marker, char c)
    {
        var index = from;
        while (index < text.Length)
        {
            index = text.IndexOf(marker, index, StringComparison.Ordinal);
            if (index < 0) return -1;
            var before = text[index - 1];
            var after = index + marker.Length < text.Length ? text[index + marker.Length] : ' ';
            if (!char.IsWhiteSpace(before) && (c == '*' || !char.IsLetterOrDigit(after)) && !(marker.Length == 1 && after == c)) return index;
            index += marker.Length;
        }
        return -1;
    }

    private static (string Label, string? Url, int End)? LinkAt(string text, int start)
    {
        var close = text.IndexOf(']', start + 1);
        if (close < 0 || close + 1 >= text.Length || text[close + 1] != '(') return null;
        var end = text.IndexOf(')', close + 2);
        if (end < 0) return null;
        var label = text[(start + 1)..close];
        var target = text[(close + 2)..end].Trim();
        var space = target.IndexOf(' ');
        if (space > 0) target = target[..space];
        var url = Uri.TryCreate(target, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.UserInfo.Length == 0
            ? uri.AbsoluteUri : null;
        return label.Length == 0 ? null : (label, url, end + 1);
    }

    private static IReadOnlyList<MdSpan> Merge(List<MdSpan> spans)
    {
        var merged = new List<MdSpan>();
        foreach (var span in spans)
        {
            if (merged.Count > 0 && merged[^1] is var last && last.Bold == span.Bold && last.Italic == span.Italic && last.Code == span.Code && last.Link == span.Link && !span.Code)
                merged[^1] = last with { Text = last.Text + span.Text };
            else merged.Add(span);
        }
        return merged;
    }

    [GeneratedRegex(@"^(`{3,}|~{3,})(.*)$")] private static partial Regex Fence();
    [GeneratedRegex(@"^(?:-{3,}|\*{3,}|_{3,})\s*$")] private static partial Regex Rule();
    [GeneratedRegex(@"^(#{1,6})\s+(.*)$")] private static partial Regex Heading();
    [GeneratedRegex(@"^(\s*)[-*+]\s+(.*)$")] private static partial Regex Bullet();
    [GeneratedRegex(@"^(\s*)(\d{1,4})[.)]\s+(.*)$")] private static partial Regex Numbered();
}
