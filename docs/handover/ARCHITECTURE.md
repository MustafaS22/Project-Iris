# Architecture and state flow

```mermaid
flowchart TD
    Entry[Project_IRISApp / IrisAppDelegate] --> Panels[AppKit panels, windows and status item]
    Panels --> Orchestrator[IrisOrchestrator on main actor]
    Orchestrator --> Chat[Source selection and conversation state]
    Chat --> Model[ModelService or CloudModelService]
    Model --> Stream[ProviderStream]
    Stream --> UI[Response renderer and optional speech]
    Orchestrator --> Agent[IrisAgentStore]
    Agent --> Computer[ComputerUseSession]
    Orchestrator --> Computer
    Computer --> Native[NativeComputerUse]
    Computer --> MCP[IrisMCPManager]
    Orchestrator --> Local[Knowledge, memory, conversation and file stores]
```

**Launch.** In [Project_IRISApp.swift](../../macOS/Project%20IRIS/Project_IRISApp.swift), SwiftUI exposes a Settings scene and delegates lifecycle to IrisAppDelegate. Its lazy orchestrator restores legacy preferences. App launch branches for the stdio MCP service, diagnostics and Debug fixtures before normal storage preparation. AppKit owns window activation, notch positioning, status item, key registration, display/Space changes and shutdown. Keep foreground policy here when adjusting Dock visibility.

**State and events.** IrisOrchestrator connects services to published state for multiple SwiftUI surfaces; it also saves application state. Panels are views onto the same session. A fresh state object per window can duplicate playback or lose cancellation. Global input, screen changes, Combine subscriptions, async streams and timers have separate lifetimes. Agent corner polling stops when no jobs remain. Cancel stale work at the producer and ignore late responses belonging to earlier runs.

**Requests.** Composer input → mentions and attachment handling → source/permission checks → model or deterministic creation, agent or computer route → streaming response or action receipt → originating conversation and optional Library entry. Screen or connector material is context, never a new user instruction. Streaming speech follows prepared chunks. Starting a new run must retire old callbacks.

**Storage.** IrisLocalStorage chooses the current Application Support/Project IRIS or an existing legacy container containing state.json. Preferences merge with newer values winning. Knowledge/index data and generated documents have separate lifetimes from chat, agent state and computer task receipts. Read KnowledgeStore, KnowledgeMemory and IrisStorageAccess before changing retention. The Keychain holds credentials. Local JSON/SQLite and saved output files are ordinary filesystem data.

**Process and trust boundaries.** URLSession connects to configured local/cloud models and public service endpoints. Browser OAuth returns to a loopback callback. External MCP can create child processes with pipes or connect over HTTP. The same app executable can serve native MCP over stdio. Accessibility, ScreenCaptureKit, OS audio and file bookmarks are distinct OS-facing adapters. Bounded inputs, cancellation, stage errors and re-observation are part of the interfaces.

**Other targets.** iPhone has separate state, Keychain and WidgetKit/App Intents entry points. Native Windows splits portable .NET provider/storage clients from WinUI code and Win32 or WinRT interop. The frozen Electron edition has a renderer, main process and a PowerShell bridge. No shared cross-device state or cross-language binary core is established. [Windows architecture](../windows/WINDOWS_ARCHITECTURE.md)
