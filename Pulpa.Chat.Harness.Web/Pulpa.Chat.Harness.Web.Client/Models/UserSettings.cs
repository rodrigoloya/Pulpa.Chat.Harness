namespace Pulpa.Chat.Harness.Web.Client.Models;

public sealed class UserSettings
{
    public bool IsDarkMode { get; set; } = true;
    public string DefaultModel { get; set; } = "pulpa-pro";
    public string SystemPrompt { get; set; } = "You are Pulpa, a concise, thoughtful AI workspace assistant.";
    public int StreamingDelayMs { get; set; } = 20;
    public bool AutoOpenCanvasOnArtifact { get; set; } = true;
    public string PdfOrientation { get; set; } = "portrait";
}
