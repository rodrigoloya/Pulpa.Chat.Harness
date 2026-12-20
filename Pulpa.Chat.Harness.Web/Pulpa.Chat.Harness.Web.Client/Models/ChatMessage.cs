namespace Pulpa.Chat.Harness.Web.Client.Models;

public enum ChatRole
{
    User,
    Assistant,
    System
}

public sealed class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public ChatRole Role { get; set; } = ChatRole.User;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ChatAttachment> Attachments { get; set; } = [];
    public string? CanvasArtifactId { get; set; }
    public string? CanvasArtifactTitle { get; set; }
    public string ModelUsed { get; set; } = "Pulpa Pro";
    public bool IsStreaming { get; set; }
}
