# Build and development

Run commands from the app repo root unless a command changes directory. No tracked Makefile, GNUmakefile or .mk target was found. Xcode, SwiftPM, npm and PowerShell own the build entry points.

## macOS

Baseline Xcode 27.2, Apple Silicon, macOS 15+ deployment. The checked-in Xcode project uses the project.xcproj format and Swift 5 language mode. Sparkle 2.10.1 and the official MCP Swift SDK revision are pinned in the project and Package.resolved. Resolve with Xcode on a supported host.

```sh
xcodebuild -version
xcodebuild -project 'macOS/Project IRIS.xcodeproj' -list
xcodebuild -project 'macOS/Project IRIS.xcodeproj' -scheme 'Project IRIS' \
  -configuration Debug -destination 'platform=macOS,arch=arm64' \
  -derivedDataPath /tmp/iris-debug CODE_SIGNING_ALLOWED=NO build
swift test --package-path macOS/IrisCoreTests
```

The unsigned Debug build passed on Xcode 27.2 using a fresh temporary derived-data directory. This verified compilation of the public checkout. For interactive work, open the project in Xcode, choose a development signing team and run the Project IRIS scheme. Use a disposable macOS profile for permission and onboarding tests. Give signed builds only the OS grants needed by each exercise. Keep the normal installed bundle identity and location when validating upgrades. The exact CLI validation flags are in Project_IRISApp.swift and the [fixture procedure](../../macOS/Documentation/ComputerUse/Validation/README.md).

Provider setup normally uses application settings. For optional Google desktop OAuth, copy [GoogleOAuth.example.json](../../macOS/Configuration/GoogleOAuth.example.json) to macOS/Project IRIS/GoogleOAuth.json and enter an authorized desktop client configuration. Enable the needed Google APIs/scopes and use authorized test accounts. LM Studio needs a compatible running server. VoiceBox requires a reachable VoiceBox service. The shared Fish Audio voice provider uses an owner-operated server. For offline checks these services are unnecessary.

## Other platforms

```sh
swift test --package-path iOS/Tests
(cd windows && npm ci && npm test)
(cd windows-native && dotnet run --project tests/Iris.Core.Tests -c Release)
```

- **iPhone.** iOS 18+, Xcode, app and extension targets. Device/simulator builds differ. The [iPhone README](../../iOS/README.md) covers the unsigned device build, IPA layout, re-signing, device caveats and the Action Button.
- **Windows 1.0.** In windows, npm start launches Electron and npm run dist builds the historical unsigned x64 NSIS installer. Use npm ci for a clean dependency restore. Desktop input behavior requires Windows. [Legacy edition](../../windows/README.md)
- **Windows native.** .NET 10.0.404 with latestPatch roll-forward. Windows 11 environment, PowerShell 7 and Windows SDK tools for the full WinUI build. [Exact commands and output](../windows/CROSS_PLATFORM_BUILD_GUIDE.md)

## Mac release and source sync

1. Build and test Debug and Release with matching version/build. Confirm deployed app identity, entitlements and macOS target. Keep signing configuration private. ReleaseSigning.example.json identifies the local signing identity, Sparkle Keychain account and public Ed25519 key fields.
2. Review [package-release.py](../../tools/package-release.py) before use. It expects Debug products under macOS/build, Release under macOS/release-build and output/staging parent directories. Invoking it with VERSION BUILD can replace the installed Iris.app, creates a backup and installer, and can push source if .iris-sync.local.json exists. Run only from a prepared release environment after authorization. For pure validation, build into a separate derived-data path.
3. Confirm code signature, mounted DMG and SHA-256. Use the authorized Sparkle sign_update binary and verify the signature against the configured public key. Code signing, Sparkle signing and Apple notarization are distinct checks. Verify the public appcast version, build, filename, length and signature against the uploaded DMG, then test an actual update from the previous version. OS grants can require renewal.
4. Use [sync-source.py](../../tools/sync-source.py) with a private copy of [sync-config.example.json](../../tools/sync-config.example.json). Review a local snapshot before any push. The script can delete prior manifest-managed paths that disappeared from the input. The branded README is explicitly preserved. The handover files are independently tracked. Compare from a clean tree and keep notes and credentials outside sync inputs.
5. Per AGENTS.md, publish approved Mac release source and macos-vVERSION tag in the app repo. Publish the installer/feed via the separate [website repo and deployment](https://github.com/MustafaS22/Project-Iris-Website). The site uses a Cloudflare Worker, D1 metadata, R2 artifacts and Google admin sign-in. Release publishing and voice secrets stay in deployment configuration. Separate Windows and Mac release metadata.

## Troubleshooting

Confirm Xcode version, SwiftPM lock and writable derived-data/cache paths before debugging compile failures. Check the app URL, signing identity and exact permission being exercised for capture failures. For stream/provider failures reproduce with a bounded offline fixture, then use a consented live smoke test if needed. For damaged local state preserve the original and work on a copy. [Known issues](KNOWN_ISSUES.md)
