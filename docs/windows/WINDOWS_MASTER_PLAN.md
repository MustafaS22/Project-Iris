# Windows master plan

Deliver the full Iris experience on maintained Windows 11 x64 and ARM64 systems. Use the current Mac interaction as the reference and the existing WinUI 2.0.0-rc.1 tree as the starting point. Preserve the legacy Electron 1.0 source and public download.

## First executable milestone

On Windows 11, clone the app repo locally, verify the SDK, and run the portable harness and Debug build. Launch the extracted ZIP. Exercise chat with a fixture, restore history after restart, then try Ctrl+Alt+Space, Notepad launch, selected-window OCR and speech. Record OS, architecture, commit, compiler, check and result. If a build fails, preserve the first compiler error or missing Windows SDK component. Verify x64 separately from the ARM64 VM.

## Parity and publication

1. Complete reliable chat, attachments, cancellation, local persistence and accessibility.
2. Make the top-edge capsule and floating assistant feel like Iris. Add speech and onboarding vertical slices.
3. Add consented screen assistance, drafting, observed native actions and MCP. Test stale target, input interruptions and denied permissions before widening app coverage.
4. Finish connectors, study, memory, agent and file workflows. Mark OS-exclusive behaviors and ship equivalents where feasible.
5. Sign and test installation, upgrade, recovery and uninstall. Publish after runtime evidence and owner authorization.

[Roadmap](IMPLEMENTATION_ROADMAP.md) · [Source architecture](WINDOWS_ARCHITECTURE.md) · [Parity matrix](FEATURE_PARITY_MATRIX.md) · [Test plan](WINDOWS_TESTING_PLAN.md)
