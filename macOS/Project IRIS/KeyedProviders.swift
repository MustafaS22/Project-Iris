import Foundation
import Security
import SwiftUI
import AppKit

/// Cloud providers that speak the OpenAI chat format with a bearer key:
/// Ollama Cloud, Groq and OpenRouter. They reuse ModelService. Keys stay in this Mac's Keychain.
struct KeyedProvider {
    let source: KnowledgeSource
    let server: String
    let preferredModel: String
    let keychainService: String
    let keysURL: URL
    let summary: String
    /// OpenRouter supports signing in with an account (OAuth PKCE) instead of pasting a key.
    var signIn: Bool = false
    /// Listed first so Iris picks them when no model is chosen.
    var preferredModelSuffix: String? = nil

    static func forSource(_ source: KnowledgeSource) -> KeyedProvider? { all.first { $0.source == source } }
    static let all: [KeyedProvider] = [
        .init(source: .ollama, server: "https://ollama.com/v1", preferredModel: "gpt-oss:20b", keychainService: "com.projectiris.ollama",
              keysURL: URL(string: "https://ollama.com/settings/keys")!,
              summary: "Connect an Ollama account with an API key. Cloud usage is limited on free accounts, and many models need Ollama Pro."),
        .init(source: .groq, server: "https://api.groq.com/openai/v1", preferredModel: "openai/gpt-oss-120b", keychainService: "com.projectiris.groq",
              keysURL: URL(string: "https://console.groq.com/keys")!,
              summary: "Groq has a free plan with per-minute and daily limits. Groq doesn't offer account sign-in for other apps, so connect with a free API key."),
        .init(source: .openRouter, server: "https://openrouter.ai/api/v1", preferredModel: "google/gemma-4-31b-it:free", keychainService: "com.projectiris.openrouter",
              keysURL: URL(string: "https://openrouter.ai/settings/keys")!,
              summary: "Sign in with your OpenRouter account. Models ending in “:free” cost nothing, with daily limits; other models use your OpenRouter credits.",
              signIn: true, preferredModelSuffix: ":free")
    ]

