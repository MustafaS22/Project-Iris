import Foundation
import Security
import SwiftUI

/// Anthropic Claude as an Iris AI provider.
///
/// Anthropic does not offer third-party apps a "Sign in with Claude" flow, and a Claude
/// Pro/Max chat plan cannot power other apps. Iris therefore connects Claude with a
/// Claude Console API key, which is billed to the user's Console organization.
/// The key is kept only in this Mac's Keychain.
enum ClaudeKeyVault {
    private static let service = "com.projectiris.claude"
    private static let account = "api-key"
    private static var query: [String: Any] {
        [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service, kSecAttrAccount as String: account]
    }

    /// Accepts only standard Console API keys. Admin keys and Claude Code subscription
    /// tokens are rejected: neither may be used to power Iris.
    static func validate(_ raw: String) throws -> String {
        let key = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard key.hasPrefix("sk-ant-api"), key.count >= 40, key.allSatisfy({ $0.isASCII && !$0.isWhitespace }) else {
            throw IrisFailure.message("Paste a Claude API key from platform.claude.com/settings/keys. It starts with sk-ant-api.")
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
            throw IrisFailure.message("The Claude API key couldn't be read from Keychain (\(status)).")
        }
        return key
    }
    /// Keychain may wait for macOS authorization. Never make the UI wait synchronously.
    static func readAsync() async throws -> String? {
        try await Task.detached(priority: .userInitiated) { try read() }.value
    }
    static func save(_ raw: String) throws {
        let data = Data(try validate(raw).utf8)
        let update = SecItemUpdate(query as CFDictionary, [kSecValueData as String: data] as CFDictionary)
        if update == errSecItemNotFound {
            var add = query
            add[kSecValueData as String] = data
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
            let status = SecItemAdd(add as CFDictionary, nil)
            guard status == errSecSuccess else { throw IrisFailure.message("The Claude API key couldn't be saved securely (\(status)).") }
            return
        }
        guard update == errSecSuccess else { throw IrisFailure.message("The Claude API key couldn't be updated securely (\(update)).") }
    }
    static func delete() throws {
        let status = SecItemDelete(query as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound else { throw IrisFailure.message("The Claude API key couldn't be removed (\(status)).") }
    }
}

/// Raw HTTP client for the Claude Messages API (Swift has no official Anthropic SDK).
@MainActor
enum ClaudeModelService {
    static let defaultModel = "claude-opus-5-5"
    private static let apiVersion = "2026-10-21"
    private static let fallbackBeta = "server-side-fallback-2026-07-01"
    /// Models that accept server-side refusal fallbacks.
    private static let fallbackModels: Set<String> = ["claude-fable-5-2", "claude-fable-5-1", "claude-opus-5-5", "claude-opus-5", "claude-sonnet-5-5"]
    private static let imageTypes: Set<String> = ["image/jpeg", "image/png", "image/gif", "image/webp"]

    /// Lists the models this key can use. Free: sends no prompt.
    static func models(session: URLSession = .shared) async throws -> [String] {
        let key = try await apiKey()
        let (data, response) = try await session.data(for: request(url: URL(string: "https://api.anthropic.com/v1/models?limit=1000")!, key: key))
        try check(response, body: data)
        guard let object = try JSONSerialization.jsonObject(with: data) as? [String: Any], let models = object["data"] as? [[String: Any]] else {
            throw IrisFailure.message("Claude returned an invalid model catalog.")
        }
        let ids = models.compactMap { $0["id"] as? String }
        // Iris picks the first listed model when none is chosen: lead with the default.
        return ids.contains(defaultModel) ? [defaultModel] + ids.filter { $0 != defaultModel } : ids
    }

