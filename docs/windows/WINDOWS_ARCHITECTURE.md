# Native Windows architecture

```mermaid
flowchart TD
    L[App.xaml.cs] --> W[MainWindow and desktop presence]
    W --> C[Iris.Core chat, SSE, memory, persistence]
    W --> D[Windows desktop, capture and speech adapters]
    W --> V[Windows user vault]
    W --> M[MCP and image views]
    M --> C
```

**Application.** App.xaml.cs launches MainWindow. MainWindow.xaml.cs owns navigation for chat, agents, memory, computer, images, MCP and settings. DesktopPresence.cs owns the overlay and shortcut. DesktopTools.cs launches a short known app list and checks foreground process. WindowCapture.cs uses the picker and a single capture frame. NativeSpeech.cs wraps OS dictation and TTS. GenerationAndConnections.cs hosts the image and manual MCP workflows. [Windows UI source](../../windows-native/src/Iris.Windows/)

**Portable layer.** ChatClient.cs supports OpenAI-compatible and Gemini text streams. SseEvents.cs bounds stream processing. Workspace.cs handles bounded JSON, terminal agent state, memory selection and atomic replacement. CloudflareImageClient.cs and McpClient.cs own network envelopes. Keep OS libraries in Iris.Windows and drive portable behavior with fake transports. [Core source](../../windows-native/src/Iris.Core/)

**Storage.** LocalAppData/AriZe/Iris is scoped to the Windows user. UserVault.cs protects credentials with current-user DPAPI. Workspace JSON contains conversations and memories. A corrupted workspace is retained. Running agents become interrupted on restore. Cross-platform import and sync need a deliberate schema and migration decision.

**Incremental evolution.** As native workflows grow, isolate host adapters by capability. Give each request a cancellation token, observed target identity and evidence-bearing outcome. Share state across capsule and desktop. Keep the UI thread free of observation and blocking network I/O. The first migration should establish fixtures and policy behavior before moving existing code. No broad Mac refactor is required for the Windows architecture.
