# Windows testing and acceptance

Save evidence with commit, OS build, device/VM, processor architecture, display scaling, permissions, signer and exact result. Use disposable users, documents, provider fixtures and app windows.

| Gate | Cases | Required observation |
|---|---|---|
| Build | Native Debug ARM64 and Release ARM64/x64, clean locked restore | Real XAML compilation, matching executable, hash and build logs. |
| Core/chat | Text stream, Stop, thread switch, export, restart, quota, offline and corrupt storage | Correct thread receives each response, saved records load, originals survive corruption. |
| Shell | Capsule, Ctrl+Alt+Space and collision, foreground changes, taskbar edges, fullscreen, mixed scaling and unplug | Capsule anchors correctly and does not steal focus. Overlay clears when hidden. |
| Accessibility | Narrator, high contrast, large text, reduced motion and keyboard-only | Focus order and accessible status remain usable through dialogs, panes and capsule. |
| Voice and capture | First-run allow/deny, revoke and retry, speech cancellation, target window chooser, protected content | One output stream, recoverable permission state, content captured only for chosen target. |
| Computer work | Known app launch, app switch, changed control, input during planning, cancel during review and stale target | Correct window verified and no stale input sent. Receipts record what occurred. Expand to multi-step local fixtures as implemented. |
| MCP and agents | Trusted mock endpoint, denied call, reconnect, concurrent jobs, Stop, relaunch | Only reviewed call executes, duplicate mutations do not replay, interrupted work remains paused. |
| Generation and memory | Cloudflare fixture, scoped save, failure/cancel, attachment size, memory provenance | Real file only on success, actionable errors, deleted sources no longer contribute. |
| Installation | Clean signed MSIX, Start launch, upgrade, interrupted update, uninstall under expected policy | Correct publisher/version, data behavior recorded, recovery works. Verify on ARM64 and x64. |

Use build logs and visible behavior as distinct evidence. Record p50/p95 startup, capture, first response time, idle CPU and working set after native acceptance. Compare repeat runs with the same model and hardware. [Existing checks](../../windows-native/docs/VERIFICATION.md)

## Evidence log

| Date | Commit | Host | Gate | Result |
|---|---|---|---|---|
| 2026-11-30 | b0dc70f | GitHub `windows-2025` x64 and `windows-11-arm` ARM64, .NET 10.0.404 | Build (Debug, locked restore, publish, unsigned MSIX) | Pass. 13/13 portable checks. [Run 46425922259](https://github.com/MustafaS22/Project-Iris/actions/runs/46425922259). Previous run failed with PRI277 duplicate `Assets/Iris.ico`, fixed. Not launched. |
| 2026-11-30 | b0dc70f | VMware Fusion VM on Apple Silicon Mac: Windows 11 Pro build 26100, ARM64, unpackaged ZIP (SHA-256 59067F4B…5E05 matches CI) | Launch, chat, restart, app launch | **Launch pass**: process responding, top-center capsule shown, main window and saved history loaded. **Chat pass**: "hello windows" to an inert loopback OpenAI-compatible fixture (`127.0.0.1:1234`, model `iris-fixture`) streamed "Hello from the Iris Windows fixture."; fixture logged 1 request. **Restart pass**: closed with the window button (0 Iris processes), workspace.json held prompt and reply, relaunch restored the conversation. **Computer pass**: Notepad and File Explorer each reported "Observed … in the foreground" (Explorer through the new `CabinetWClass` check). **Found**: main window at fixed 1030×730 ran past the right edge of the VM display; fixed in the next commit, not yet re-verified. **Not verified**: Ctrl+Alt+Space (macOS takes Ctrl+Option+Space for input-source switching before Fusion sees it; retest from a Windows keyboard mapping), speech, capture/OCR, MCP, images, Narrator, DPI, MSIX install, x64 runtime. |
| 2026-11-30 | 35ad11c (redesign, CI run 46438707670) | Same ARM64 VM, ZIP from CI | UI restyle visual check | **Seen**: sidebar with brand, New conversation, destinations, recent chats, Settings and summon hint; centered face; accent-tinted user bubble; eye-marked answer cards; rounded composer with provider label and send button; card-based Settings and Agents pages. **Defect found**: white focus rectangle around the black top capsule; fixed in the next commit, not re-verified. **Not verified**: blink and gaze motion (only static frames viewed), sidebar collapse, high contrast, Narrator, other DPI and display sizes. |
| 2026-11-30 | feat floating companion (CI run 46441984043) | GitHub windows-2025 x64, windows-11-arm ARM64 | Build only | Pass (compile and package). **Not run**: the VM check needed full-screen approval that was not given. Open cases: no-focus-steal, drag clamp at edges and across monitors, hover dock show/hide and bottom-edge flip, typing panel placement, roaming rules, Ctrl+Alt+F/T, speech reply, Reduce Motion, 125-200% DPI, Narrator. |