    static func answer(model: String, instruction: String, messages: [ChatMessage], images: [ModelImage], outputLimit: Int?, onPartial: (@MainActor (String) -> Void)?, session: URLSession = .shared) async throws -> String {
        let key = try await apiKey()
        let identifier = model.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !identifier.isEmpty, identifier.allSatisfy({ $0.isLetter || $0.isNumber || $0 == "-" || $0 == "." || $0 == "_" }) else {
            throw IrisFailure.message("Choose a Claude model from the catalog.")
        }
        guard images.allSatisfy({ imageTypes.contains($0.mimeType) }) else {
            throw IrisFailure.message("Claude accepts JPEG, PNG, GIF and WebP images.")
        }
        var body: [String: Any] = [
            "model": identifier,
            // Thinking tokens count toward max_tokens, so short caps get headroom.
            "max_tokens": outputLimit.map { max($0, 8000) } ?? 64000,
            "system": instruction,
            "messages": payload(messages, images: images),
            "stream": true
        ]
        let fallbacks = fallbackModels.contains(identifier)
        if fallbacks { body["fallbacks"] = "default" }
        var req = try request(url: URL(string: "https://api.anthropic.com/v1/messages")!, key: key, body: body)
        if fallbacks { req.setValue(fallbackBeta, forHTTPHeaderField: "anthropic-beta") }
        let (bytes, response) = try await session.bytes(for: req)
        if let http = response as? HTTPURLResponse, !(200..<300).contains(http.statusCode) {
            var data = Data()
            for try await byte in bytes { data.append(byte); if data.count > 16_000 { break } }
            try check(response, body: data)
        }
        onPartial?("")
        var text = "", stopReason: String?, completed = false
        for try await line in bytes.lines {
            try Task.checkCancellation()
            guard line.hasPrefix("data:"),
                  let event = try? JSONSerialization.jsonObject(with: Data(line.dropFirst(5).trimmingCharacters(in: .whitespaces).utf8)) as? [String: Any] else { continue }
            switch event["type"] as? String {
            case "content_block_start":
                // A mid-stream fallback: the declined model's partial text must not be shown.
                if (event["content_block"] as? [String: Any])?["type"] as? String == "fallback" { text = ""; onPartial?("") }
            case "content_block_delta":
                if let delta = event["delta"] as? [String: Any], delta["type"] as? String == "text_delta", let piece = delta["text"] as? String {
                    text += piece; onPartial?(text)
                }
            case "message_delta":
                if let reason = (event["delta"] as? [String: Any])?["stop_reason"] as? String { stopReason = reason }
            case "message_stop":
                completed = true
            case "error":
                let message = (event["error"] as? [String: Any])?["message"] as? String
                throw IrisFailure.message("Claude interrupted the response" + (message.map { ": " + $0 } ?? "."))
            default: break
            }
            guard text.utf8.count < 500_000 else { throw IrisFailure.message("The response exceeded the size limit.") }
            if completed { break }
        }
        switch stopReason {
        case "refusal": throw IrisFailure.message("Claude declined this request. Rephrase it, or choose another model in Settings → AI.")
        case "max_tokens": throw IrisFailure.message("Claude reached its output limit before finishing.")
        default: break
        }
        guard completed, !text.isEmpty else { throw IrisFailure.message("The response stream ended early. Partial text was kept; try again.") }
        return text
    }

