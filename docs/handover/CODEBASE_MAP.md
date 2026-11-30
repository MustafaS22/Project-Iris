# Source index

Start with the [feature inventory](FEATURE_INVENTORY.md) for responsibilities, callers and maintenance checks. This index resolves filenames and representative declarations at the handover revision. The Swift package tests compile copies of selected application files in macOS/IrisCoreTests/Sources. Check both paths when a regression test gives an unexpected result.

| Root | Owner and use |
|---|---|
| macOS/Project IRIS | Main app target, resources, skill prompts, web response renderer and visual assets. |
| macOS/Configuration | Bundle configuration, public examples and entitlements. |
| macOS/Documentation | Earlier design, study and release records. Historical statements are version-specific. |
| iOS/App, iOS/Shared, iOS/Island | Phone app, data and intents shared with its extension, Live Activity UI. |
| windows/src, windows/test | Legacy Electron UI, main/preload boundaries, Windows bridge and Node checks. |
| windows-native/src, tests, packaging, scripts | WinUI and portable .NET, offline harness, package identity/artwork and Windows build script. |
| tools, SOURCE_MANIFEST.json | Source sync and distribution scripts, checksums of managed snapshot files. |
| docs/readme, docs/screenshots | Product artwork for the public README. |

## Implementation lookup

