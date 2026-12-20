using Pulpa.Chat.Harness.Web.Client.Models;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public sealed record ChatStreamChunk(
    string TextDelta,
    CanvasArtifact? GeneratedArtifact = null
);

public interface IChatService
{
    IAsyncEnumerable<ChatStreamChunk> StreamResponseAsync(
        Conversation conversation,
        ChatMessage userMessage,
        IReadOnlyList<PluginDefinition> activePlugins,
        UserSettings settings,
        CancellationToken cancellationToken = default);
}
