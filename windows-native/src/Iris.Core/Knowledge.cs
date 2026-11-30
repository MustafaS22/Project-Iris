using System.Text.Json;
using System.Text.RegularExpressions;

namespace Iris.Core;

public enum KnowledgeKind { Note, File }

/// A saved note or imported text file. Share controls whether Iris may include it in model requests;
/// the owner can turn it off without deleting it (Mac: per-item AI-sharing status).
public sealed record KnowledgeItem(Guid Id, string Title, KnowledgeKind Kind, string Text, DateTimeOffset Added, bool Share = true);

public sealed record KnowledgeLibrary(List<KnowledgeItem> Items)
{
    public static KnowledgeLibrary Empty() => new([]);
}

/// Per-user library, stored apart from chat state so large imports never put conversations at risk
/// (docs/windows/WINDOWS_ARCHITECTURE.md: plan per-domain stores before porting knowledge).
public sealed class KnowledgeStore(string path)
{
    public const int MaxItems = 300;
    public const int MaxItemChars = 200_000;
    public const int MaxTotalChars = 8_000_000;
    private const long MaxBytes = 40 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = false };

    public async Task<KnowledgeLibrary> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path)) return KnowledgeLibrary.Empty();
        await using var input = File.OpenRead(path);
        if (input.Length > MaxBytes) throw new InvalidDataException("The Iris knowledge library is too large to open.");
        var library = await JsonSerializer.DeserializeAsync<KnowledgeLibrary>(input, Json, cancellationToken)
            ?? throw new InvalidDataException("The Iris knowledge library is empty.");
        if (library.Items is null || library.Items.Any(item => item is null || item.Title is null || item.Text is null ||
                !Enum.IsDefined(item.Kind) || item.Id == Guid.Empty))
            throw new InvalidDataException("The Iris knowledge library is missing data.");
        return library;
    }

    public async Task SaveAsync(KnowledgeLibrary library, CancellationToken cancellationToken = default)
    {
        Validate(library);
        var payload = JsonSerializer.SerializeToUtf8Bytes(library, Json);
        if (payload.Length > MaxBytes) throw new InvalidDataException("The knowledge library is too large. Remove older items.");
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var pending = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await output.WriteAsync(payload, cancellationToken);
                output.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(pending, path, overwrite: true);
        }
        finally { if (File.Exists(pending)) File.Delete(pending); }
    }

    public static void Validate(KnowledgeLibrary library)
    {
        if (library.Items.Count > MaxItems) throw new InvalidDataException($"The library holds at most {MaxItems} items.");
        long total = 0;
        foreach (var item in library.Items)
        {
            if (item.Text.Length > MaxItemChars) throw new InvalidDataException("An item exceeds 200,000 characters.");
            total += item.Text.Length;
        }
        if (total > MaxTotalChars) throw new InvalidDataException("The library exceeds its text limit. Remove older items.");
    }
}

public static partial class Knowledge
{
    /// Normalizes imported text: strips NULs and BOM, collapses CRLF, bounds length with a visible marker.
    public static string Clean(string text)
    {
        text = text.Replace("\0", "").Replace("﻿", "").Replace("\r\n", "\n").Replace('\r', '\n');
        return text.Length <= KnowledgeStore.MaxItemChars ? text : text[..KnowledgeStore.MaxItemChars] + "\n\n[Truncated by Iris]";
    }

    public static string TitleFor(string text, string fallback)
    {
        var line = text.Split('\n').Select(value => value.Trim().TrimStart('#', ' ')).FirstOrDefault(value => value.Length > 0);
        if (string.IsNullOrEmpty(line)) return fallback;
        return line.Length > 60 ? line[..60] + "…" : line;
    }

    /// Case-insensitive match over title and text.
    public static IEnumerable<KnowledgeItem> Search(IEnumerable<KnowledgeItem> items, string query, KnowledgeKind? kind = null)
    {
        var terms = Words(query);
        return items.Where(item => (kind is null || item.Kind == kind) &&
            (terms.Count == 0 || terms.All(term => item.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Text.Contains(term, StringComparison.OrdinalIgnoreCase))));
    }

    /// Grounding for a chat turn: only items with sharing on, ranked by overlap with the prompt, at most three,
    /// each as a bounded excerpt around the best match. The result is untrusted reference data.
    public static string Relevant(string prompt, IReadOnlyList<KnowledgeItem> items)
    {
        var terms = Words(prompt);
        if (terms.Count == 0) return "";
        var ranked = items.Where(item => item.Share)
            .Select(item =>
            {
                var haystack = (item.Title + "\n" + item.Text).ToLowerInvariant();
                var matched = terms.Count(haystack.Contains);
                return (Item: item, Score: matched * 2 + (terms.Any(term => item.Title.Contains(term, StringComparison.OrdinalIgnoreCase)) ? 1 : 0));
            })
            .Where(entry => entry.Score > 0)
            .OrderByDescending(entry => entry.Score).ThenByDescending(entry => entry.Item.Added)
            .Take(3).ToList();
        return string.Join("\n\n", ranked.Select(entry => $"Knowledge item \"{entry.Item.Title}\":\n{Excerpt(entry.Item.Text, terms)}"));
    }

    private static string Excerpt(string text, HashSet<string> terms)
    {
        const int Limit = 900;
        if (text.Length <= Limit) return text;
        var lower = text.ToLowerInvariant();
        var best = terms.Select(term => lower.IndexOf(term, StringComparison.Ordinal)).Where(index => index >= 0).DefaultIfEmpty(0).Min();
        var start = Math.Max(0, best - 150);
        return (start > 0 ? "…" : "") + text.Substring(start, Math.Min(Limit, text.Length - start)) + (start + Limit < text.Length ? "…" : "");
    }

    private static HashSet<string> Words(string value) => Word().Matches(value.ToLowerInvariant()).Select(match => match.Value).ToHashSet();

    [GeneratedRegex(@"[\p{L}\p{N}]{3,}")]
    private static partial Regex Word();
}
