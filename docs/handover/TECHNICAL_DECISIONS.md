# Decisions to carry forward

| Choice | Rationale, consequence and source |
|---|---|
| Native Mac shell and separate Windows shell | Mac behaviors depend on AppKit, SwiftUI, Accessibility, capture and Spaces. WinUI solves Windows shell and install integration. Share protocol fixtures and policy intent. Production cross-language shared code remains a future decision. [Architecture](ARCHITECTURE.md) |
| Conversation-first creation | Iteration 2.0 moved entry points to chat while keeping Library durable. Preserve legacy artifacts across navigation and state migrations. [2.0 design](../../macOS/Documentation/Iris-2.0.md) |
| Observe, act and verify under single ownership | Snapshot evidence and target identity, select a step, enforce policy, then re-observe. This addresses past false completion and stale foreground problems. [Computer Use](COMPUTER_USE.md) |
| Native controls and direct-download identity | Mac direct distribution uses OS privacy grants plus app policy. Changing signing or adding a broad entitlement changes the acceptance matrix and merits a recorded rationale. [Security](SECURITY_AND_PRIVACY.md) |
| Independent cancellation domains | Chat, microphone, synthesis, background jobs and computer actions can end independently. Identify every completion with its run before applying state. Interrupted jobs restore as history. [Agents](AI_AND_AGENT_SYSTEMS.md) |
| Source snapshot and separate publication | Release tooling synchronizes sanitized source to public Git. Website, private deploy configuration and signed artifacts have independent ownership. Preserve commit/tag and artifact hashes for support. [Build](BUILD_AND_DEVELOPMENT.md) |
| Explicit parity milestones | Windows 1.0 stays frozen, then native 2.0 grows by tested vertical slices. Verify WinUI, OS policies and installers on maintained Windows hosts before claiming support. [Roadmap](../windows/IMPLEMENTATION_ROADMAP.md) |
