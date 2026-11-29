# Remaining macOS verification

| Needs verification | Acceptance condition |
|---|---|
| First launch and upgrades | Real clean macOS 15 and current Apple Silicon accounts install a notarized candidate, grant permissions incrementally, and update from the existing release while keeping usable data and clearly recovering any permission that Apple resets. |
| Computer Use | In disposable Finder, TextEdit, Notes and Safari fixtures, exercise focus, menu, click, type, shortcut, drag, scroll, target movement, user interruption and app closure. Spotify playback and permission-panel behavior need their own manual runs. No requests against private accounts were made in this audit. |
| Screen and notch | Test notched and notchless Macs, mixed-scale displays, fullscreen Spaces, display disconnect and sleep. Verify exterior glow and cursor timing live. Synthetic snapshots do not establish real capture alignment. |
| Voice and connectors | Record with authorized microphone on both recognition paths, cancel during permission/start/transcription, switch provider/language, and exercise output interruption. Verify actual Google/Apple connector grants and revocation with safe account fixtures. |
| Failures and durability | Controlled 401/429/5xx, interrupted streams, stale grants, disk full, malformed SQLite/JSON, memory pressure, network loss and long-running jobs. Verify bounded retries, actionable errors and no silent overwrites. |
| UX | Manual VoiceOver, keyboard-only navigation, increased contrast/text size, Reduce Motion, minimum window width, supported locales and light appearance. Native snapshots cover a subset. |
| Security | Complete dependency advisory coverage, distribution secret audit, folder-boundary race tests, review coverage, server redirect policy, log redaction, and isolated backup/restore tests. Confirm current deployment credentials and privacy disclosures separately. |

Data is largely local JSON and SQLite. Keychain protects provider tokens, while normal user-account access and filesystem permissions protect local chat and memory. Safeguards do not imply application-level encryption at rest. AX and optional screenshots can be sent to the configured model during authorized tasks.
