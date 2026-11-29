# Native Iris for Windows readiness

**Decision** Plan a separate, native Windows 11 edition. The isolated Windows 1.0 Electron test edition is a behavior reference and remains frozen. Its installer was built on macOS, is unsigned, and has no Windows runtime validation in this audit. The native edition has no implementation work yet.

## Stack

- **WinUI 3 and stable Windows App SDK** for the shell, animation, accessible XAML controls, native window behavior and settings. Use the stable channel and pin its current serviced patch when implementation is approved. **C# and .NET 10 LTS** for models, orchestration, HTTP, tool policy, storage and tests. Select a Windows SDK supported by the chosen App SDK. [Windows App SDK releases](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads) · [.NET lifecycle](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support)
- **Win32 and WinRT** through narrow interop adapters for capture, window ownership, UI Automation, global shortcuts and audio. Keep Direct3D buffers out of the UI layer. Prototype C++/WinRT only if measured interop or capture bottlenecks warrant it. Rust could serve a future portable hot path, with FFI and maintenance costs. No new runtime needed initially.
- **SQLite** for structured local knowledge and durable records. Keep per-platform vaults and native files. Reuse provider contracts and tests first. Prefer an existing compatible local model endpoint initially. Evaluate Windows ML or ONNX as an optional backend with CPU fallback, using only validated model formats and licenses. [Windows ML](https://learn.microsoft.com/en-us/windows/ai/new-windows-ml/overview)

WPF is a fallback if WinUI proves unsuitable for overlay/window behavior, with tradeoffs in modern visual and packaging integration. Avalonia is useful for shared markup if additional platforms become a priority, but does not eliminate Win32 integrations. Electron 1.0 is useful for migration fixtures, with renderer overhead and native bridge maintenance. A Swift port would share some models but adds Windows packaging, Swift runtime and interop burden. Keep SwiftUI on macOS.

## Plan index

- [Platform compatibility and parity](PLATFORM_COMPATIBILITY.md)
- [Architecture and data migration](ARCHITECTURE.md)
- [Native interaction, permissions and Computer Use](COMPUTER_USE.md)
- [Development, testing, distribution and milestones](IMPLEMENTATION_ROADMAP.md)

Implementation requires explicit owner approval, a supported Windows test host, and separate consent for signing or a release.
