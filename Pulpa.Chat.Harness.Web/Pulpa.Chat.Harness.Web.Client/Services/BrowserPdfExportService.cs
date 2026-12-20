using Microsoft.JSInterop;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public sealed class BrowserPdfExportService(IJSRuntime jsRuntime) : IPdfExportService
{
    public async Task<bool> ExportHtmlToPdfAsync(string htmlContent, string title, string fileName, string orientation = "portrait")
    {
        try
        {
            return await jsRuntime.InvokeAsync<bool>("pulpaChat.exportHtmlToPdf", htmlContent, title, fileName, orientation);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> PrintHtmlDocumentAsync(string htmlContent, string title, string orientation = "portrait")
    {
        try
        {
            return await jsRuntime.InvokeAsync<bool>("pulpaChat.printHtmlDocument", htmlContent, title, orientation);
        }
        catch
        {
            return false;
        }
    }
}
