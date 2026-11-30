# History and lessons

| Milestone | Durable evidence and lesson |
|---|---|
| Early Mac iterations | Numbered records under macOS/Documentation cover account setup, responders, attachments, voice, Studio, onboarding, avatars and connections. Treat dated screenshots and old menus as baseline evidence for that revision only. |
| 1.5.11–1.5.12 | Screen understanding gained vision input and annotation polish. Provider readiness matters even when Screen Recording is granted. Plain overlay coordinates can drift when capture and display differ. [Vision](../../macOS/Documentation/Screen-understanding-1.5.11.md) · [Annotation](../../macOS/Documentation/Annotation-polish-1.5.12.md) |
| Mac 2.0 (200) | Chat became the creation surface with @mentions, typed artifacts and Library. Standalone Create/Studio navigation retired, with existing drafts and study artifacts preserved. The 2.0 record describes the review behavior at its release. [Release design](../../macOS/Documentation/Iris-2.0.md) |
| 2.0.32–2.0.34 | In-app update tooling and shared voice distribution entered the public source era. The Fish client and voice picker continued evolving. Preserve OS permission identity where possible and verify grants after replacing a differently signed app. |
| 2.1.0–2.1.3 | Computer Use gained native target revalidation and visible progress. Waiting on every MCP endpoint before named-app launch stalled startup. Keep bootstrap independent. Verification feedback previously displaced actual evidence, causing successful playback to appear stalled. Keep evidence and retry feedback separate. [Reliability record](../../macOS/Documentation/ComputerUse/Reliability.md) |
| 2.1.12 audit | Fixed stale recording callbacks, lost agent delegation for site/file tasks and idle corner timer polling. Poll reduction derives from scheduling; system CPU and battery savings were unmeasured. [Audit fixes](../../macOS/Documentation/audit/FIXES_AND_IMPROVEMENTS.md) |
| 7777531 | Added native Windows source. Kept the original 1.0 artifacts and Mac implementation independent. Windows native compile and installation gates stayed open at handover. |
| 2.1.14 (249), 37a5ca2 | Latest inspected Mac release tag. Six Fish defaults including Surya Old. Public handover anchored to this snapshot. |

Use git log and macos-v tags for source chronology. Exact motivations for some early pre-Git changes and a complete record of past live experiments could not be reconstructed. Local test evidence may age out. Preserve conclusions with revision, setup and observable outcome when confirming a new one.
