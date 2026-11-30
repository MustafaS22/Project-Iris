# Start here

Source baseline **37a5ca2**, Mac **2.1.14 (249)**, checked against GitHub main on November 30, 2026. The Mac product is in use. Windows has a downloadable Electron 1.0 test edition and a separate public WinUI 2.0.0-rc.1 source checkpoint. iPhone 1.1 is an independent preview. An available source tree, a successful core test and a verified install are different milestones.

## What to read for the job in front of you

| Question | Read |
|---|---|
| Who uses Iris and what should it feel like? | [Product](PROJECT_OVERVIEW.md) · [Design](DESIGN_SYSTEM.md) |
| Where does an interaction go? | [Architecture](ARCHITECTURE.md) · [Source index](CODEBASE_MAP.md) · [Feature owners](FEATURE_INVENTORY.md) |
| How does Iris choose a provider or delegate? | [Models and agents](AI_AND_AGENT_SYSTEMS.md) |
| Why did Iris pause or claim an action succeeded? | [Computer Use](COMPUTER_USE.md) · [MCP](MCP_INTEGRATIONS.md) |
| How do I build, test or distribute safely? | [Development](BUILD_AND_DEVELOPMENT.md) · [Security](SECURITY_AND_PRIVACY.md) |
| What has already failed or changed? | [History](DEVELOPMENT_HISTORY.md) · [Decisions](TECHNICAL_DECISIONS.md) · [Open issues](KNOWN_ISSUES.md) |
| What should the Windows engineer do first? | [Windows entry point](../windows/WINDOWS_MASTER_PLAN.md) · [Parity matrix](../windows/FEATURE_PARITY_MATRIX.md) |

## Evidence at transfer

On the public source checkout, an Apple Silicon Mac with Xcode 27.2 built the unsigned macOS Debug application and passed **342 Mac Swift package tests**, **7 iPhone package tests**, **4 legacy Electron core tests**, and **13 native Windows portable .NET checks**. None required a live provider key. The Swift suites build their own targets. The Windows harness uses fake network responses. The prior [Mac audit](../../macOS/Documentation/audit/TEST_RESULTS.md) and [Windows reference checks](../../windows-native/docs/VERIFICATION.md) cover different dates and scopes.

Outstanding evidence includes a clean native Windows XAML build and install, actual Windows desktop controls, and cross-architecture acceptance. The handover did not exercise live accounts, rerun Mac permission dialogs, notarize a distribution, or publish an installer. See [known issues](KNOWN_ISSUES.md) for the boundaries.

## First session in Claude Code

From a clone of the app repo, run `claude` at repository root. A Windows VM should use a local checkout on its Windows filesystem. Use this opening instruction:

> Read CLAUDE.md, the handover summary, the project overview and the Windows master plan. Inspect the actual source and current Git revision. Start with the first unverified Windows milestone. Run the portable checks, then build the native Debug app on Windows 11, launch it and exercise a disposable chat. Record the architecture, exact result and first reproducible blocker in the Windows testing plan. Keep the macOS app intact and leave publication until the installer gates pass.

The public checkout contains source and documentation. Private signing identities, deployed secrets, real accounts and private release working directories require separate owner access.
