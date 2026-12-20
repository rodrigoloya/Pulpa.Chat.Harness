using Blazorise;
using Blazorise.Icons.FontAwesome;
using Blazorise.RichTextEdit;
using Blazorise.Tailwind;
using Microsoft.Extensions.DependencyInjection;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPulpaChatServices(this IServiceCollection services)
    {
        services
            .AddBlazorise(options =>
            {
                options.Immediate = true;
            })
            .AddTailwindProviders()
            .AddFontAwesomeIcons()
            .AddBlazoriseRichTextEdit(options =>
            {
                options.UseSnowTheme = true;
               // options.DynamicLoadReferences = true;
            });

        services.AddScoped<IStorageService, BrowserStorageService>();
        services.AddScoped<IPdfExportService, BrowserPdfExportService>();
        services.AddScoped<IChatService, MockChatService>();
        services.AddScoped<ChatStateService>();

        return services;
    }
}
