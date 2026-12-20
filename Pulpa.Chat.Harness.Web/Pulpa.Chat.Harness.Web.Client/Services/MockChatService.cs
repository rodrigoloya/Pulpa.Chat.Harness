using System.Runtime.CompilerServices;
using Pulpa.Chat.Harness.Web.Client.Models;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public sealed class MockChatService : IChatService
{
    public async IAsyncEnumerable<ChatStreamChunk> StreamResponseAsync(
        Conversation conversation,
        ChatMessage userMessage,
        IReadOnlyList<PluginDefinition> activePlugins,
        UserSettings settings,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var prompt = userMessage.Content.Trim();
        var lower = prompt.ToLowerInvariant();

        var hasCanvasPlugin = activePlugins.Any(p => p.Id == "canvas-writer" && p.IsEnabled);
        var hasPdfPlugin = activePlugins.Any(p => p.Id == "pdf-studio" && p.IsEnabled);
        var wantsDocument =
            hasCanvasPlugin ||
            hasPdfPlugin ||
            lower.Contains("canvas") ||
            lower.Contains("document") ||
            lower.Contains("report") ||
            lower.Contains("pdf") ||
            lower.Contains("proposal") ||
            lower.Contains("draft") ||
            lower.Contains("spec");

        var wantsCode =
            lower.Contains("code") ||
            lower.Contains("blazor") ||
            lower.Contains("c#") ||
            lower.Contains("tailwind") ||
            lower.Contains("component") ||
            prompt.Contains("```");

        var (replyText, artifact) = BuildContextualReply(prompt, userMessage.Attachments, activePlugins, wantsDocument, wantsCode);

        // Initial subtle thinking pause
        await Task.Delay(260, cancellationToken);

        var tokens = TokenizeForStreaming(replyText);
        var delay = Math.Clamp(settings.StreamingDelayMs, 5, 120);

        for (var i = 0; i < tokens.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var isLast = i == tokens.Count - 1;
            yield return new ChatStreamChunk(tokens[i], isLast ? artifact : null);
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static (string Reply, CanvasArtifact? Artifact) BuildContextualReply(
        string prompt,
        IReadOnlyList<ChatAttachment> attachments,
        IReadOnlyList<PluginDefinition> activePlugins,
        bool wantsDocument,
        bool wantsCode)
    {
        var pluginSummary = activePlugins.Count > 0
            ? $"Active plugins used: **{string.Join(", ", activePlugins.Select(p => p.Name))}**.\n\n"
            : string.Empty;

        var attachmentSummary = attachments.Count > 0
            ? $"I inspected {attachments.Count} attached item(s) ({string.Join(", ", attachments.Select(a => $"`{a.Name}`"))}).\n\n"
            : string.Empty;

        if (wantsDocument)
        {
            var cleanTopic = string.IsNullOrWhiteSpace(prompt)
                ? "Executive Architecture Brief"
                : ExtractTitleFromPrompt(prompt);

            var artifact = new CanvasArtifact
            {
                Title = cleanTopic,
                Type = CanvasArtifactType.Report,
                UpdatedAt = DateTimeOffset.UtcNow,
                HtmlContent = $"""
                    <h2>Executive Overview</h2>
                    <p>This document synthesizes a structured plan and actionable recommendations for <strong>{System.Net.WebUtility.HtmlEncode(cleanTopic)}</strong>. You can refine any section directly inside the interactive Canvas editor or switch to the <em>PDF</em> tab for instant A4 preview and export.</p>
                    <h3>Key Objectives</h3>
                    <ul>
                        <li><strong>Responsive Experience:</strong> Deliver low-latency streaming interactions across Blazor Server and WebAssembly using Render Mode Auto.</li>
                        <li><strong>Modular Architecture:</strong> Decouple presentation components, reactive workspace state, and AI provider adapters.</li>
                        <li><strong>Document Workflow:</strong> Seamlessly move from conversational ideation to rich-text editing and PDF distribution.</li>
                    </ul>
                    <h3>Implementation Milestones</h3>
                    <ol>
                        <li>Finalize domain contracts and persistence boundaries.</li>
                        <li>Validate dark and light theme accessibility across desktop and mobile viewports.</li>
                        <li>Connect production LLM streaming endpoints via <code>IChatService</code>.</li>
                    </ol>
                    <blockquote>Tip: Edit any paragraph above using the formatting toolbar, then click <strong>Preview PDF</strong> to export a clean A4 deliverable.</blockquote>
                    """
            };

            var reply =
                $"{pluginSummary}{attachmentSummary}" +
                $"I have drafted **{artifact.Title}** and loaded it into the **Canvas** workspace.\n\n" +
                "Here is what is included:\n" +
                "- **Executive Overview** tailored to your request\n" +
                "- **Key Objectives** with clear architectural priorities\n" +
                "- **Implementation Milestones** ready for team review\n\n" +
                "Click the artifact card below (or look at the right panel) to edit the rich text or export it directly to **PDF**.";

            return (reply, artifact);
        }

        if (wantsCode)
        {
            var reply =
                $"{pluginSummary}{attachmentSummary}" +
                "Here is a clean, idiomatic pattern for streaming responses in **Blazor Render Mode Auto** while keeping UI components decoupled from your LLM transport:\n\n" +
                "```csharp\n" +
                "public interface IChatService\n" +
                "{\n" +
                "    IAsyncEnumerable<ChatStreamChunk> StreamResponseAsync(\n" +
                "        Conversation conversation,\n" +
                "        ChatMessage userMessage,\n" +
                "        CancellationToken cancellationToken = default);\n" +
                "}\n" +
                "```\n\n" +
                "### Why this works seamlessly in `InteractiveAuto`\n" +
                "- **First visit (Interactive Server):** Tokens stream directly over SignalR with zero WebAssembly startup wait.\n" +
                "- **Subsequent visits (Interactive WebAssembly):** The exact same Razor components hydrate locally in the browser while background API calls stream via `HttpClient`.\n" +
                "- **Actionable tip:** You can click **Open in Canvas** below any assistant message to turn it into an editable document or export it as a **PDF**.";

            return (reply, null);
        }

        var generalReply =
            $"{pluginSummary}{attachmentSummary}" +
            $"Here is a concise breakdown for **\"{(prompt.Length > 70 ? prompt[..70] + "..." : prompt)}\"**:\n\n" +
            "1. **Clarify the core outcome:** Break the problem into small, verifiable milestones so each iteration delivers visible value.\n" +
            "2. **Leverage the workspace tools:** Use the **`+`** button in the composer to attach files, insert code snippets, toggle plugins, or spin up a live **Canvas** document.\n" +
            "3. **Export when ready:** Open the right details panel at any time to edit rich text with **Blazorise RichTextEdit** or generate a polished A4 **PDF**.\n\n" +
            "Would you like me to turn this into an editable **Canvas document** or dive deeper into a specific section?";

        return (generalReply, null);
    }

    private static string ExtractTitleFromPrompt(string prompt)
    {
        var cleaned = prompt
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();

        if (cleaned.Length <= 48)
        {
            return char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
        }

        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(7);
        return string.Join(' ', words) + "...";
    }

    private static List<string> TokenizeForStreaming(string text)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();

        foreach (var ch in text)
        {
            current.Append(ch);
            if (ch is ' ' or '\n')
            {
                result.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            result.Add(current.ToString());
        }

        return result;
    }
}
