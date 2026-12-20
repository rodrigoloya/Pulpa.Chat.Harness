using Microsoft.JSInterop;
using Pulpa.Chat.Harness.Web.Client.Models;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public enum RightPanelTab
{
    Canvas,
    Pdf,
    Details
}

public sealed record ModelOption(string Id, string Name, string Tagline, string Badge);

public sealed class ChatStateService(
    IChatService chatService,
    IStorageService storageService,
    IJSRuntime jsRuntime)
{
    private const string ConversationsKey = "pulpa.conversations.v1";
    private const string ArtifactsKey = "pulpa.artifacts.v1";
    private const string PluginsKey = "pulpa.plugins.v1";
    private const string SettingsKey = "pulpa.settings.v1";

    private CancellationTokenSource? _streamCts;
    private bool _isInitialized;

    public event Action? OnChange;

    public List<Conversation> Conversations { get; private set; } = [];
    public List<CanvasArtifact> Artifacts { get; private set; } = [];
    public List<PluginDefinition> Plugins { get; private set; } = CreateDefaultPlugins();
    public List<ComposerActionItem> ComposerActions { get; } = CreateDefaultComposerActions();
    public List<ModelOption> AvailableModels { get; } =
    [
        new("pulpa-pro", "Pulpa Pro 2.5", "Deep reasoning, coding & structured analysis", "Default"),
        new("pulpa-fast", "Pulpa Flash", "Ultra-low latency everyday responses", "Fast"),
        new("pulpa-canvas", "Pulpa Studio", "Optimized for long-form writing & PDF briefs", "Docs")
    ];

    public UserSettings Settings { get; private set; } = new();
    public Conversation ActiveConversation { get; private set; } = new();

    public bool IsLeftSidebarCollapsed { get; private set; }
    public bool IsMobileLeftDrawerOpen { get; private set; }
    public bool IsRightPanelOpen { get; private set; }
    public RightPanelTab ActiveRightTab { get; private set; } = RightPanelTab.Canvas;

    public bool IsPluginsModalOpen { get; private set; }
    public bool IsSettingsModalOpen { get; private set; }
    public bool IsStreaming { get; private set; }

    public string SearchQuery { get; private set; } = string.Empty;
    public string ComposerDraft { get; set; } = string.Empty;
    public List<ChatAttachment> PendingAttachments { get; } = [];

    public IReadOnlyList<PluginDefinition> EnabledPlugins =>
        Plugins.Where(p => p.IsEnabled).ToList();

    public ModelOption CurrentModel =>
        AvailableModels.FirstOrDefault(m => m.Id == ActiveConversation.ModelId)
        ?? AvailableModels[0];

    public CanvasArtifact ActiveCanvas
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ActiveConversation.ActiveCanvasId))
            {
                var found = Artifacts.FirstOrDefault(a => a.Id == ActiveConversation.ActiveCanvasId);
                if (found is not null)
                {
                    return found;
                }
            }

            if (Artifacts.Count == 0)
            {
                var initial = new CanvasArtifact
                {
                    Title = "Workspace Notes",
                    HtmlContent = "<h2>Workspace Notes</h2><p>Use this interactive <strong>Canvas</strong> to draft documents, refine assistant responses, or export a formatted <strong>A4 PDF</strong>.</p><ul><li>Format headings, lists, quotes, and code blocks</li><li>Send your draft back into the conversation</li><li>Switch to the <em>PDF</em> tab for live print &amp; download preview</li></ul>"
                };
                Artifacts.Add(initial);
                ActiveConversation.ActiveCanvasId = initial.Id;
                return initial;
            }

            return Artifacts[0];
        }
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        var savedSettings = await storageService.GetAsync<UserSettings>(SettingsKey);
        if (savedSettings is not null)
        {
            Settings = savedSettings;
        }

        await ApplyThemeToDomAsync();

        var savedPlugins = await storageService.GetAsync<List<PluginDefinition>>(PluginsKey);
        if (savedPlugins is { Count: > 0 })
        {
            Plugins = savedPlugins;
        }

        var savedArtifacts = await storageService.GetAsync<List<CanvasArtifact>>(ArtifactsKey);
        if (savedArtifacts is { Count: > 0 })
        {
            Artifacts = savedArtifacts;
        }

        var savedConversations = await storageService.GetAsync<List<Conversation>>(ConversationsKey);
        if (savedConversations is { Count: > 0 })
        {
            Conversations = savedConversations;
            foreach (var msg in Conversations.SelectMany(c => c.Messages))
            {
                msg.IsStreaming = false;
            }
            ActiveConversation = Conversations
                .OrderByDescending(c => c.UpdatedAt)
                .First();
        }
        else
        {
            StartNewConversation(persist: false);
        }

        NotifyStateChanged();
    }

    public void StartNewConversation(bool persist = true)
    {
        StopStreaming();

        // Reuse current empty conversation if it has no messages yet
        if (ActiveConversation.Messages.Count == 0 && Conversations.Contains(ActiveConversation))
        {
            IsMobileLeftDrawerOpen = false;
            NotifyStateChanged();
            return;
        }

        var existingEmpty = Conversations.FirstOrDefault(c => c.Messages.Count == 0);
        if (existingEmpty is not null)
        {
            ActiveConversation = existingEmpty;
            IsMobileLeftDrawerOpen = false;
            NotifyStateChanged();
            return;
        }

        var conversation = new Conversation
        {
            Title = "New Chat",
            ModelId = Settings.DefaultModel,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        Conversations.Insert(0, conversation);
        ActiveConversation = conversation;
        ComposerDraft = string.Empty;
        PendingAttachments.Clear();
        IsMobileLeftDrawerOpen = false;

        if (persist)
        {
            _ = PersistAllAsync();
        }

        NotifyStateChanged();
    }

    public void SelectConversation(string conversationId)
    {
        var found = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (found is null)
        {
            return;
        }

        StopStreaming();
        ActiveConversation = found;
        IsMobileLeftDrawerOpen = false;
        NotifyStateChanged();
    }

    public async Task TogglePinConversationAsync(string conversationId)
    {
        var found = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (found is null)
        {
            return;
        }

        found.IsPinned = !found.IsPinned;
        await PersistAllAsync();
        NotifyStateChanged();
    }

    public async Task RenameConversationAsync(string conversationId, string newTitle)
    {
        var found = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (found is null || string.IsNullOrWhiteSpace(newTitle))
        {
            return;
        }

        found.Title = newTitle.Trim();
        found.UpdatedAt = DateTimeOffset.UtcNow;
        await PersistAllAsync();
        NotifyStateChanged();
    }

    public async Task DeleteConversationAsync(string conversationId)
    {
        var found = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (found is null)
        {
            return;
        }

        if (ActiveConversation.Id == conversationId)
        {
            StopStreaming();
        }

        Conversations.Remove(found);

        if (Conversations.Count == 0)
        {
            StartNewConversation(persist: false);
        }
        else if (ActiveConversation.Id == conversationId)
        {
            ActiveConversation = Conversations
                .OrderByDescending(c => c.UpdatedAt)
                .First();
        }

        await PersistAllAsync();
        NotifyStateChanged();
    }

    public void SetSearchQuery(string query)
    {
        SearchQuery = query;
        NotifyStateChanged();
    }

    public void SelectModel(string modelId)
    {
        if (AvailableModels.All(m => m.Id != modelId))
        {
            return;
        }

        ActiveConversation.ModelId = modelId;
        _ = PersistAllAsync();
        NotifyStateChanged();
    }

    public void ToggleLeftSidebar()
    {
        IsLeftSidebarCollapsed = !IsLeftSidebarCollapsed;
        NotifyStateChanged();
    }

    public void SetMobileLeftDrawer(bool open)
    {
        IsMobileLeftDrawerOpen = open;
        NotifyStateChanged();
    }

    public void ToggleRightPanel(RightPanelTab? preferredTab = null)
    {
        if (preferredTab.HasValue)
        {
            if (IsRightPanelOpen && ActiveRightTab == preferredTab.Value)
            {
                IsRightPanelOpen = false;
            }
            else
            {
                ActiveRightTab = preferredTab.Value;
                IsRightPanelOpen = true;
            }
        }
        else
        {
            IsRightPanelOpen = !IsRightPanelOpen;
        }

        NotifyStateChanged();
    }

    public void OpenRightPanel(RightPanelTab tab)
    {
        ActiveRightTab = tab;
        IsRightPanelOpen = true;
        NotifyStateChanged();
    }

    public void CloseRightPanel()
    {
        IsRightPanelOpen = false;
        NotifyStateChanged();
    }

    public void SetPluginsModal(bool open)
    {
        IsPluginsModalOpen = open;
        if (open) IsMobileLeftDrawerOpen = false;
        NotifyStateChanged();
    }

    public void SetSettingsModal(bool open)
    {
        IsSettingsModalOpen = open;
        if (open) IsMobileLeftDrawerOpen = false;
        NotifyStateChanged();
    }

    public async Task ToggleThemeAsync()
    {
        Settings.IsDarkMode = !Settings.IsDarkMode;
        await ApplyThemeToDomAsync();
        await storageService.SetAsync(SettingsKey, Settings);
        NotifyStateChanged();
    }

    public async Task SaveSettingsAsync(UserSettings updated)
    {
        Settings = updated;
        await ApplyThemeToDomAsync();
        await storageService.SetAsync(SettingsKey, Settings);
        NotifyStateChanged();
    }

    public async Task ClearAllLocalDataAsync()
    {
        StopStreaming();
        await storageService.RemoveAsync(ConversationsKey);
        await storageService.RemoveAsync(ArtifactsKey);
        await storageService.RemoveAsync(PluginsKey);

        Conversations.Clear();
        Artifacts.Clear();
        Plugins = CreateDefaultPlugins();
        StartNewConversation(persist: false);
        IsSettingsModalOpen = false;
        NotifyStateChanged();
    }

    public async Task TogglePluginAsync(string pluginId)
    {
        var plugin = Plugins.FirstOrDefault(p => p.Id == pluginId);
        if (plugin is null)
        {
            return;
        }

        plugin.IsEnabled = !plugin.IsEnabled;
        await storageService.SetAsync(PluginsKey, Plugins);
        NotifyStateChanged();
    }

    public void AddAttachment(ChatAttachment attachment)
    {
        PendingAttachments.Add(attachment);
        NotifyStateChanged();
    }

    public void RemoveAttachment(string attachmentId)
    {
        PendingAttachments.RemoveAll(a => a.Id == attachmentId);
        NotifyStateChanged();
    }

    public CanvasArtifact CreateNewCanvasDocument(string? title = null, string? initialHtml = null)
    {
        var doc = new CanvasArtifact
        {
            Title = string.IsNullOrWhiteSpace(title) ? $"Untitled Canvas {Artifacts.Count + 1}" : title.Trim(),
            HtmlContent = string.IsNullOrWhiteSpace(initialHtml)
                ? "<h2>New Document</h2><p>Write or paste content here, or ask Pulpa in the chat to expand and refine it.</p>"
                : initialHtml,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        Artifacts.Insert(0, doc);
        ActiveConversation.ActiveCanvasId = doc.Id;
        ActiveRightTab = RightPanelTab.Canvas;
        IsRightPanelOpen = true;
        _ = PersistAllAsync();
        NotifyStateChanged();
        return doc;
    }

    public void OpenCanvasArtifact(string artifactId, RightPanelTab tab = RightPanelTab.Canvas)
    {
        var found = Artifacts.FirstOrDefault(a => a.Id == artifactId);
        if (found is null)
        {
            return;
        }

        ActiveConversation.ActiveCanvasId = found.Id;
        ActiveRightTab = tab;
        IsRightPanelOpen = true;
        NotifyStateChanged();
    }

    public void OpenMessageInCanvas(ChatMessage message, RightPanelTab tab = RightPanelTab.Canvas)
    {
        if (!string.IsNullOrWhiteSpace(message.CanvasArtifactId))
        {
            var existing = Artifacts.FirstOrDefault(a => a.Id == message.CanvasArtifactId);
            if (existing is not null)
            {
                OpenCanvasArtifact(existing.Id, tab);
                return;
            }
        }

        var html = ConvertMarkdownLikeTextToHtml(message.Content);
        var title = ActiveConversation.Title == "New Chat" ? "Chat Excerpt" : ActiveConversation.Title;
        var created = CreateNewCanvasDocument(title, html);
        message.CanvasArtifactId = created.Id;
        message.CanvasArtifactTitle = created.Title;
        ActiveRightTab = tab;
        _ = PersistAllAsync();
        NotifyStateChanged();
    }

    public async Task UpdateActiveCanvasAsync(string title, string htmlContent)
    {
        var canvas = ActiveCanvas;
        canvas.Title = string.IsNullOrWhiteSpace(title) ? "Untitled Document" : title.Trim();
        canvas.HtmlContent = htmlContent;
        canvas.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var msg in Conversations.SelectMany(c => c.Messages).Where(m => m.CanvasArtifactId == canvas.Id))
        {
            msg.CanvasArtifactTitle = canvas.Title;
        }

        await PersistAllAsync();
        NotifyStateChanged();
    }

    public void AttachActiveCanvasToComposer()
    {
        var canvas = ActiveCanvas;
        if (PendingAttachments.Any(a => a.Kind == AttachmentKind.Canvas && a.Name == canvas.Title))
        {
            return;
        }

        PendingAttachments.Add(new ChatAttachment
        {
            Name = canvas.Title,
            ContentType = "text/html",
            SizeBytes = System.Text.Encoding.UTF8.GetByteCount(canvas.HtmlContent),
            Kind = AttachmentKind.Canvas,
            TextSnippet = StripHtml(canvas.HtmlContent)
        });

        NotifyStateChanged();
    }

    public async Task SendMessageAsync(string? overridePrompt = null)
    {
        if (IsStreaming)
        {
            return;
        }

        var text = (overridePrompt ?? ComposerDraft).Trim();
        if (string.IsNullOrWhiteSpace(text) && PendingAttachments.Count == 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(text) && PendingAttachments.Count > 0)
        {
            text = $"Please review the {PendingAttachments.Count} attached item(s).";
        }

        if (!Conversations.Contains(ActiveConversation))
        {
            Conversations.Insert(0, ActiveConversation);
        }

        var userMessage = new ChatMessage
        {
            Role = ChatRole.User,
            Content = text,
            CreatedAt = DateTimeOffset.UtcNow,
            Attachments = [.. PendingAttachments],
            ModelUsed = CurrentModel.Name
        };

        if (ActiveConversation.Messages.Count == 0 && ActiveConversation.Title == "New Chat")
        {
            ActiveConversation.Title = BuildConversationTitle(text);
        }

        ActiveConversation.Messages.Add(userMessage);
        ActiveConversation.UpdatedAt = DateTimeOffset.UtcNow;

        if (overridePrompt is null)
        {
            ComposerDraft = string.Empty;
        }

        PendingAttachments.Clear();

        var assistantMessage = new ChatMessage
        {
            Role = ChatRole.Assistant,
            Content = string.Empty,
            CreatedAt = DateTimeOffset.UtcNow,
            IsStreaming = true,
            ModelUsed = CurrentModel.Name
        };

        ActiveConversation.Messages.Add(assistantMessage);
        IsStreaming = true;
        _streamCts = new CancellationTokenSource();
        NotifyStateChanged();

        try
        {
            await foreach (var chunk in chatService.StreamResponseAsync(
                               ActiveConversation,
                               userMessage,
                               EnabledPlugins,
                               Settings,
                               _streamCts.Token))
            {
                assistantMessage.Content += chunk.TextDelta;

                if (chunk.GeneratedArtifact is not null)
                {
                    Artifacts.Insert(0, chunk.GeneratedArtifact);
                    assistantMessage.CanvasArtifactId = chunk.GeneratedArtifact.Id;
                    assistantMessage.CanvasArtifactTitle = chunk.GeneratedArtifact.Title;
                    ActiveConversation.ActiveCanvasId = chunk.GeneratedArtifact.Id;

                    if (Settings.AutoOpenCanvasOnArtifact)
                    {
                        ActiveRightTab = RightPanelTab.Canvas;
                        IsRightPanelOpen = true;
                    }
                }

                NotifyStateChanged();
            }
        }
        catch (OperationCanceledException)
        {
            if (string.IsNullOrWhiteSpace(assistantMessage.Content))
            {
                assistantMessage.Content = "_Generation stopped._";
            }
        }
        finally
        {
            assistantMessage.IsStreaming = false;
            ActiveConversation.UpdatedAt = DateTimeOffset.UtcNow;
            IsStreaming = false;
            _streamCts?.Dispose();
            _streamCts = null;
            await PersistAllAsync();
            NotifyStateChanged();
        }
    }

    public async Task RegenerateLastAssistantMessageAsync()
    {
        if (IsStreaming || ActiveConversation.Messages.Count == 0)
        {
            return;
        }

        var lastUser = ActiveConversation.Messages.LastOrDefault(m => m.Role == ChatRole.User);
        if (lastUser is null)
        {
            return;
        }

        var lastMsg = ActiveConversation.Messages[^1];
        if (lastMsg.Role == ChatRole.Assistant)
        {
            ActiveConversation.Messages.RemoveAt(ActiveConversation.Messages.Count - 1);
        }

        var assistantMessage = new ChatMessage
        {
            Role = ChatRole.Assistant,
            Content = string.Empty,
            CreatedAt = DateTimeOffset.UtcNow,
            IsStreaming = true,
            ModelUsed = CurrentModel.Name
        };

        ActiveConversation.Messages.Add(assistantMessage);
        IsStreaming = true;
        _streamCts = new CancellationTokenSource();
        NotifyStateChanged();

        try
        {
            await foreach (var chunk in chatService.StreamResponseAsync(
                               ActiveConversation,
                               lastUser,
                               EnabledPlugins,
                               Settings,
                               _streamCts.Token))
            {
                assistantMessage.Content += chunk.TextDelta;
                if (chunk.GeneratedArtifact is not null)
                {
                    Artifacts.Insert(0, chunk.GeneratedArtifact);
                    assistantMessage.CanvasArtifactId = chunk.GeneratedArtifact.Id;
                    assistantMessage.CanvasArtifactTitle = chunk.GeneratedArtifact.Title;
                    ActiveConversation.ActiveCanvasId = chunk.GeneratedArtifact.Id;
                }

                NotifyStateChanged();
            }
        }
        catch (OperationCanceledException)
        {
            if (string.IsNullOrWhiteSpace(assistantMessage.Content))
            {
                assistantMessage.Content = "_Generation stopped._";
            }
        }
        finally
        {
            assistantMessage.IsStreaming = false;
            IsStreaming = false;
            _streamCts?.Dispose();
            _streamCts = null;
            await PersistAllAsync();
            NotifyStateChanged();
        }
    }

    public void StopStreaming()
    {
        if (!IsStreaming || _streamCts is null)
        {
            return;
        }

        try
        {
            _streamCts.Cancel();
        }
        catch
        {
            // Ignore already disposed CTS
        }
    }

    public string BuildConversationHtmlForPdf()
    {
        if (ActiveConversation.Messages.Count == 0)
        {
            return ActiveCanvas.HtmlContent;
        }

        var sb = new System.Text.StringBuilder();
        foreach (var msg in ActiveConversation.Messages)
        {
            var speaker = msg.Role == ChatRole.User ? "You" : msg.ModelUsed;
            var time = msg.CreatedAt.ToLocalTime().ToString("MMM d, h:mm tt");
            sb.Append($"<h3>{System.Net.WebUtility.HtmlEncode(speaker)} <span style=\"font-weight:400;font-size:11px;color:#71717a;\">({time})</span></h3>");
            sb.Append(ConvertMarkdownLikeTextToHtml(msg.Content));
        }

        return sb.ToString();
    }

    private async Task ApplyThemeToDomAsync()
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("pulpaChat.setTheme", Settings.IsDarkMode);
        }
        catch
        {
            // Ignore during prerendering
        }
    }

    private async Task PersistAllAsync()
    {
        await storageService.SetAsync(ConversationsKey, Conversations);
        await storageService.SetAsync(ArtifactsKey, Artifacts);
    }

    private void NotifyStateChanged() => OnChange?.Invoke();

    private static string BuildConversationTitle(string prompt)
    {
        var firstLine = prompt
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?.Trim() ?? "New Chat";

        firstLine = firstLine.TrimStart('#', '-', '*', '`', ' ');
        if (string.IsNullOrWhiteSpace(firstLine))
        {
            return "New Chat";
        }

        return firstLine.Length <= 38 ? firstLine : firstLine[..38].TrimEnd() + "...";
    }

    private static string StripHtml(string html)
    {
        var clean = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ");
        clean = System.Net.WebUtility.HtmlDecode(clean);
        return clean.Length <= 140 ? clean.Trim() : clean[..140].Trim() + "...";
    }

    public static string ConvertMarkdownLikeTextToHtml(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var sb = new System.Text.StringBuilder();
        var inCodeBlock = false;
        var inList = false;

        foreach (var rawLine in lines)
        {
            if (rawLine.TrimStart().StartsWith("```"))
            {
                if (inList)
                {
                    sb.Append("</ul>");
                    inList = false;
                }

                if (!inCodeBlock)
                {
                    sb.Append("<pre><code>");
                    inCodeBlock = true;
                }
                else
                {
                    sb.Append("</code></pre>");
                    inCodeBlock = false;
                }
                continue;
            }

            if (inCodeBlock)
            {
                sb.AppendLine(System.Net.WebUtility.HtmlEncode(rawLine));
                continue;
            }

            var trimmed = rawLine.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                if (inList)
                {
                    sb.Append("</ul>");
                    inList = false;
                }
                continue;
            }

            if (trimmed.StartsWith("### "))
            {
                if (inList) { sb.Append("</ul>"); inList = false; }
                sb.Append($"<h3>{FormatInlineMarkdown(trimmed[4..])}</h3>");
            }
            else if (trimmed.StartsWith("## "))
            {
                if (inList) { sb.Append("</ul>"); inList = false; }
                sb.Append($"<h2>{FormatInlineMarkdown(trimmed[3..])}</h2>");
            }
            else if (trimmed.StartsWith("# "))
            {
                if (inList) { sb.Append("</ul>"); inList = false; }
                sb.Append($"<h1>{FormatInlineMarkdown(trimmed[2..])}</h1>");
            }
            else if (trimmed.StartsWith("- ") || trimmed.StartsWith("* "))
            {
                if (!inList)
                {
                    sb.Append("<ul>");
                    inList = true;
                }
                sb.Append($"<li>{FormatInlineMarkdown(trimmed[2..])}</li>");
            }
            else
            {
                if (inList)
                {
                    sb.Append("</ul>");
                    inList = false;
                }
                sb.Append($"<p>{FormatInlineMarkdown(trimmed)}</p>");
            }
        }

        if (inList) sb.Append("</ul>");
        if (inCodeBlock) sb.Append("</code></pre>");
        return sb.ToString();
    }

    private static string FormatInlineMarkdown(string input)
    {
        var encoded = System.Net.WebUtility.HtmlEncode(input);
        encoded = System.Text.RegularExpressions.Regex.Replace(
            encoded,
            @"\*\*(.+?)\*\*",
            "<strong>$1</strong>");
        encoded = System.Text.RegularExpressions.Regex.Replace(
            encoded,
            @"`([^`]+)`",
            "<code class=\"px-1.5 py-0.5 rounded bg-zinc-200/80 dark:bg-zinc-800 font-mono text-[0.85em]\">$1</code>");
        encoded = System.Text.RegularExpressions.Regex.Replace(
            encoded,
            @"_(.+?)_",
            "<em>$1</em>");
        return encoded;
    }

    private static List<PluginDefinition> CreateDefaultPlugins() =>
    [
        new()
        {
            Id = "canvas-writer",
            Name = "Canvas Writer",
            Description = "Automatically drafts structured rich-text documents inside the side-by-side Canvas editor.",
            IconClass = "fa-solid fa-pen-nib",
            AccentClass = "text-indigo-400 bg-indigo-500/10 border-indigo-500/20",
            Category = "Authoring",
            Badge = "Popular",
            IsEnabled = true
        },
        new()
        {
            Id = "pdf-studio",
            Name = "PDF Studio",
            Description = "Formats deliverables for A4 layout preview, instant print, and one-click PDF export.",
            IconClass = "fa-solid fa-file-pdf",
            AccentClass = "text-rose-400 bg-rose-500/10 border-rose-500/20",
            Category = "Export",
            Badge = "A4"
        },
        new()
        {
            Id = "code-architect",
            Name = "Code Architect",
            Description = "Enhances C#, .NET 10, Blazor InteractiveAuto, and Tailwind CSS 4 code synthesis.",
            IconClass = "fa-solid fa-terminal",
            AccentClass = "text-emerald-400 bg-emerald-500/10 border-emerald-500/20",
            Category = "Engineering",
            IsEnabled = true
        },
        new()
        {
            Id = "web-insights",
            Name = "Web Insights",
            Description = "Grounds answers with live citations, structured research briefs, and source links.",
            IconClass = "fa-solid fa-globe",
            AccentClass = "text-sky-400 bg-sky-500/10 border-sky-500/20",
            Category = "Research"
        },
        new()
        {
            Id = "data-analyst",
            Name = "Data Analyst",
            Description = "Extracts metrics, summarizes uploaded files, and structures executive KPI tables.",
            IconClass = "fa-solid fa-chart-line",
            AccentClass = "text-amber-400 bg-amber-500/10 border-amber-500/20",
            Category = "Analytics"
        }
    ];

    private static List<ComposerActionItem> CreateDefaultComposerActions() =>
    [
        new()
        {
            Id = "upload-file",
            Label = "Upload file or image",
            Description = "Attach documents, code, or images to your prompt",
            IconClass = "fa-solid fa-paperclip",
            IconAccentClass = "text-sky-400 bg-sky-500/10",
            ActionType = ComposerActionType.UploadFile
        },
        new()
        {
            Id = "create-canvas",
            Label = "Open Canvas editor",
            Description = "Draft or co-edit rich text in the side panel",
            IconClass = "fa-solid fa-pen-ruler",
            IconAccentClass = "text-indigo-400 bg-indigo-500/10",
            Badge = "Blazorise",
            ActionType = ComposerActionType.CreateCanvas
        },
        new()
        {
            Id = "insert-code",
            Label = "Insert code snippet",
            Description = "Add a fenced code block into the message input",
            IconClass = "fa-solid fa-code",
            IconAccentClass = "text-emerald-400 bg-emerald-500/10",
            ActionType = ComposerActionType.InsertCodeBlock
        },
        new()
        {
            Id = "generate-pdf",
            Label = "Draft PDF report",
            Description = "Generate an A4-ready executive document & preview PDF",
            IconClass = "fa-solid fa-file-pdf",
            IconAccentClass = "text-rose-400 bg-rose-500/10",
            Badge = "PDF",
            ActionType = ComposerActionType.GeneratePdfReport
        },
        new()
        {
            Id = "manage-plugins",
            Label = "Configure plugins",
            Description = "Enable or disable workspace capabilities",
            IconClass = "fa-solid fa-sliders",
            IconAccentClass = "text-amber-400 bg-amber-500/10",
            ActionType = ComposerActionType.ManagePlugins
        }
    ];
}