    /// Claude needs a conversation that starts with the user and alternates roles.
    private static func payload(_ messages: [ChatMessage], images: [ModelImage]) -> [[String: Any]] {
        var turns: [(role: String, text: String)] = []
        for message in messages.suffix(16) {
            let role = message.role == "assistant" ? "assistant" : "user"
            let text = String((role == "assistant" ? ResponsePresentation.visibleText(message.text) : message.text).prefix(12000))
            guard !text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else { continue }
            if turns.isEmpty && role == "assistant" { continue }
            if turns.last?.role == role { turns[turns.count - 1].text += "\n\n" + text } else { turns.append((role, text)) }
        }
        if turns.isEmpty { turns = [("user", "Hello")] }
        let lastUser = turns.lastIndex { $0.role == "user" }
        return turns.enumerated().map { index, turn in
            guard index == lastUser, !images.isEmpty else { return ["role": turn.role, "content": turn.text] }
            let blocks: [[String: Any]] = images.map { ["type": "image", "source": ["type": "base64", "media_type": $0.mimeType, "data": $0.data.base64EncodedString()]] }
            return ["role": turn.role, "content": blocks + [["type": "text", "text": turn.text]]]
        }
    }
    private static func apiKey() async throws -> String {
        guard let key = try await ClaudeKeyVault.readAsync() else { throw IrisFailure.message("Connect Claude with an API key in Settings → AI first.") }
        try Task.checkCancellation()
        return key
    }
    private static func request(url: URL, key: String, body: [String: Any]? = nil) throws -> URLRequest {
        var request = URLRequest(url: url)
        request.setValue(key, forHTTPHeaderField: "x-api-key")
        request.setValue(apiVersion, forHTTPHeaderField: "anthropic-version")
        if let body {
            request.httpMethod = "POST"
            request.setValue("application/json", forHTTPHeaderField: "Content-Type")
            request.httpBody = try JSONSerialization.data(withJSONObject: body)
        }
        return request
    }
    private static func check(_ response: URLResponse, body: Data) throws {
        guard let http = response as? HTTPURLResponse else { throw IrisFailure.message("Claude returned an invalid response.") }
        guard !(200..<300).contains(http.statusCode) else { return }
        let detail = ((try? JSONSerialization.jsonObject(with: body) as? [String: Any])?["error"] as? [String: Any])?["message"] as? String
        switch http.statusCode {
        case 401: throw IrisFailure.message("Claude rejected the API key. Replace it in Settings → AI.")
        case 403: throw IrisFailure.message("This Claude API key isn't allowed to do that" + (detail.map { ": " + $0 } ?? "."))
        case 429: throw IrisFailure.message("Claude is rate limiting this key. Wait a moment and try again.")
        case 529: throw IrisFailure.message("Claude is temporarily overloaded. Try again shortly.")
        default: throw IrisFailure.message("Claude rejected the request (HTTP \(http.statusCode))" + (detail.map { ": " + $0 } ?? "."))
        }
    }
}

/// Settings → AI panel for connecting Claude with an API key.
struct ClaudeConnectionView: View {
    @ObservedObject var iris: IrisOrchestrator
    @State private var draft = ""
    @State private var suffix: String?
    @State private var replacing = false
    @State private var confirmDisconnect = false
    @State private var status = "Checking Keychain…"

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text("Connect Claude with an API key from your Claude Console account. Usage is billed to that Console organization. A Claude Pro or Max chat plan can't power other apps.").font(.system(size: 12)).foregroundStyle(.secondary)
            if let suffix, !replacing {
                HStack {
                    Label("API key ending " + suffix, systemImage: "key.fill").font(.system(size: 12, weight: .medium))
                    Spacer()
                    Button("Replace key") { replacing = true }
                    Button("Disconnect") { confirmDisconnect = true }
                }
            } else {
                SecureField("Claude API key · sk-ant-api…", text: $draft).textFieldStyle(IrisTextFieldStyle()).onSubmit(connect)
                HStack {
                    Button("Connect Claude") { connect() }.buttonStyle(IrisActionStyle(primary: true)).disabled(draft.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
                    if replacing { Button("Cancel") { replacing = false; draft = "" } }
                    Link("Get an API key", destination: URL(string: "https://platform.claude.com/settings/keys")!).font(.system(size: 12))
                }
            }
            Text(status).font(.caption).foregroundStyle(.secondary).textSelection(.enabled)
        }
        .task { await load() }
        .alert("Disconnect Claude?", isPresented: $confirmDisconnect) {
            Button("Cancel", role: .cancel) {}
            Button("Disconnect", role: .destructive) {
                do { try ClaudeKeyVault.delete(); suffix = nil; status = "Disconnected on this Mac"; iris.providerChanged() }
                catch { iris.error = error.localizedDescription }
            }
        } message: { Text("The API key is removed from this Mac. You can also revoke it at platform.claude.com.") }
    }

    private func load() async {
        do {
            let key = try await ClaudeKeyVault.readAsync()
            suffix = key.map { String($0.suffix(4)) }
            status = key == nil ? "Not connected" : "Saved in this Mac’s Keychain"
        } catch { status = error.localizedDescription }
    }
    private func connect() {
        do {
            try ClaudeKeyVault.save(draft)
            suffix = String(draft.trimmingCharacters(in: .whitespacesAndNewlines).suffix(4))
            draft = ""; replacing = false; status = "Saved in this Mac’s Keychain"
            iris.providerChanged()
        } catch { status = error.localizedDescription }
    }
}
