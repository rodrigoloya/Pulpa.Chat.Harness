namespace Pulpa.Chat.Harness.Web.Client.Models;

public enum CanvasArtifactType
{
    Document,
    TechnicalSpec,
    Report
}

public sealed class CanvasArtifact
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "Untitled Document";
    public string HtmlContent { get; set; } = "<p>Start writing or generate content from the chat...</p>";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public CanvasArtifactType Type { get; set; } = CanvasArtifactType.Document;
}
