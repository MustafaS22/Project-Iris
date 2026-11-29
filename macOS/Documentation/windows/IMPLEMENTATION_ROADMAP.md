# Windows development, verification and release plan

## Environment

- A maintained Windows 11 x64 VM or PC with Visual Studio Windows application workload, supported Windows SDK, stable Windows App SDK, .NET 10 SDK, Git, and desktop test harness. Pin toolchain and NuGet lock after approval. Use a clean Windows CI runner for restore, build, fixture tests and packaging in x64 and ARM64. Resource/contract checks on macOS can run independently of a Windows build. Keep production signing material off general runners.
- An ARM64 Windows device or Windows ARM VM is needed for ARM64 integration. An Apple Silicon Mac can host an ARM guest if supported by the hypervisor and licensing. It does not replace native x64 performance or input testing. Windows 10 general support ended in October 2025, so use supported Windows 11 releases for the initial target and treat any LTSC or ESU support as a separate decision. [Windows servicing](https://learn.microsoft.com/en-us/windows/release-health/supported-versions-windows-client)
- Cover Intel/AMD integrated graphics, NVIDIA and AMD dedicated graphics if available, no dedicated GPU, basic microphone/headset, multicore CPU, low-memory and battery modes. Test at least two physical displays with different scales, including portrait or negative virtual coordinates. Real devices are required for protected capture, driver behavior, latency, power and physical shortcuts.

## Test layers

1. **Contract tests** Shared golden tool/provider events, versioning, Unicode, connector scopes, idempotency, migration, and offline HTTP streams.
2. **Adapter tests** Disposable Windows fixture with known UIA patterns, app restart, blocked elevated target, scaled motion, foreground drift, cancellation, disabled permissions and fake third-party tool responses.
3. **Desktop integration** Interactive Windows runner for Explorer, Notepad, Edge and main Iris windows. Exercise screen picker, hotkey conflicts, multi-display audio and capture, no usable capture, sleep and wake, network disconnect, denial and retry. Verify accessibility with Narrator and Accessibility Insights.
4. **Distribution** Clean-user install, update, version downgrade policy, offline start, uninstall, signed package verification and confirmed data behavior. Measure startup, working set, idle wakeups, CPU/GPU, time to first token, and capture latency on fixed hardware before making performance claims.

## Distribution decision

Use signed MSIX with stable publisher identity and App Installer for direct updates. Evaluate Store distribution once privacy statements and certification are ready. Choose self-contained runtime if offline installation justifies size, otherwise test runtime acquisition and version dependencies. Use a conventional signed installer only if packaging restrictions block a demonstrable feature and a maintained signed update strategy exists. Preserve Windows 1.0 availability and avoid channel collisions. [Windows deployment options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/unpackage-winui-app) · [App Installer updates](https://learn.microsoft.com/en-us/windows/msix/app-installer/auto-update-and-repair--overview)

## Milestones after authorization

| Gate | Work | Exit evidence |
|---|---|---|
| 0 | Select device matrix, SDK, native config schema, installer identity and secrets ownership. | Documented decisions, hardware available, licensing and signing route understood. |
| 1 | Windows shell, workspace, floating capsule, shortcuts, local state and migration fixtures. | Keyboard, Narrator, theme, relaunch and mixed-DPI checks pass. |
| 2 | Chat, providers, generation, attachments, voice, memory, connectors and agents. | Offline parity suite passes, plus authorized provider trials and cancellation checks. |
| 3 | Capture, UIA, drafting, cursor and review on disposable fixtures. | Objective-specific verification and security boundary tests pass on Windows. |
| 4 | Polish and build signed x64/ARM64 package candidates. | Install/update/uninstall, hardware and performance matrix documented. Owner explicitly authorizes release. |

Open decisions include signing service and publisher identity, minimum support cycle, whether Windows startup remains opt-in, optional connector funding and local inference footprint. No SDK installation, Windows source change or Windows build took place during this preparation.
