# Native Windows build guide

## On Mac

Make source changes, run the portable executable harness, inspect locked restore and analyze package metadata. The WinUI XAML compiler, OS interop, signing verification and runtime acceptance need Windows. A historical reference-only C# compile substituted XAML fields. [Historical verification](../../windows-native/docs/VERIFICATION.md)

```sh
cd windows-native
dotnet --info
dotnet run --project tests/Iris.Core.Tests -c Release
```

## On Windows 11

Use a local clone and the SDK selected in global.json (.NET 10.0.404 with latestPatch), PowerShell 7, the Visual Studio Windows application workload and SDK 10.0.26100 or a compatible SDK with MakeAppx and SignTool. Build both target architectures.

```powershell
cd windows-native
./scripts/Build-Windows.ps1 -Configuration Debug -Architecture arm64
./scripts/Build-Windows.ps1 -Configuration Release -Architecture arm64 -Msix
./scripts/Build-Windows.ps1 -Configuration Release -Architecture x64 -Msix
```

The script runs portable checks, locked restore and self-contained publish. It produces ZIP and SHA-256, plus MSIX on request, under artifacts/<configuration>/<architecture>. Extract the entire matching ZIP, then launch Iris.exe. To sign with approved installed credentials, provide CertificateThumbprint and TimestampUrl alongside Msix. Publisher subject must match the manifest. Test trusted signed MSIX through App Installer. [Commands and signing notes](../../windows-native/README.md)

## Host choices

- VMware Fusion on Apple Silicon is suitable for Windows 11 ARM64 Dev and runtime validation when available. Record native ARM64 and any x64 emulation results separately. Physical x64 or an x64 Windows host remains the acceptance target.
- A remote Windows host can build, run and sign with approved developer access. User-facing DPI, keyboard, audio and capture checks need an interactive Windows session.
- GitHub Actions: [.github/workflows/windows-native.yml](../../.github/workflows/windows-native.yml) at the repository root runs the portable checks on Linux, then the unsigned WinUI build and MSIX on `windows-2025` (x64) and `windows-11-arm` (ARM64) for every push or pull request touching windows-native, or on manual dispatch. Download the uploaded ZIP into a Windows VM for runtime checks. A green run proves compilation and packaging only. The nested [standalone template](../../windows-native/.github/workflows/windows.yml) is kept for a split-out repository; GitHub does not discover it from the monorepo root. Review runner billing before relying on ARM64 minutes.
