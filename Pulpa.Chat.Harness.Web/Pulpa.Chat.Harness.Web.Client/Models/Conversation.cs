namespace Pulpa.Chat.Harness.Web.Client.Models;

public sealed class Conversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Title { get; set; } = "New Chat";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsPinned { get; set; }
    public string ModelId { get; set; } = "pulpa-pro";
    public string? ActiveCanvasId { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
}
