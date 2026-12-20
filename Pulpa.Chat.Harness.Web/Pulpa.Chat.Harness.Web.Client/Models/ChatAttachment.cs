namespace Pulpa.Chat.Harness.Web.Client.Models;

public enum AttachmentKind
{
    File,
    Image,
    Code,
    Canvas
}

public sealed class ChatAttachment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string? PreviewDataUrl { get; set; }
    public string? TextSnippet { get; set; }
    public AttachmentKind Kind { get; set; } = AttachmentKind.File;

    public string FormattedSize
    {
        get
        {
            if (SizeBytes <= 0) return string.Empty;
            if (SizeBytes < 1024) return $"{SizeBytes} B";
            if (SizeBytes < 1024 * 1024) return $"{SizeBytes / 1024.0:F1} KB";
            return $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
        }
    }
}
