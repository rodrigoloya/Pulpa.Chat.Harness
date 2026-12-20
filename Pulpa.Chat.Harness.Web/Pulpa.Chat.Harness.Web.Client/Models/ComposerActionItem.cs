namespace Pulpa.Chat.Harness.Web.Client.Models;

public enum ComposerActionType
{
    UploadFile,
    CreateCanvas,
    InsertCodeBlock,
    GeneratePdfReport,
    ManagePlugins
}

public sealed class ComposerActionItem
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconClass { get; set; } = string.Empty;
    public string IconAccentClass { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public ComposerActionType ActionType { get; set; }
}
