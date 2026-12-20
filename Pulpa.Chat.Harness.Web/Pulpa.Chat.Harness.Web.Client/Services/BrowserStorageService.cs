using System.Text.Json;
using Microsoft.JSInterop;

namespace Pulpa.Chat.Harness.Web.Client.Services;

public sealed class BrowserStorageService(IJSRuntime jsRuntime) : IStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var raw = await jsRuntime.InvokeAsync<string?>("pulpaChat.getStoredItem", key);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(raw, JsonOptions);
        }
        catch
        {
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value)
    {
        try
        {
            var serialized = JsonSerializer.Serialize(value, JsonOptions);
            await jsRuntime.InvokeVoidAsync("pulpaChat.setStoredItem", key, serialized);
        }
        catch
        {
            // Ignore during static prerendering or disconnected circuits
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("pulpaChat.removeStoredItem", key);
        }
        catch
        {
            // Ignore during static prerendering or disconnected circuits
        }
    }
}
