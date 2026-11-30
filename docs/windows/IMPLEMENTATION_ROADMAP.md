# Implementation sequence

| Phase | Build on | Finish when |
|---|---|---|
| 0. Runnable baseline | Existing native candidate and portable harness | A real Windows build starts successfully. Publish exact reproducer and known gaps for both architectures. |
| 1. Daily use | Core provider codec, workspace store, MainWindow | Cancellable chat, attachments, history, settings, credential errors and keyboard use work together. |
| 2. Recognizable companion | DesktopPresence, NativeSpeech and Mac motion spec | Capsule/desktop/floating share state, voice output is serialized, onboarding teaches the real shortcut and focus behavior. |
| 3. Screen and drafting | Selected-window capture and OCR | Vision input and drafting use scoped target data. Test blank field, stale field, protected screen and user cancellation. |
| 4. Native task execution | DesktopTools, manual MCP, portable tests | Scoped native observation and actions verify outcomes through disposable apps. Add model routing and MCP trust gates once adapters prove their contracts. |
| 5. Productivity and study | Current tracking and memory services | Specialists, library, connectors, diagrams, notebooks and file generation have a tested primary path, with OS differences listed. |
| 6. Distribution | Existing ZIP/MSIX tooling | Signed install, Start registration, upgrade, recovery and uninstall verified per architecture. Use authorized publication with release notes and artifact hashes. |

Use the [parity matrix](FEATURE_PARITY_MATRIX.md) to sequence work within a phase. Keep a fixture and acceptance record for each feature. Place shared test cases next to the two implementations they constrain. Push release source only with its tested artifact and explicit publication scope.