    // MARK: Keychain
    private var query: [String: Any] { [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: keychainService, kSecAttrAccount as String: "api-key"] }
    func readKey() throws -> String? {
        var request = query
        request[kSecReturnData as String] = true; request[kSecMatchLimit as String] = kSecMatchLimitOne
        var result: CFTypeRef?
        let status = SecItemCopyMatching(request as CFDictionary, &result)
        if status == errSecItemNotFound { return nil }
        guard status == errSecSuccess, let data = result as? Data, let key = String(data: data, encoding: .utf8) else {
            throw IrisFailure.message("The \(source.rawValue) key couldn't be read from Keychain (\(status)).")
        }
        return key
    }
    func readKeyAsync() async throws -> String? { let provider = self; return try await Task.detached(priority: .userInitiated) { try provider.readKey() }.value }
    func saveKey(_ raw: String) throws {
        let key = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard key.count >= 20, key.allSatisfy({ $0.isASCII && !$0.isWhitespace }) else { throw IrisFailure.message("Paste a \(source.rawValue) API key.") }
        let data = Data(key.utf8)
        let update = SecItemUpdate(query as CFDictionary, [kSecValueData as String: data] as CFDictionary)
        if update == errSecItemNotFound {
            var add = query
            add[kSecValueData as String] = data
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
            let status = SecItemAdd(add as CFDictionary, nil)
            guard status == errSecSuccess else { throw IrisFailure.message("The \(source.rawValue) key couldn't be saved securely (\(status)).") }
            return
        }
        guard update == errSecSuccess else { throw IrisFailure.message("The \(source.rawValue) key couldn't be updated securely (\(update)).") }
    }
    func deleteKey() throws {
        let status = SecItemDelete(query as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound else { throw IrisFailure.message("The \(source.rawValue) key couldn't be removed (\(status)).") }
    }

    // MARK: Requests
    @MainActor func models() async throws -> [String] {
        let ids = try await ModelService.models(server: server, token: try await apiKey())
        let preferred = ids.contains(preferredModel) ? [preferredModel] : []
        let favoured = preferredModelSuffix.map { suffix in ids.filter { $0.hasSuffix(suffix) && $0 != preferredModel } } ?? []
        return preferred + favoured + ids.filter { !preferred.contains($0) && !favoured.contains($0) }
    }
    @MainActor func answer(model: String, messages: [ChatMessage], context: String, skill: String, personality: IrisPersonality, images: [ModelImage], liveData: String, onPartial: (@MainActor (String) -> Void)?, draftInstruction: String?, outputLimit: Int?, session: URLSession) async throws -> String {
        // Many of these models reason before answering; reasoning tokens count toward the limit.
        try await ModelService.answer(server: server, model: model, messages: messages, context: context, role: .everyday, skill: skill, personality: personality, images: images, liveData: liveData, onPartial: onPartial, draftInstruction: draftInstruction, outputLimit: max(outputLimit ?? 0, 8000), session: session, token: try await apiKey(), providerName: source.rawValue)
    }
    private func apiKey() async throws -> String {
        guard let key = try await readKeyAsync() else { throw IrisFailure.message("Connect \(source.rawValue) in Settings → AI first.") }
        return key
    }

    // MARK: OpenRouter sign-in (OAuth PKCE, loopback callback)
    @MainActor func signInWithBrowser() async throws {
        let verifier = OAuthSecurity.random(), state = OAuthSecurity.random()
        let callback = OAuthCallback()
        defer { callback.cancel() }
        // OpenRouter accepts localhost callbacks on any port; the listener binds IPv4 loopback.
        let loopback = try await callback.begin(state: state)
        var redirect = URLComponents(url: loopback, resolvingAgainstBaseURL: false)!; redirect.host = "localhost"
        var authorize = URLComponents(string: "https://openrouter.ai/auth")!
        authorize.queryItems = [.init(name: "callback_url", value: redirect.string), .init(name: "code_challenge", value: OAuthSecurity.challenge(verifier)),
                                .init(name: "code_challenge_method", value: "S256"), .init(name: "state", value: state)]
        guard let url = authorize.url, NSWorkspace.shared.open(url) else { throw IrisFailure.message("Iris couldn't open your browser for OpenRouter sign-in.") }
        let values = try await callback.wait()
        guard let code = values["code"], !code.isEmpty else { throw IrisFailure.message("OpenRouter sign-in was cancelled.") }
        var exchange = URLRequest(url: URL(string: "https://openrouter.ai/api/v1/auth/keys")!)
        exchange.httpMethod = "POST"; exchange.setValue("application/json", forHTTPHeaderField: "Content-Type")
        exchange.httpBody = try JSONSerialization.data(withJSONObject: ["code": code, "code_verifier": verifier, "code_challenge_method": "S256"])
        let (data, response) = try await URLSession.shared.data(for: exchange)
        guard (response as? HTTPURLResponse)?.statusCode == 200, let key = (try JSONSerialization.jsonObject(with: data) as? [String: Any])?["key"] as? String else {
            throw IrisFailure.message("OpenRouter didn't complete the sign-in (HTTP \((response as? HTTPURLResponse)?.statusCode ?? 0)). Try again.")
        }
        try saveKey(key)
    }
}

/// Settings → AI panel for a keyed provider, with account sign-in where the provider offers it.
struct KeyedProviderConnectionView: View {
    let provider: KeyedProvider
    @ObservedObject var iris: IrisOrchestrator
    @State private var draft = ""
    @State private var suffix: String?
    @State private var replacing = false
    @State private var showKeyField = false
    @State private var signingIn: Task<Void, Never>?
    @State private var confirmDisconnect = false
    @State private var status = "Checking Keychain…"

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text(provider.summary).font(.system(size: 12)).foregroundStyle(.secondary)
            if let suffix, !replacing {
                HStack {
                    Label((provider.signIn ? "Connected · key ending " : "API key ending ") + suffix, systemImage: "checkmark.seal.fill").font(.system(size: 12, weight: .medium))
                    Spacer()
                    Button(provider.signIn ? "Reconnect" : "Replace key") { replacing = true }
                    Button("Disconnect") { confirmDisconnect = true }
                }
            } else {
                if provider.signIn {
                    HStack {
                        if signingIn != nil { ProgressView().controlSize(.small); Button("Cancel sign-in") { signingIn?.cancel() } }
                        else { Button("Continue with \(provider.source.rawValue)") { signIn() }.buttonStyle(IrisActionStyle(primary: true)) }
                        if replacing { Button("Cancel") { replacing = false } }
                    }
                    DisclosureGroup("Use an API key instead", isExpanded: $showKeyField) { keyEntry.padding(.top, 6) }.font(.system(size: 12))
                } else { keyEntry }
            }
            Text(status).font(.caption).foregroundStyle(.secondary).textSelection(.enabled)
        }
        .task(id: provider.source) {
            do { let key = try await provider.readKeyAsync(); suffix = key.map { String($0.suffix(4)) }; status = key == nil ? "Not connected" : "Saved in this Mac’s Keychain" }
            catch { status = error.localizedDescription }
        }
        .alert("Disconnect \(provider.source.rawValue)?", isPresented: $confirmDisconnect) {
            Button("Cancel", role: .cancel) {}
            Button("Disconnect", role: .destructive) {
                do { try provider.deleteKey(); suffix = nil; status = "Disconnected on this Mac"; iris.providerChanged() }
                catch { iris.error = error.localizedDescription }
            }
        } message: { Text("The key is removed from this Mac. You can also revoke it in your \(provider.source.rawValue) account.") }
    }

    private var keyEntry: some View {
        VStack(alignment: .leading, spacing: 8) {
            SecureField("\(provider.source.rawValue) API key", text: $draft).textFieldStyle(IrisTextFieldStyle()).onSubmit(connect)
            HStack {
                Button("Connect") { connect() }.buttonStyle(IrisActionStyle(primary: !provider.signIn)).disabled(draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
                if replacing && !provider.signIn { Button("Cancel") { replacing = false; draft = "" } }
                Link("Get an API key", destination: provider.keysURL).font(.system(size: 12))
            }
        }
    }
    private func connected(_ key: String) {
        suffix = String(key.trimmingCharacters(in: .whitespacesAndNewlines).suffix(4))
        draft = ""; replacing = false; showKeyField = false; status = "Saved in this Mac’s Keychain"
        iris.providerChanged()
    }
    private func connect() {
        do { try provider.saveKey(draft); connected(draft) } catch { status = error.localizedDescription }
    }
    private func signIn() {
        status = "Finish signing in in your browser…"
        signingIn = Task {
            defer { signingIn = nil }
            do { try await provider.signInWithBrowser(); if let key = try provider.readKey() { connected(key) } }
            catch is CancellationError { status = "Sign-in cancelled" }
            catch { status = error.localizedDescription }
        }
    }
}
