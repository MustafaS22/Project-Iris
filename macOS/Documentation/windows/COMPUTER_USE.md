# Windows Computer Use and native experience

## User experience

Use a small top-edge capsule or movable Iris avatar with theme-aware eyes. Place against the selected monitor work area with safe margins for taskbars and fullscreen. Hide during fullscreen by default and remember per-display placement. Use independent no-activation overlays for cursor, activity and review, with a way to reach reviews from the desktop shell and keyboard. Keep default tray behavior consistent with the current Windows edition. Validate animation with reduced motion, light and dark themes, Narrator, high contrast, and 100/125/150/200% scaling.

## Observation and action flow

- Capture only a user-selected window or display with Windows Graphics Capture. Expose sharing state, preserve the system consent indicator, stop capture on cancellation or target loss, and release frame pool and textures. Keep recent bounded frames in memory. OCR and model calls should run only when needed. [Capture picker and frame pool](https://learn.microsoft.com/en-us/windows/apps/develop/media-authoring-processing/screen-capture)
- Prefer UIA tree snapshots and control patterns such as Invoke, Selection and Value. Record window/process identity, generation and coordinate spaces. Invalidate on focus change, DPI change, user input or target disappearance. Use pixel input only for a proven foreground target within its current bounds. Cursor visuals reflect the validated action point while the human can interrupt. [UI Automation](https://learn.microsoft.com/en-us/windows/win32/winauto/entry-uiauto-win32)
- Use narrow per-task authorization. For a sensitive action, show the target and effect before continuing. Scope external tool credentials per server, do not trust server-declared read-only metadata, and block password input, secure desktop, UAC and higher-integrity applications. Run as the signed-in user and surface a clear handoff where UIPI or policy blocks input. [SendInput and UIPI](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput)
- Verify a fresh post-action observation and objective-specific state before claiming completion. Separate input accepted, state changed and objective verified. Pause or ask after repeated failures. Actuation stops immediately on Escape or user takeover, and may not resume after restart, session lock, or remote desktop transitions without fresh observation and user intent.

## Storage and privacy

Keep provider keys in current-user DPAPI or Credential Manager. Use dedicated scopes, never return key values in tool output, and keep state and logs separate with per-user ACLs. Require explicit captured scope and clear opt-in before uploading screenshots or selected text to a provider. Logs should retain action type, timestamps and redacted outcome without storing screen frames, credential text or raw prompt content by default. [Windows DPAPI](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata)
