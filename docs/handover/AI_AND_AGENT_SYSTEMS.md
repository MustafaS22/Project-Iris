# Providers, context and agents

## Interactive requests

1. IrisOrchestrator snapshots the thread and parses ChatMentions. A source mention resolves against enabled, imported knowledge. A tool mention selects computer use, agent delegation, image generation or a structured creation skill. Standard chat uses the selected provider.
2. ProviderReadiness and AccountService own readiness and OAuth account lifecycle. ModelService talks to an OpenAI-compatible local server. CloudModelService uses OpenAI Responses with storage disabled in the request and Gemini streaming generation. ProviderStream normalizes supported stream events, handles cancellation and detects missing completion. Re-test if provider response shapes change.
3. ResponsePromptPolicy, AssistantLanguage and IrisPersonality control answer style. KnowledgeStore, AssistantMemory and IrisKnowledgeMemory select bounded references. AttachmentContent extracts supported files. Check what actually leaves the device whenever a new data source or attachment path is added.
4. The orchestrator publishes text deltas and actual file receipts. SpeechRendering normalizes text for natural narration and scientific units. ReplySpeechChunker and StreamingSpeechPlayer serialize output. ContextAndVoice and VoiceCaptureSession distinguish recording generations and ignore stale callbacks.
5. FishSpeechClient calls the public AriZe voice endpoint. The selectable defaults are Simonne, Ananya, Tamanna, Surya, Surya Old and Kratos. The server resolves account-specific voices. The client posts text to the selected voice slug, requests MP3 or streaming PCM, bounds segments at 800 characters and maps HTTP 429 to a shared-limit message. Shared provider quotas and connectivity apply. Gemini and VoiceBox are alternate providers. Keep synthesis separate from speech recognition and chat settings.

## Specialist jobs

IrisAgents snapshots the objective and approved context. AgentPolicy bounds automatic delegation and execution. IrisAgentStore schedules a maximum of two concurrent workers, with six active and up to 30 retained records. A work window is bounded to four responses, twelve actions and 420 seconds. A job may propose a bounded native task. The orchestrator admits it to the single active computer session and rechecks current permissions. Keep staged actions tied to the original objective.

Desktop and notch show job state through AgentViews. AgentCornerController and AgentPeek expose active jobs near the upper-right edge, with details on interaction. Polling ends when the last job stops. Cancelling invalidates the run identity. The persisted state marks in-progress jobs interrupted on relaunch and requires Continue. Output goes to the originating conversation and, for files, Library.

To reproduce regressions use the offline agent fixture and AgentTests. Exercise an unavailable model, changing the active conversation, cancelled queued work, simultaneous jobs and close/reopen. Live planning quality varies by provider. [Source lookup](CODEBASE_MAP.md)
