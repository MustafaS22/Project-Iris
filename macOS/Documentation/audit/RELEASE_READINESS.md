# Release readiness

## Existing distribution

Iris 2.1.12 build 247 is Apple Silicon with a macOS 15 deployment target. The installed app passed strict nested signature verification and the existing DMG passed checksum verification. The installed app uses an Apple Development certificate. Local `spctl` evaluation did not produce a successful Gatekeeper assessment. The existing DMG's Ed25519 signature verified against the installed public key. The live appcast matched version, build, length and signature. Sparkle package verification checks integrity; it does not replace Apple notarization. [Apple Developer ID](https://developer.apple.com/developer-id/) · [Notarization](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution)

## Dependency review

The installed Sparkle framework and Xcode lock both report 2.10.1. The maintainer's November 17 advisory covers package-style updates and lists 2.11 plus mitigations. Iris's inspected release uses a signed DMG containing an app bundle. Keep this format and verify that the release pipeline rejects unexpected formats. Review the advisory again when the next stable Sparkle build is available. This targeted review does not establish that the complete dependency graph is free of vulnerabilities. [Sparkle advisory](https://github.com/sparkle-project/Sparkle/security/advisories/GHSA-gcjm-h3jh-p2vc) · [Sparkle releases](https://github.com/sparkle-project/Sparkle/releases)

## Release checklist

1. Supply Developer ID Application and authorized notary credentials through Apple's supported workflow. Retain stable bundle identity and Sparkle verification key. Test TCC behavior across the change of signing identity.
2. Reconcile entitlements and purpose strings against actual feature routes. Test fresh login, microphone, Accessibility, Screen Recording, Apple Events and user-selected-folder grants. Review vendor licenses and privacy disclosures against bundled resources and cloud routing.
3. Build a reproducible candidate tagged with a dependency lock and an artifact manifest. Archive checksum, signing chain, notarization ticket, test results and component notices. Scan the final bundle and the public source snapshot without echoing any keys.
4. Exercise install, update, interrupted update, rollback where supported, uninstall and explicit data retention/export. Verify provider, capture and accessibility acceptance on current macOS and macOS 15. Confirm Sparkle signature of the exact final DMG.
5. Define user-consented crash/support diagnostics, redaction and a retention period. Obtain release authorization before changing the website or appcast.

The audit candidate remains local. Public publishing was outside the supplied brief.
