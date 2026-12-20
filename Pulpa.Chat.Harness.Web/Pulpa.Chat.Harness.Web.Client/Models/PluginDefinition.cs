namespace Pulpa.Chat.Harness.Web.Client.Models;

public sealed class PluginDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconClass { get; set; } = "fa-solid fa-puzzle-piece";
    public string AccentClass { get; set; } = "text-indigo-400 bg-indigo-500/10 border-indigo-500/20";
    public string Category { get; set; } = "Productivity";
    public string? Badge { get; set; }
    public bool IsEnabled { get; set; }
}
