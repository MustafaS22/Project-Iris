# Security and privacy

| Data or authority | Boundary |
|---|---|
| Account and provider credentials | AccountService uses browser OAuth, PKCE and loopback state checks where applicable. Keychain protects local secrets. Native Windows stores provider credentials using current-user DPAPI. Windows MCP credentials are session-only. |
| Local data | Chat, notes, indexed text, memories, agent history and computer receipts can contain private data. Local JSON, SQLite and files rely on OS account and filesystem protections. Keychain credential storage does not encrypt these stores. Keep synthetic reproductions separate from user state. |
| Screen and native control | Screen Recording captures frames. Accessibility supports inspection and control. Check them separately. Screen sharing in computer tasks is opt-in. Use the intended window and apply excluded app and secure-field policy before observation or input. Use legitimate OS grant flows. |
| Files and app integrations | IrisStorageAccess, ComputerUseFiles and action policy use user-selected folders and containment checks. macOS privacy grants apply even with the direct-download App Sandbox disabled. Connector data has source-specific grants and enablement. Disable and remove sources through the app. |
| External services | Model requests can carry explicit attachments, selected history and relevant memories or source context. Optional frame sharing can include screen content. Fish Audio receives text through the shared voice service. Separate image, weather and connector services have their own request scopes. |
| Agents and MCP | Tool outputs, web content and file text are untrusted. Keep policy independent from the model. Review consequential or ambiguous actions and external calls per their active boundary. Keep stop, pause, foreground and stale observation protections. Do not replay ambiguous mutations after errors. |
| Logs and publications | OSLog records selected stages, timings, error codes and counts. The local task history stores objective and receipts and is clearable. Inspect diagnostics prior to sharing. Keep tokens, identifiable records, private signing material, certificate exports and deployment config out of Git. Monitor provider use via owner-controlled accounts. |

Review threats and evidence when adding an action or connector. Add denial, revocation, unexpected app, injection-like content and cancellation tests. Use dedicated fixtures and account data. Document privately how to configure production secret names and keys with the release owner. Public examples only describe the inputs.