| File | Source declarations |
|---|---|
| [AccountService](../../macOS/Project%20IRIS/AccountService.swift) | AccountCredential, CredentialVault, OAuthSecurity, OAuthCallback, AccountService |
| [ActionPolicy](../../macOS/Project%20IRIS/ActionPolicy.swift) | AssistantAction, ActionPolicy |
| [AgentCornerController](../../macOS/Project%20IRIS/AgentCornerController.swift) | AgentPeekModel, AgentCornerController, AgentBackdrop, AgentCornerView |
| [AgentPeek](../../macOS/Project%20IRIS/AgentPeek.swift) | AgentPeekState |
| [AgentPolicy](../../macOS/Project%20IRIS/AgentPolicy.swift) | AgentSpecialty, AgentStatus, AgentEvent, AgentImage, AgentRun |
| [AgentViews](../../macOS/Project%20IRIS/AgentViews.swift) | AgentAvatar, AgentPicker, AgentWorkspace, AgentDetail, AgentDeploySheet |
| [AppConnectorSetup](../../macOS/Project%20IRIS/AppConnectorSetup.swift) | AppConnectorVault, AppConnectorSetup |
| [AppKnowledgeAPI](../../macOS/Project%20IRIS/AppKnowledgeAPI.swift) | AppKnowledgeAPI, NoAppRedirects |
| [AppRecipes](../../macOS/Project%20IRIS/AppRecipes.swift) | AppRecipes |
| [AppTestingView](../../macOS/Project%20IRIS/AppTestingView.swift) | AppTestingView, ComputerUseDemoView, DiagramDemoView, GoogleConnectionHelp |
| [AppleKnowledge](../../macOS/Project%20IRIS/AppleKnowledge.swift) | AppleKnowledgeSelection, AppleAutomationKnowledge |
| [AppleKnowledgeConnectionView](../../macOS/Project%20IRIS/AppleKnowledgeConnectionView.swift) | AppleKnowledgeConnectionView |
| [AppleMessagesReader](../../macOS/Project%20IRIS/AppleMessagesReader.swift) | AppleMessagesReader |
| [AssistantActions](../../macOS/Project%20IRIS/AssistantActions.swift) | GrantedFolder, AssistantActions |
| [AssistantLanguage](../../macOS/Project%20IRIS/AssistantLanguage.swift) | AssistantLanguage |
| [AssistantMemory](../../macOS/Project%20IRIS/AssistantMemory.swift) | AssistantMemory, MemoryPolicy |
| [AssistantSupportSettings](../../macOS/Project%20IRIS/AssistantSupportSettings.swift) | MemorySettingsView, LanguageSettingsView, AccessibilitySettingsView, IrisAccessibility, IrisAppContrastKey |
| [AssistantWorkspace](../../macOS/Project%20IRIS/AssistantWorkspace.swift) | AssistantHome, ActionReview, AssistantSettingsView |
| [AttachmentContent](../../macOS/Project%20IRIS/AttachmentContent.swift) | AttachedContext, ModelImage, AttachmentReader, AttachmentPayload |
| [AttachmentTray](../../macOS/Project%20IRIS/AttachmentTray.swift) | AttachmentTray |
| [AvatarCursorMotion](../../macOS/Project%20IRIS/AvatarCursorMotion.swift) | AvatarCursorGaze, AvatarCursorMotion |
| [AvatarMotion](../../macOS/Project%20IRIS/AvatarMotion.swift) | AvatarPose, AvatarMotion |
| [AvatarPointerAnchor](../../macOS/Project%20IRIS/AvatarPointerAnchor.swift) | AvatarPointerProbe, AvatarPointerAnchor |
| [BrowserPolicy](../../macOS/Project%20IRIS/BrowserPolicy.swift) | BrowserApplication, BrowserPolicy |
| [BrowserService](../../macOS/Project%20IRIS/BrowserService.swift) | BrowserService |
| [ChatCreationFiles](../../macOS/Project%20IRIS/ChatCreationFiles.swift) | ChatCreationFiles |
| [ChatFileCard](../../macOS/Project%20IRIS/ChatFileCard.swift) | ChatFileCard |
| [ChatHistoryView](../../macOS/Project%20IRIS/ChatHistoryView.swift) | ChatHistoryView |
| [ChatMentionComposer](../../macOS/Project%20IRIS/ChatMentionComposer.swift) | ChatMentionComposer |
| [ChatMentions](../../macOS/Project%20IRIS/ChatMentions.swift) | ChatCreationKind, ChatMentionOption, ChatMentionRequest, ChatMentions |
| [CloudModelService](../../macOS/Project%20IRIS/CloudModelService.swift) | CloudModelService |
| [ComposerPasteboard](../../macOS/Project%20IRIS/ComposerPasteboard.swift) | ComposerPasteboard |
| [ComputerPermissionSettings](../../macOS/Project%20IRIS/ComputerPermissionSettings.swift) | ComputerPermissionSettings |
| [ComputerRealAppValidation](../../macOS/Project%20IRIS/ComputerRealAppValidation.swift) | ComputerRealAppValidation |
| [ComputerUseFiles](../../macOS/Project%20IRIS/ComputerUseFiles.swift) | ComputerUseFiles |
| [ComputerUsePolicy](../../macOS/Project%20IRIS/ComputerUsePolicy.swift) | ComputerMode, ComputerApprovalCategory, ComputerApprovalDecision, ComputerUsePolicy, ComputerHistoryEntry |
| [ComputerUseSession](../../macOS/Project%20IRIS/ComputerUseSession.swift) | ComputerDecision, ComputerPermission, ComputerUseSession |
| [ComputerUseValidation](../../macOS/Project%20IRIS/ComputerUseValidation.swift) | ComputerUseValidation |
| [ComputerUseViews](../../macOS/Project%20IRIS/ComputerUseViews.swift) | ComputerActivityView, ComputerAutonomySettings, MCPSettingsView, ComputerUsePresentation, ComputerActionReview |
| [ConnectionRefreshPolicy](../../macOS/Project%20IRIS/ConnectionRefreshPolicy.swift) | ConnectionRefreshPolicy |
| [ContentView](../../macOS/Project%20IRIS/ContentView.swift) | Implementation / resource entry point |
| [ContextAndVoice](../../macOS/Project%20IRIS/ContextAndVoice.swift) | ContextReader, VoiceService |
| [CreationDraftModel](../../macOS/Project%20IRIS/CreationDraftModel.swift) | CreationDraftModel |
| [CreationLibraryView](../../macOS/Project%20IRIS/CreationLibraryView.swift) | CreationLibraryView |
| [CreationPolicy](../../macOS/Project%20IRIS/CreationPolicy.swift) | CreationPolicy |
| [CreationView](../../macOS/Project%20IRIS/CreationView.swift) | CreationView |
| [DiagramArtwork](../../macOS/Project%20IRIS/DiagramArtwork.swift) | DiagramArtwork |
| [DiagramLibrary](../../macOS/Project%20IRIS/DiagramLibrary.swift) | DiagramLibrary |
| [DiagramLibraryBrowser](../../macOS/Project%20IRIS/DiagramLibraryBrowser.swift) | DiagramLibraryBrowser |
| [DiagramPresentation](../../macOS/Project%20IRIS/DiagramPresentation.swift) | DiagramPresentation |
| [DiagramReference](../../macOS/Project%20IRIS/DiagramReference.swift) | DiagramReference |
| [DiagramReferenceStore](../../macOS/Project%20IRIS/DiagramReferenceStore.swift) | DiagramReferenceStore |
| [DiagramReferenceValidation](../../macOS/Project%20IRIS/DiagramReferenceValidation.swift) | DiagramReferenceValidation |
| [DocumentWriter](../../macOS/Project%20IRIS/DocumentWriter.swift) | DocumentWriter |
| [FishSpeechClient](../../macOS/Project%20IRIS/FishSpeechClient.swift) | FishSpeechClient |
| [FloatingAvatarGlow](../../macOS/Project%20IRIS/FloatingAvatarGlow.swift) | FloatingAvatarShadow |
| [FloatingIrisController](../../macOS/Project%20IRIS/FloatingIrisController.swift) | FloatingIrisController, FloatingIrisView, FloatingControls, FloatingComposer, FloatingGuidanceSettings |
| [FloatingMotion](../../macOS/Project%20IRIS/FloatingMotion.swift) | FloatingFlight, FloatingDragGaze, FloatingPlacement, GuidanceTarget, GuidancePolicy |
| [FloatingSolutionView](../../macOS/Project%20IRIS/FloatingSolutionView.swift) | FloatingSolutionView |
| [FloatingTypingBar](../../macOS/Project%20IRIS/FloatingTypingBar.swift) | FloatingTypingBar |
| [FormattedResponse](../../macOS/Project%20IRIS/FormattedResponse.swift) | FormattedResponse, ResponseWebView, MessageContent, ResponseWKWebView, ResponseAssets |
| [GeminiSpeechClient](../../macOS/Project%20IRIS/GeminiSpeechClient.swift) | GeminiVoice, GeminiSpeechQuotaError, GeminiSpeechCredential, GeminiSpeechClient |
| [GeminiSpeechService](../../macOS/Project%20IRIS/GeminiSpeechService.swift) | GeminiSpeechVault, GeminiSpeechService |
| [GeminiVoiceSettings](../../macOS/Project%20IRIS/GeminiVoiceSettings.swift) | GeminiVoiceSettings |
| [GoogleConfiguration](../../macOS/Project%20IRIS/GoogleConfiguration.swift) | GoogleAppConfiguration |
| [ImageGenerationService](../../macOS/Project%20IRIS/ImageGenerationService.swift) | ImageProvider, CloudflareImageCredential, ImageAPIVault, ImageGenerationService |
| [ImageProviderSettings](../../macOS/Project%20IRIS/ImageProviderSettings.swift) | ImageProviderSettings |
| [InlineDraftArrival](../../macOS/Project%20IRIS/InlineDraftArrival.swift) | InlineDraftArrival |
| [InlineDraftController](../../macOS/Project%20IRIS/InlineDraftController.swift) | InlineDraftController, InlineDraftPanel, InlineDraftOverlay, DraftSmallButton, DraftActivityTrack |
| [InlineDraftGesture](../../macOS/Project%20IRIS/InlineDraftGesture.swift) | InlineDraftKey, InlineDraftGesture |
| [InlineDraftLifetime](../../macOS/Project%20IRIS/InlineDraftLifetime.swift) | InlineDraftLifetime |
| [InlineDraftModel](../../macOS/Project%20IRIS/InlineDraftModel.swift) | InlineDraftModel |
| [InlineDraftSelection](../../macOS/Project%20IRIS/InlineDraftSelection.swift) | InlineDraftSelection |
| [InlineDraftSettingsView](../../macOS/Project%20IRIS/InlineDraftSettingsView.swift) | InlineDraftSettingsView |
| [InlineDraftTarget](../../macOS/Project%20IRIS/InlineDraftTarget.swift) | InlineDraftTarget |
| [InlinePersonalContext](../../macOS/Project%20IRIS/InlinePersonalContext.swift) | InlinePersonalContext |
| [InlineScreenContext](../../macOS/Project%20IRIS/InlineScreenContext.swift) | InlineScreenContext |
| [InlineWriting](../../macOS/Project%20IRIS/InlineWriting.swift) | InlineWritingResult, InlineWriting |
| [Iris20Validation](../../macOS/Project%20IRIS/Iris20Validation.swift) | Iris20Validation |
| [IrisAgentStore](../../macOS/Project%20IRIS/IrisAgentStore.swift) | AgentActionOutcome, IrisAgentStore |
| [IrisAgentValidation](../../macOS/Project%20IRIS/IrisAgentValidation.swift) | IrisAgentValidation |
| [IrisAgents](../../macOS/Project%20IRIS/IrisAgents.swift) | Implementation / resource entry point |
| [IrisAppIcons](../../macOS/Project%20IRIS/IrisAppIcons.swift) | IrisAppIcons, IrisIconSettings, IrisIconTile |
| [IrisAppearanceSettings](../../macOS/Project%20IRIS/IrisAppearanceSettings.swift) | IrisAppearanceSettings |
| [IrisAvatar](../../macOS/Project%20IRIS/IrisAvatar.swift) | IrisAvatar, IrisAvatarFace |
| [IrisComputerCursor](../../macOS/Project%20IRIS/IrisComputerCursor.swift) | IrisComputerCursor, CursorDrawing |
| [IrisCore](../../macOS/Project%20IRIS/IrisCore.swift) | IrisState, UserRole, IrisTheme, KnowledgeSource, FishVoice |
| [IrisDesign](../../macOS/Project%20IRIS/IrisDesign.swift) | IrisDesign, IrisActionStyle, IrisGroupStyle, IrisBrandMark, IrisTabBar |
| [IrisDrawingView](../../macOS/Project%20IRIS/IrisDrawingView.swift) | IrisDrawingView |
| [IrisFormControls](../../macOS/Project%20IRIS/IrisFormControls.swift) | IrisControlAccentKey, IrisTextFieldStyle, IrisFormField, IrisPickerOption, IrisPicker |
| [IrisIconChoice](../../macOS/Project%20IRIS/IrisIconChoice.swift) | IrisIconChoice |
| [IrisIdentity](../../macOS/Project%20IRIS/IrisIdentity.swift) | IrisIdentity |
| [IrisKnowledgeMemory](../../macOS/Project%20IRIS/IrisKnowledgeMemory.swift) | Implementation / resource entry point |
| [IrisLocalStorage](../../macOS/Project%20IRIS/IrisLocalStorage.swift) | IrisLocalStorage |
| [IrisMCP](../../macOS/Project%20IRIS/IrisMCP.swift) | IrisMCPConfiguration, IrisMCPTool, IrisMCPSecrets, IrisMCPManager, IrisComputerMCPServer |
| [IrisMenuBarIcons](../../macOS/Project%20IRIS/IrisMenuBarIcons.swift) | IrisMenuBarStyle, IrisMenuBarIcons, IrisMenuBarIconSettings |
| [IrisMenuPanel](../../macOS/Project%20IRIS/IrisMenuPanel.swift) | IrisMenuAction, IrisMenuPanel, IrisMenuButtonStyle, IrisMenuRowStyle |
| [IrisOnboardingThemeTile](../../macOS/Project%20IRIS/IrisOnboardingThemeTile.swift) | IrisOnboardingThemeTile |
| [IrisOrchestrator](../../macOS/Project%20IRIS/IrisOrchestrator.swift) | IrisOrchestrator |
| [IrisPersonality](../../macOS/Project%20IRIS/IrisPersonality.swift) | IrisPersonality, PersonalityScenario |
| [IrisShortcuts](../../macOS/Project%20IRIS/IrisShortcuts.swift) | IrisShortcutAction, IrisKeyChord, IrisShortcutError, IrisShortcutStore |
| [IrisStorageAccess](../../macOS/Project%20IRIS/IrisStorageAccess.swift) | IrisStorageAccess |
| [IrisUpdates](../../macOS/Project%20IRIS/IrisUpdates.swift) | IrisUpdates, IrisUpdatesView |
| [IrisViews](../../macOS/Project%20IRIS/IrisViews.swift) | NotchSurface |
| [KnowledgeConnections](../../macOS/Project%20IRIS/KnowledgeConnections.swift) | KnowledgeConnections, GoogleKnowledgeAPI |
| [KnowledgeConnectionsView](../../macOS/Project%20IRIS/KnowledgeConnectionsView.swift) | KnowledgeConnectionsView, SourceLogo |
| [KnowledgeCore](../../macOS/Project%20IRIS/KnowledgeCore.swift) | KnowledgeConnector, KnowledgeDocument, KnowledgeRetrieval, GoogleAuthorizationHelp, GoogleImportDiagnostics |
| [KnowledgeLibraryView](../../macOS/Project%20IRIS/KnowledgeLibraryView.swift) | KnowledgeLibraryView |
| [KnowledgeMemory](../../macOS/Project%20IRIS/KnowledgeMemory.swift) | KnowledgeMemoryRecord, KnowledgeMemoryPlan |
| [KnowledgeStore](../../macOS/Project%20IRIS/KnowledgeStore.swift) | KnowledgeStore |
| [LiveDataClient](../../macOS/Project%20IRIS/LiveDataClient.swift) | WeatherPlace, WeatherSnapshot, LiveDataClient, LiveDataIntent |
| [LiveDataService](../../macOS/Project%20IRIS/LiveDataService.swift) | LiveDataResult, LiveDataService |
| [LiveDataSettings](../../macOS/Project%20IRIS/LiveDataSettings.swift) | LiveDataSettings |
| [LiveResponseView](../../macOS/Project%20IRIS/LiveResponseView.swift) | LiveResponseView, GenerationProgressCard, GenerationTileField |
| [MentionTextEditor](../../macOS/Project%20IRIS/MentionTextEditor.swift) | MentionTextEditor, MentionLayoutManager |
| [ModelService](../../macOS/Project%20IRIS/ModelService.swift) | ModelService |
| [NativeComputerUse](../../macOS/Project%20IRIS/NativeComputerUse.swift) | ComputerTool, NativeAXCapture, ComputerObservation, NativeComputerUse |
| [NotchAppearance](../../macOS/Project%20IRIS/NotchAppearance.swift) | IrisNotchShape, IrisNotchBackground, IrisNotchComputerGlow |
| [NotchSettingsView](../../macOS/Project%20IRIS/NotchSettingsView.swift) | NotchSettingsView |
| [NotebookCore](../../macOS/Project%20IRIS/NotebookCore.swift) | NotebookSource, NotebookEvidence, NotebookTurn, NotebookOutput, StudyNotebook |
| [NotebookSession](../../macOS/Project%20IRIS/NotebookSession.swift) | NotebookSession |
| [OnboardingGuidance](../../macOS/Project%20IRIS/OnboardingGuidance.swift) | OnboardingGuidance |
| [OnboardingGuideView](../../macOS/Project%20IRIS/OnboardingGuideView.swift) | OnboardingGuideView, OnboardingFrameKey |
| [OnboardingView](../../macOS/Project%20IRIS/OnboardingView.swift) | OnboardingView, IrisPillStyle |
| [PersonalitySettingsView](../../macOS/Project%20IRIS/PersonalitySettingsView.swift) | PersonalitySettingsView, PersonalityEntry |
| [ProjectRunnerView](../../macOS/Project%20IRIS/ProjectRunnerView.swift) | ProjectRunnerView |
| [Project_IRISApp](../../macOS/Project%20IRIS/Project_IRISApp.swift) | Project_IRISApp, IrisPanel, IrisAppDelegate, NotchController |
| [ProviderReadiness](../../macOS/Project%20IRIS/ProviderReadiness.swift) | ProviderReadiness |
| [ProviderStream](../../macOS/Project%20IRIS/ProviderStream.swift) | ProviderStream |
| [RecentChatRow](../../macOS/Project%20IRIS/RecentChatRow.swift) | RecentChatRow |
| [ReferenceHighlight](../../macOS/Project%20IRIS/ReferenceHighlight.swift) | ReferenceHighlight |
| [ReplySpeechChunker](../../macOS/Project%20IRIS/ReplySpeechChunker.swift) | SpeechReplyPolicy, ReplySpeechChunker, GeminiAudioStream, PCM16Stream |
| [ResponsePresentation](../../macOS/Project%20IRIS/ResponsePresentation.swift) | ResponsePresentation |
| [ResponsePromptPolicy](../../macOS/Project%20IRIS/ResponsePromptPolicy.swift) | ResponsePromptPolicy |
| [ScreenDrawing](../../macOS/Project%20IRIS/ScreenDrawing.swift) | ScreenDrawing, FloatingGeometry, AnnotationLayout, AnnotationPlayback, ScreenProjection |
| [ScreenGuidance](../../macOS/Project%20IRIS/ScreenGuidance.swift) | GuidanceSnapshot, ScreenGuidance |
| [ScreenRecordingSetup](../../macOS/Project%20IRIS/ScreenRecordingSetup.swift) | ScreenRecordingAccess, ScreenRecordingPermissionRow, ScreenRecordingSetupView |
| [ScreenSolution](../../macOS/Project%20IRIS/ScreenSolution.swift) | SolutionRegion, ScreenSolution |
| [ShortcutSettingsView](../../macOS/Project%20IRIS/ShortcutSettingsView.swift) | ShortcutSettingsView, ShortcutRecordingSheet, ShortcutKeyCapture, IrisDismissShortcut |
| [SocialExportReader](../../macOS/Project%20IRIS/SocialExportReader.swift) | SocialExportReader |
| [SpeechRendering](../../macOS/Project%20IRIS/SpeechRendering.swift) | SpeechRendering, RecognitionPacing |
| [StreamingPresentation](../../macOS/Project%20IRIS/StreamingPresentation.swift) | StreamingPresentation |
| [StreamingSpeechPlayer](../../macOS/Project%20IRIS/StreamingSpeechPlayer.swift) | StreamingSpeechPlayer |
| [StudentNotebooksView](../../macOS/Project%20IRIS/StudentNotebooksView.swift) | StudentNotebooksView, NotebookWorkspaceView, NotebookOutputView, NotebookQuizView |
| [StudioSkills](../../macOS/Project%20IRIS/StudioSkills.swift) | StudioSkill, StudioArtifact |
| [StudioTaskView](../../macOS/Project%20IRIS/StudioTaskView.swift) | StudioTaskView, StudioArtifactView |
| [StudioTools](../../macOS/Project%20IRIS/StudioTools.swift) | StudioTools |
| [StudioView](../../macOS/Project%20IRIS/StudioView.swift) | StudioView |
| [StudioWorkbench](../../macOS/Project%20IRIS/StudioWorkbench.swift) | StudyWorkbench, DeveloperWorkbench |
| [VisualAlignmentCheck](../../macOS/Project%20IRIS/VisualAlignmentCheck.swift) | VisualAlignmentCheck |
| [VoiceBoxClient](../../macOS/Project%20IRIS/VoiceBoxClient.swift) | VoiceBoxProfile, VoiceBoxRedirectGuard, VoiceBoxClient |
| [VoiceCaptureSession](../../macOS/Project%20IRIS/VoiceCaptureSession.swift) | VoiceCaptureSession |
| [VoiceSettingsView](../../macOS/Project%20IRIS/VoiceSettingsView.swift) | VoiceSettingsView |
| [WelcomeCoachController](../../macOS/Project%20IRIS/WelcomeCoachController.swift) | WelcomeCoachController, WelcomeCoachMetrics, WelcomeCoachView, WelcomePracticeCanvas, WelcomeScreenAnchor |
| [WelcomeConversationView](../../macOS/Project%20IRIS/WelcomeConversationView.swift) | WelcomeConversationView |
| [WelcomeJourney](../../macOS/Project%20IRIS/WelcomeJourney.swift) | WelcomeJourney |
| [WelcomeJourneyCore](../../macOS/Project%20IRIS/WelcomeJourneyCore.swift) | WelcomeStage, WelcomeProgress, WelcomeCoachPlacement |
| [WelcomeKeyFeedback](../../macOS/Project%20IRIS/WelcomeKeyFeedback.swift) | WelcomeKeyFeedback, WelcomeKeys, WelcomeMaterial |
| [WhatsAppConnection](../../macOS/Project%20IRIS/WhatsAppConnection.swift) | WhatsAppConnection |
| [WhatsAppConnectionView](../../macOS/Project%20IRIS/WhatsAppConnectionView.swift) | WhatsAppConnectionView |
| [WhatsAppReader](../../macOS/Project%20IRIS/WhatsAppReader.swift) | WhatsAppChat, WhatsAppReader |
| [WorkspaceView](../../macOS/Project%20IRIS/WorkspaceView.swift) | ContentView, SourceSettings, PermissionSettings |
| [ChatClient](../../windows-native/src/Iris.Core/ChatClient.cs) | ChatClient |
| [CloudflareImageClient](../../windows-native/src/Iris.Core/CloudflareImageClient.cs) | CloudflareImageClient |
| [McpClient](../../windows-native/src/Iris.Core/McpClient.cs) | McpTool, McpClient |
| [SseEvents](../../windows-native/src/Iris.Core/SseEvents.cs) | SseEvents |
| [Workspace](../../windows-native/src/Iris.Core/Workspace.cs) | ProviderKind, JobStatus, Settings, Message, Conversation |
| [App.xaml](../../windows-native/src/Iris.Windows/App.xaml.cs) | App |
| [DesktopPresence](../../windows-native/src/Iris.Windows/DesktopPresence.cs) | DesktopPresence |
| [DesktopTools](../../windows-native/src/Iris.Windows/DesktopTools.cs) | DesktopTools |
| [GenerationAndConnections](../../windows-native/src/Iris.Windows/GenerationAndConnections.cs) | MainWindow |
| [MainWindow.xaml](../../windows-native/src/Iris.Windows/MainWindow.xaml.cs) | MainWindow |
| [NativeSpeech](../../windows-native/src/Iris.Windows/NativeSpeech.cs) | NativeSpeech |
| [UserVault](../../windows-native/src/Iris.Windows/UserVault.cs) | UserVault |
| [WindowCapture](../../windows-native/src/Iris.Windows/WindowCapture.cs) | WindowCapture |
| [IrisApp](../../iOS/App/IrisApp.swift) | IrisApp, AskIrisIntent, IrisShortcuts, AskIrisIslandIntent, ShowIrisIslandIntent |
| [IrisConnections](../../iOS/App/IrisConnections.swift) | IrisReference, IrisConnections, IrisConnectionsView, IrisContactPicker |
| [IrisHome](../../iOS/App/IrisHome.swift) | IrisHome |
| [IrisNetwork](../../iOS/App/IrisNetwork.swift) | IrisKey, IrisError, IrisMessage, IrisNetwork |
| [IrisSession](../../iOS/App/IrisSession.swift) | IrisSession |
| [IrisSettings](../../iOS/App/IrisSettings.swift) | IrisSettings, IrisDesignSurface |
| [IrisVoice](../../iOS/App/IrisVoice.swift) | IrisVoice |
| [IrisIsland](../../iOS/Island/IrisIsland.swift) | IrisIslandBundle, IrisIsland |
| [IrisActivity](../../iOS/Shared/IrisActivity.swift) | IrisActivity |
| [IrisAudio](../../iOS/Shared/IrisAudio.swift) | IrisAudio, IrisAudioFailure |
| [IrisFace](../../iOS/Shared/IrisFace.swift) | IrisStyle, IrisFace |
| [IrisStream](../../iOS/Shared/IrisStream.swift) | IrisStream |
| [core](../../windows/src/core.cjs) | safeURL, safeFile, intent, memoryContext, parseActions |
| [index](../../windows/src/index.html) | Implementation / resource entry point |
| [main](../../windows/src/main.cjs) | save, publicState, broadcast, changed, key |
| [preload](../../windows/src/preload.cjs) | Implementation / resource entry point |
| [providers](../../windows/src/providers.cjs) | answer, wav, speech |
| [windows](../../windows/src/windows.ps1) | IrisNative |
