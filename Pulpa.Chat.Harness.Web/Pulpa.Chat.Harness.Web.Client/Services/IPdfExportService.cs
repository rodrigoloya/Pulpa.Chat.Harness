namespace Pulpa.Chat.Harness.Web.Client.Services;

public interface IPdfExportService
{
    Task<bool> ExportHtmlToPdfAsync(string htmlContent, string title, string fileName, string orientation = "portrait");
    Task<bool> PrintHtmlDocumentAsync(string htmlContent, string title, string orientation = "portrait");
}
