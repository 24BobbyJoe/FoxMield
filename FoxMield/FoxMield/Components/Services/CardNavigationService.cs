using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.JSInterop;

namespace FoxMield.Components.Services;

public class CardNavigationService(IMemoryCache cache, IJSRuntime js)
{
    private static string StorageKey(string route) =>
        $"foxmield:card-return:{route}";

    public async Task SaveAsync<T>(
        string userId, string route, T state) where T : class
    {
        string storageKey = StorageKey(route);

        string? previous = await js.InvokeAsync<string?>(
            "sessionStorage.getItem", storageKey);

        string token = Guid.NewGuid().ToString("N");
        var key = (userId, route, token);

        cache.Set(key, state, TimeSpan.FromHours(2));

        try
        {
            await js.InvokeVoidAsync(
                "sessionStorage.setItem", storageKey, token);
        }
        catch
        {
            cache.Remove(key);
            throw;
        }

        if (previous != null)
            cache.Remove((userId, route, previous));
    }

    public async Task<T?> RestoreAsync<T>(
        string userId, string route) where T : class
    {
        try
        {
            string storageKey = StorageKey(route);

            string? token = await js.InvokeAsync<string?>(
                "sessionStorage.getItem", storageKey);

            if (string.IsNullOrWhiteSpace(token))
                return null;

            await js.InvokeVoidAsync(
                "sessionStorage.removeItem", storageKey);

            var key = (userId, route, token);

            cache.TryGetValue<T>(key, out var state);
            cache.Remove(key);

            return state;
        }
        catch (JSException)
        {
            return null;
        }
    }

    public static string GetReturnPath(string? route)
    {
        if (route == "/deck-create")
            return route;

        if (string.IsNullOrEmpty(route))
            return "/";

        string[] parts = route.Split('/');

        if ((parts.Length == 3 || parts.Length == 4) &&
            parts[0] == "" &&
            parts[1] == "decks" &&
            Guid.TryParseExact(parts[2], "D", out Guid deckId))
        {
            if (parts.Length == 3)
                return $"/decks/{deckId}";

            if (parts[3] == "edit")
                return $"/decks/{deckId}/edit";
        }

        return "/";
    }

    public static string GetReturnLabel(
        string? route, string? deckName)
    {
        string path = GetReturnPath(route);

        if (path == "/deck-create")
            return "Back to Deck Creation";

        if (path.EndsWith("/edit", StringComparison.Ordinal))
            return "Back to Deck Editor";

        if (path.StartsWith("/decks/", StringComparison.Ordinal))
            return string.IsNullOrWhiteSpace(deckName)
                ? "Back to Your Deck"
                : $"Back to {deckName}";

        return "Back to Home";
    }

    public static string WithReturn(
        string cardUrl, string? route, string? deckName = null)
    {
        string path = GetReturnPath(route);

        if (path == "/")
            return cardUrl;

        var query = new Dictionary<string, string?>
        {
            ["returnTo"] = path
        };

        if (!string.IsNullOrWhiteSpace(deckName))
            query["deckName"] = deckName;

        return QueryHelpers.AddQueryString(cardUrl, query);
    }
}