import Foundation
import Security
import SwiftUI

/// Ollama Cloud as an Iris AI provider. A free Ollama account includes limited
/// cloud usage; Pro and Max raise the limits. The API key stays in this Mac's Keychain.
enum OllamaKeyVault {
    private static let query: [String: Any] = [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: "com.projectiris.ollama", kSecAttrAccount as String: "api-key"]

    static func validate(_ raw: String) throws -> String {
        let key = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard key.count >= 20, key.allSatisfy({ $0.isASCII && !$0.isWhitespace }) else {
            throw IrisFailure.message("Paste an API key from ollama.com/settings/keys.")
        }
        return key
    }
    static func read() throws -> String? {
        var request = query
        request[kSecReturnData as String] = true; request[kSecMatchLimit as String] = kSecMatchLimitOne
        var result: CFTypeRef?
        let status = SecItemCopyMatching(request as CFDictionary, &result)
        if status == errSecItemNotFound { return nil }
        guard status == errSecSuccess, let data = result as? Data, let key = String(data: data, encoding: .utf8) else {
            throw IrisFailure.message("The Ollama API key couldn't be read from Keychain (\(status)).")
        }
        return key
    }
    static func readAsync() async throws -> String? { try await Task.detached(priority: .userInitiated) { try read() }.value }
    static func save(_ raw: String) throws {
        let data = Data(try validate(raw).utf8)
        let update = SecItemUpdate(query as CFDictionary, [kSecValueData as String: data] as CFDictionary)
        if update == errSecItemNotFound {
            var add = query
            add[kSecValueData as String] = data
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
            let status = SecItemAdd(add as CFDictionary, nil)
            guard status == errSecSuccess else { throw IrisFailure.message("The Ollama API key couldn't be saved securely (\(status)).") }
            return
        }
        guard update == errSecSuccess else { throw IrisFailure.message("The Ollama API key couldn't be updated securely (\(update)).") }
    }
    static func delete() throws {
        let status = SecItemDelete(query as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound else { throw IrisFailure.message("The Ollama API key couldn't be removed (\(status)).") }
    }
}

/// Ollama Cloud speaks the OpenAI chat format, so it reuses ModelService with a bearer key.
@MainActor
enum OllamaCloudService {
    static let server = "https://ollama.com/v1"
    /// Works on the free tier; listed first so Iris picks it when no model is chosen.
    static let defaultModel = "gpt-oss:20b"

    static func models() async throws -> [String] {
        let ids = try await ModelService.models(server: server, token: try await apiKey())
        return ids.contains(defaultModel) ? [defaultModel] + ids.filter { $0 != defaultModel } : ids
    }
    static func answer(model: String, messages: [ChatMessage], context: String, skill: String, personality: IrisPersonality, images: [ModelImage], liveData: String, onPartial: (@MainActor (String) -> Void)?, draftInstruction: String?, outputLimit: Int?, session: URLSession) async throws -> String {
        // Cloud models think before answering; reasoning tokens count toward the limit.
        try await ModelService.answer(server: server, model: model, messages: messages, context: context, role: .everyday, skill: skill, personality: personality, images: images, liveData: liveData, onPartial: onPartial, draftInstruction: draftInstruction, outputLimit: max(outputLimit ?? 0, 8000), session: session, token: try await apiKey())
    }
    private static func apiKey() async throws -> String {
        guard let key = try await OllamaKeyVault.readAsync() else { throw IrisFailure.message("Connect Ollama Cloud with an API key in Settings → AI first.") }
        return key
    }
}

/// Settings → AI panel for connecting Ollama Cloud with an API key.
struct OllamaConnectionView: View {
    @ObservedObject var iris: IrisOrchestrator
    @State private var draft = ""
    @State private var suffix: String?
    @State private var replacing = false
    @State private var confirmDisconnect = false
    @State private var status = "Checking Keychain…"

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text("Connect a free Ollama account with an API key. Free accounts include limited cloud usage; Ollama Pro raises the limits. Some larger models need Pro.").font(.system(size: 12)).foregroundStyle(.secondary)
            if let suffix, !replacing {
                HStack {
                    Label("API key ending " + suffix, systemImage: "key.fill").font(.system(size: 12, weight: .medium))
                    Spacer()
                    Button("Replace key") { replacing = true }
                    Button("Disconnect") { confirmDisconnect = true }
                }
            } else {
                SecureField("Ollama API key", text: $draft).textFieldStyle(IrisTextFieldStyle()).onSubmit(connect)
                HStack {
                    Button("Connect Ollama") { connect() }.buttonStyle(IrisActionStyle(primary: true)).disabled(draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
                    if replacing { Button("Cancel") { replacing = false; draft = "" } }
                    Link("Get a free API key", destination: URL(string: "https://ollama.com/settings/keys")!).font(.system(size: 12))
                }
            }
            Text(status).font(.caption).foregroundStyle(.secondary).textSelection(.enabled)
        }
        .task {
            do { let key = try await OllamaKeyVault.readAsync(); suffix = key.map { String($0.suffix(4)) }; status = key == nil ? "Not connected" : "Saved in this Mac’s Keychain" }
            catch { status = error.localizedDescription }
        }
        .alert("Disconnect Ollama Cloud?", isPresented: $confirmDisconnect) {
            Button("Cancel", role: .cancel) {}
            Button("Disconnect", role: .destructive) {
                do { try OllamaKeyVault.delete(); suffix = nil; status = "Disconnected on this Mac"; iris.providerChanged() }
                catch { iris.error = error.localizedDescription }
            }
        } message: { Text("The API key is removed from this Mac. You can also delete it at ollama.com/settings/keys.") }
    }

    private func connect() {
        do {
            try OllamaKeyVault.save(draft)
            suffix = String(draft.trimmingCharacters(in: .whitespacesAndNewlines).suffix(4))
            draft = ""; replacing = false; status = "Saved in this Mac’s Keychain"
            iris.providerChanged()
        } catch { status = error.localizedDescription }
    }
}
