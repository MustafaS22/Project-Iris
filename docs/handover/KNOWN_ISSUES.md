# Open issues and evidence limits

| Area | Current evidence | Next verification |
|---|---|---|
| Native Windows | Real WinUI XAML build, publish and unsigned MSIX on GitHub `windows-2025` (x64) and `windows-11-arm` (ARM64), Debug, commit b0dc70f, Nov 30 2026. Portable checks 13/13. | Launch on Windows 11 and exercise chat, restart and install. Verify ARM64 and x64 separately. Build Release. |
| Windows parity | Fixed app launch flows, OCR, text jobs, basic chat, manual memory/MCP and image generation exist in source. | Follow the parity matrix. Startup, notifications, capture privacy, speech, accessibility and file receipts need platform acceptance. |
| Windows distribution | MSIX manifest and build scripts exist. | Test clean install, signed upgrade, uninstall and update channel on both supported architectures. |
| Mac grants and updates | Historical native fixtures, signed DMG checks and appcast verification. | Test a clean profile, actual update, least required permissions and revoked grants. Test oldest supported OS. Verify notarization for a release that claims it. |
| Mac native actions | Historical Spotify and disposable real-app workflows passed in specific builds. | Re-run after input or policy changes. Negative coverage includes stale target, unexpected dialog, secure fields and partial completion. |
| Screen alignment and presentation | Fixture coverage for projection, diagrams and layout. | Test mixed-scale displays, fullscreen Spaces, screens changing during a task and gated or protected content. |
| Speech and external accounts | Offline request/stream processing and cancellation cases. | Confirm current provider response contracts, recognition environment, voice selection and quotas with approved accounts. |
| Knowledge durability | Local model and store tests. | Exercise permission revocation, corrupted data, reindex, memory provenance and folder migration. |
| Maintainer access | Public source, package manifests and configuration templates. | Owner must establish access to signing, hosting, OAuth and provider projects. No complete decision record exists for early pre-Git experiments. |

See the [Mac audit](../../macOS/Documentation/audit/MACOS_AUDIT_REPORT.md), [Mac release gates](../../macOS/Documentation/audit/RELEASE_READINESS.md) and [Windows verification](../../windows-native/docs/VERIFICATION.md).
