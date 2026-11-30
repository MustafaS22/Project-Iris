# Mac Computer Use

```mermaid
flowchart LR
    A[Request / agent delegation] --> B[Admission and capability checks]
    B --> C[Target and observation]
    C --> D[One structured decision]
    D --> E[Permission or review where required]
    E --> F[Recheck and execute]
    F --> G[Observe result]
    G --> H[Verified result, block or cancel]
    G --> D
```

| Stage | Current implementation and debugging |
|---|---|
| Routing | IrisOrchestrator parses @computer, creates one ComputerUseSession and queues the activity card. A delegated task uses the same policy and session ownership. Explicitly named installed targets can be activated before waiting on a model. |
| Observation | NativeComputerUse assembles window identity, accessibility elements and optional ScreenCaptureKit frames. Vision recognizes screen text. Accessibility and permission-scoped screenshots are distinct capabilities. Exclusions and secure-field logic apply before observation. Store capture identity and timeframe with the evidence. |
| Decision | ComputerUseSession asks for one structured step at a time. Discovery of enabled MCP tools can run alongside initial observation. A rejected image can fall back to textual context. Report provider timeout, missing grant, stale target or unchanged UI as distinct failures. |
| Admission | ComputerUsePolicy checks mode, exclusions and denied tools outside the model. Observe is inspection-only. Assist and Autonomous differ in startup and routine approvals. Unknown or consequential targets, folder actions and external calls retain review where policy requires it. Saved approval categories exist in the data model. The current requiresReview path does not use remembered category or per-task approval to bypass the review check. |
| Execution and feedback | Use semantic AX actions for supported controls, then guarded native events when appropriate. Check target, foreground, secure fields and fresh observation immediately before input. The visual cursor is an overlay. Click/type can still require real foreground focus. ComputerUseViews shows stage, controls and receipts. The notch glow and attention expression follow state. |
| Verification | Re-observe the target after acting. A completion claim needs recorded evidence. Verifier feedback must not replace real observations. Some external evidence uses a read-like tool heuristic and is weaker than an independent assertion. An unsuccessful confirmation must remain unresolved. |
| Interruption | Stop/Escape cancels the activity. Physical clicks, typing or scrolling invalidate pending input and trigger observation after a short quiet period; explicit Pause waits for Resume. Budget is 24 actions, 48 planner steps, five active minutes and 15 minutes overall. Relaunch restores recent history without resuming work. |

Earlier live checks used Spotify's actual controls and verified advancing playback, and used a Calculator → TextEdit task with file verification. Finder, Notes, Safari and modal cases have separate fixture results. Keep the historical version and test scope attached to each claim. Use disposable apps/data for reproduction. Console categories and stage names aid triage without collecting private screenshots or raw tool arguments. [Setup and source history](../../macOS/Documentation/ComputerUse/Reliability.md) · [Fixture procedure](../../macOS/Documentation/ComputerUse/Validation/README.md)

The [platform map](../windows/PLATFORM_API_MAPPING.md) and [Windows test plan](../windows/WINDOWS_TESTING_PLAN.md) cover the native adaptation and user-control cases.
