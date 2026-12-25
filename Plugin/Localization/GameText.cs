using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using DynamicMaps.Utils;
using EFT;
using SPTushonka.Common.Http;

namespace DynamicMaps;

// Quest, item and extraction names come from the game's locale database, including
// any additions by server mods. Never change the game's own language or locale tables.
internal static class GameText
{
    private static readonly Dictionary<string, Task<Dictionary<string, string>>> Loading = new();
    private static readonly Dictionary<string, Dictionary<string, string>> Loaded = new();

    private static string ActiveLocale => MapText.IsChinese ? "ch" : "en";

    internal static void PrepareLocale(LocalizationManager manager)
    {
        var locale = ActiveLocale;
        if (Loaded.ContainsKey(locale) || Loading.ContainsKey(locale)
            || string.Equals(manager?.Culture, locale, System.StringComparison.OrdinalIgnoreCase)
            || manager?.ContainsCulture(locale) == true)
            return;

        Loading[locale] = LoadLocale(locale);
    }

    private static async Task<Dictionary<string, string>> LoadLocale(string locale)
    {
        var json = await RequestHandler.GetJsonAsync($"/client/locale/{locale}").ConfigureAwait(false);
        using var response = JsonDocument.Parse(json);
        return response.RootElement.GetProperty("data").Deserialize<Dictionary<string, string>>();
    }

    // Consume the result on Unity's main thread so existing markers can refresh safely.
    internal static bool ApplyPendingLocale()
    {
        var locale = ActiveLocale;
        if (!Loading.TryGetValue(locale, out var task) || !task.IsCompleted)
            return false;

        Loading.Remove(locale);
        if (!task.IsCompletedSuccessfully)
        {
            Plugin.Log.LogWarning($"Could not load {locale} map names: {task.Exception?.GetBaseException().Message}");
            return false;
        }

        Loaded[locale] = task.Result;
        return true;
    }

    internal static string Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "";

        var locale = ActiveLocale;
        if (Loaded.TryGetValue(locale, out var table) && table != null && table.TryGetValue(key, out var cached) && !string.IsNullOrEmpty(cached))
            return cached;

        var manager = LocalizationManager.Instance;
        if (manager == null)
            return MapText.Get(key);

        if (manager.TryGetLocalization(key, locale, out var value) && !string.IsNullOrEmpty(value))
            return value;

        // A third-party item or quest may only have a name in the active language.
        return MapText.Get(key.BsgLocalized());
    }
}
