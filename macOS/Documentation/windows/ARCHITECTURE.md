# Proposed Iris architecture

## Boundaries

1. **Shell** Windows XAML views, window placement, motion, accessibility, preferences and consent surfaces. macOS continues to use the existing SwiftUI and AppKit design.
2. **Conversation and agent core** Conversation events, provider streaming, knowledge selection, memory, task budgets, generation, and cancellation. Define versioned JSON contracts and fixtures first. Maintain platform implementations with shared behavioral tests until a proven high-maintenance component justifies a common library.
3. **Policy and tool gateway** Typed tool inputs, scoped authorization, independent checks on target and operation, denial and review, final verification. Provider responses, screenshots, MCP results and web content are untrusted. The shell accepts status and approval events. The model has no native handle or permission-setting access.
4. **Platform services** Narrow interfaces for capture, accessible trees, input, windows, hotkeys, voice, credential vault, scoped files, notifications and update. Adapters report supported capabilities and actionable permission failures.
5. **Persistence and release** Transactional, versioned state with reversible migrations and atomic file writes. Update bundles and signing metadata remain platform-specific.

## Data migration

Use a user-triggered, versioned export/import with a manifest and explicit choices. Candidate data includes conversations, memory, preferences, allowed generated files and connector metadata. Out of scope for migration are Keychain secrets, account sessions, microphone recordings, native bookmarks, stored action approvals, OS grants and unfinished tasks. Preserve record IDs, timestamps, encoding and provenance. Re-test Markdown, file suffixes, Unicode, schema evolution and external source references on both platforms. Stage and validate before committing data. Preserve the previous store until import is verified, and provide a discard path on failure.

Migration from Windows 1.0 starts with identifying its own data format using inert fixtures. Never replace that installation in place by default. Export nonsecret fields and reacquire credentials. Keep clipboard and importer handling local, with clear user-visible status. No macOS architecture changes are required for this prep.
