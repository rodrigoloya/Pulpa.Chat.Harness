using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Pulpa.Chat.Harness.Web.Client.Services;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);

        builder.Services.AddScoped(_ => new HttpClient
        {
            BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
        });

        builder.Services.AddPulpaChatServices();

        await builder.Build().RunAsync();
    }
}
