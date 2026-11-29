# macOS audit verification

Apple Silicon host, Xcode 27.2. Local evidence directory: `/tmp/iris-production-audit`. Validation launchers use synthetic data and a loopback model where required.

| Check | Result and evidence |
|---|---|
| Clean baseline Release build and Xcode analyze | Passed with project warnings. `build.log`. |
| Core unit and integration suite | 341 passed, zero failures. `tests.log`. Includes cancellation, agent limits, accessibility action policy, provider streams, migrations, drafting, notch sizing and rendering models. No CoreTests source changed. |
| Candidate Debug, Release and Xcode analyze | Passed. `debug-final.log` and `release-final.log`. |
| Agent delegation regression | Before: failed with “Chat did not hand off work to an agent”. After: passed with explicit delegated HTML output. New fixture asserts idle, active and idle-again polling states. `agent-before.log`, `agent-after.log`. |
| Offline chat and creation | Passed HTML/PDF save, Library persistence, flashcards, blocked disabled source, direct image start and cancel. Eight native snapshots generated. No paid image request needed. |
| Native snapshots and fixture checks | Notch, cursor, onboarding, support layouts, drafting and memory fixtures passed. Reference validation passed for 16 bundled figures and four rendered reference canvases. Visually inspected the expanded-notch image and its exterior glow. |
| Native MCP stdio | Passed initialization, discovery of 22 tools, and a read-only display metadata call against the built executable. |
| Permission diagnostic repeated launch | Three CLI invocations terminated. Result was Accessibility false and sandbox false. Host emitted a sandbox-extension diagnostic on these invocations. This was a diagnostic launch, not a full normal-launch soak. |
| Signed baseline artifacts | Installed app passed `codesign --verify --deep --strict`. Existing DMG passed checksum and public-key signature validation. Live appcast version, build, byte count and signature matched. No update was installed. |
| Working copy checkpoint | Four Swift files copied before edits. Staged name/status digest remained identical across the audit. No commit, publish, install, or Windows build. |

## Remaining gates

Full live UI and OS permissions, provider credentials, network failure injection, display hardware, performance profiling and fresh install/update testing require the separate runs in [Known limitations](KNOWN_LIMITATIONS.md). Existing compiler warnings include Swift concurrency, deprecated Keychain flags and async file enumeration. No clean-room penetration test or exhaustive CVE pass was performed.
