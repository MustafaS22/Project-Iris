# Audit fixes

- `AgentCornerController.swift` subscribes to whether any runs are active. Repeated updates with the same active state leave the timer alone. When the last agent stops, the timer is invalidated, the gesture resets and the panel hides. Shutdown cancels the subscription. Scheduled idle wakeups for this specific timer fall from 12.5 per second to zero. This is a scheduling calculation. System CPU, GPU, energy and battery impact were not measured.
- `ContextAndVoice.swift` binds activity callbacks and VoiceBox startup errors to the recording attempt that produced them. A late callback or failure from an old attempt leaves the current attempt alone.
- `IrisOrchestrator.swift` restores explicit agent delegation for website and document requests. Plain creation still remains in chat and explicit image generation still uses the image provider. The offline fixture failed before the fix and passed afterward.
- `IrisAgentValidation.swift` now checks agent corner polling at zero jobs, with a queued job and after the last job stops.
- All four changed Swift files were checkpointed before modification. The staged name/status digest was compared before and afterward. No project version, staged entry, credential, app installation, site release or remote was changed.

## Follow-up profiling

Use Instruments Time Profiler and Energy Log with equal idle and active windows. Record hardware, macOS, display layout, connected providers, microphone permission, and cold/warm launch status. Compare startup p50/p95, idle wakeups and CPU, resident memory, capture/encode duration, time to first token, and long-session memory slope. Keep inference traffic or frame acquisition disabled for the idle case.
