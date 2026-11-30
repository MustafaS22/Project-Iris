using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;

namespace Iris.Windows;

internal static class DesktopTools
{
    // WindowClass is required where the process also owns shell surfaces: explorer.exe hosts the
    // taskbar (Shell_TrayWnd) and desktop (Progman/WorkerW), so a process-name match alone would
    // report a File Explorer window that never opened.
    private static readonly IReadOnlyDictionary<string, (string Launch, string Process, string? WindowClass)> Apps =
        new Dictionary<string, (string, string, string?)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Notepad"] = ("notepad.exe", "notepad", null),
            ["File Explorer"] = ("explorer.exe", "explorer", "CabinetWClass"),
            ["Microsoft Edge"] = ("microsoft-edge:", "msedge", null),
            ["Windows Settings"] = ("ms-settings:", "SystemSettings", null)
        };

    public static string[] Names => Apps.Keys.ToArray();

    public static async Task<bool> OpenAndObserveAsync(string selection, CancellationToken token)
    {
        if (!Apps.TryGetValue(selection, out var app)) throw new ArgumentException("Choose an Iris-supported application.");
        // A window that was already in front before the launch is not evidence of this launch.
        var previous = GetForegroundWindow();
        using var launched = Process.Start(new ProcessStartInfo(app.Launch) { UseShellExecute = true });
        for (var attempt = 0; attempt < 32; attempt++)
        {
            token.ThrowIfCancellationRequested();
            if (ForegroundWindowMatches(app.Process, app.WindowClass, previous)) return true;
            await Task.Delay(250, token);
        }
        return false;
    }

    private static bool ForegroundWindowMatches(string processName, string? windowClass, nint previous)
    {
        var window = GetForegroundWindow();
        if (window == 0 || window == previous) return false;
        if (windowClass is not null)
        {
            var name = new char[256];
            var length = GetClassName(window, name, name.Length);
            if (length <= 0 || !new string(name, 0, length).Equals(windowClass, StringComparison.Ordinal)) return false;
        }
        _ = GetWindowThreadProcessId(window, out var id);
        if (id == 0) return false;
        try
        {
            using var process = Process.GetProcessById((int)id);
            return string.Equals(process.ProcessName, processName, StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    public static async Task<string> ReadScreenshotAsync(StorageFile file)
    {
        if ((await file.GetBasicPropertiesAsync()).Size > 20 * 1024 * 1024)
            throw new InvalidDataException("Choose an image smaller than 20 MiB.");
        using var stream = await file.OpenReadAsync();
        return await ReadScreenshotAsync(await BitmapDecoder.CreateAsync(stream));
    }

    internal static async Task<string> ReadScreenshotAsync(BitmapDecoder decoder)
    {
        var edge = Math.Min(OcrEngine.MaxImageDimension, 2800);
        var ratio = Math.Min(1.0, (double)edge / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = Math.Max(1u, (uint)(decoder.PixelWidth * ratio)),
            ScaledHeight = Math.Max(1u, (uint)(decoder.PixelHeight * ratio))
        };
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore,
            transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);
        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
            ?? throw new InvalidOperationException("Install an OCR-compatible Windows language pack.");
        var result = await engine.RecognizeAsync(bitmap);
        return result.Text.Length <= 20_000 ? result.Text : result.Text[..20_000];
    }

    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, char[] className, int maxCount);
}
