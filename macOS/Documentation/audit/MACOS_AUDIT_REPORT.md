# Iris macOS production audit

**Baseline** Iris 2.1.12 (247), arm64, macOS 15 minimum target. Audit changes remain in the working copy. Rating: development signed and suitable for controlled testing, with commercial release gates open.

## Architecture and reviewed surfaces

| Area | Owning paths and data flow | Audit result |
|---|---|---|
| Application lifecycle | `Project_IRISApp.swift` owns AppKit panels, status item, screen/Space observers and shutdown. `IrisOrchestrator.swift` binds the workspace, notch, floating, focus and background state. | Native window behavior and cleanup have explicit paths. Test hot-plug, fullscreen Spaces, wake, and migration at the oldest supported OS. |
| Visuals and accessibility | `IrisViews`, `NotchAppearance`, `IrisAvatar`, `AvatarMotion`, `IrisDesign`, `AssistantWorkspace`, `WelcomeGuideView` and settings views. | Notch shape clips Computer Use glow to the exterior and zeroes idle/terminal opacity. SwiftUI motion settings and AX labels exist. Iris explicitly sets dark appearance on some surfaces. Full light-mode parity, VoiceOver order and keyboard traversal remain manual checks. |
| Chat and creation | `ProviderReadiness` checks readiness → `ModelService` or `CloudModelService` → `ProviderStream` → `IrisOrchestrator` → response/file card. `ImageGenerationService` has separate provider selection, format validation and Keychain. | Model/action cancellation and file outputs exercised via offline chat fixture. Live provider matrix, throttling and production image billing remain untested in this audit. |
| Agents and memory | `AgentPolicy`, `IrisAgentStore`, `IrisAgents` coordinate bounded work and generation tokens. `KnowledgeStore`, `AssistantMemory`, `IrisKnowledgeMemory` index app/imported data and choose context. | Agent corner scheduling fixed. Interrupted jobs restore without auto-running. Malformed primary state disables saves and preserves the original. Retention and privacy sweep remains a release gate. |
| Computer Use and drafting | `ComputerUseSession` coordinates `NativeComputerUse`, `ComputerUsePolicy`, `IrisComputerCursor`, review UI and permission panel. `InlineDraftController` tracks focused-field identity. | Native and external actions use a policy boundary, excluded apps, interruption checks and task deadlines. Exact observed text is required for a completion claim, but matching text alone cannot prove intent. Real-app workflows and screen accuracy remain open. |
| MCP and browser | `IrisMCP` manages local processes or HTTP connections, bounded health/output, Keychain bearer tokens, and shutdown. `BrowserPolicy` and `AssistantActions` validate supported actions and previously granted folder roots. | External tools retain review. Local MCP processes run with the user's privileges. Treat tool metadata, observations and pages as untrusted data, and verify that policy decisions ignore their instructions. |
| Voice and connectors | `ContextAndVoice`, `VoiceCaptureSession`, `StreamingSpeechPlayer` manage microphone, transcript and playback. `AccountService`, `GoogleConfiguration`, `KnowledgeConnections` handle login and imports. | Stale recognition callbacks fixed. Capture and provider integration require a consented microphone test. Apple connector behavior depends on OS and app permissions. |
| Distribution | `Configuration`, Xcode settings, Sparkle appcast, signed DMG and source snapshot release workflow. | Development signature and existing DMG integrity checked. Developer ID, notarization, clean user install and upgrade tests remain gates. |

## Prioritized findings

| Priority | Finding | Status |
|---|---|---|
| P0 | Gatekeeper-ready direct distribution needs Developer ID Application signing, Apple notarization and a fresh-user installation test. | External credential and QA gate. |
| P1 | Computer Use completion uses text evidence, which can match incidental text. Audit cannot guarantee every completion claim is correct. | Documented. Require app-specific postconditions and native workflow runs before promising reliability. |
| P1 | Current app uses unsandboxed direct distribution. User-granted paths and in-app policy are important, but local MCP scripts and Terminal recipes retain user-level access. | Documented trust boundary. Add a threat-model review and containment/race tests. |
| P1 | Installed package contains an OAuth **installed-client** configuration with a client_secret field. Native-client values must be treated as public identifiers, and sensitive tokens belong in Keychain. | Verified field presence only. Confirm registration type and scopes with owner. Never package a confidential web-client secret. |
| P1 | Explicit `@agent @website` went through ordinary creation and skipped the requested agent. | Reproduced in the offline app fixture and fixed. The agent now hands back the generated HTML file. |
| P1 | VoiceBox startup error or a late audio callback can affect a newer voice attempt. | Fixed by matching the active generation before handling either. |
| P2 | Agent corner ran a repeating 80 ms timer even with zero active agents. | Fixed by starting it when the first agent becomes active and invalidating it when the last becomes inactive. |
| P2 | Swift 6 migration debt, deprecated Keychain flags and incomplete crash/support diagnostics. | Existing warnings recorded. Do not move compiler language mode without regression coverage. |

See [fixes](FIXES_AND_IMPROVEMENTS.md), [test results](TEST_RESULTS.md), [limitations](KNOWN_LIMITATIONS.md) and [release gates](RELEASE_READINESS.md).
