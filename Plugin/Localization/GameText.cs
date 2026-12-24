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
    private static Task<Dictionary<string, string>> _loading;
    private static Dictionary<string, string> _english;

    internal static void PrepareEnglish(LocalizationManager manager)
    {
        if (MapText.IsChinese || _english != null || _loading != null
            || manager?.Culture is null or "" or "en" || manager.ContainsCulture("en"))
            return;

        // A client started in a third language may not have loaded English at all.
        _loading = LoadEnglish();
    }

    private static async Task<Dictionary<string, string>> LoadEnglish()
    {
        var json = await RequestHandler.GetJsonAsync("/client/locale/en").ConfigureAwait(false);
        using var response = JsonDocument.Parse(json);
        return response.RootElement.GetProperty("data").Deserialize<Dictionary<string, string>>();
    }

    // Consume the result on Unity's main thread so existing markers can refresh safely.
    internal static bool ApplyPendingEnglish()
    {
        if (_loading == null || !_loading.IsCompleted)
            return false;

        var completed = _loading;
        _loading = null;
        if (!completed.IsCompletedSuccessfully)
        {
            Plugin.Log.LogWarning($"Could not load English map names: {completed.Exception?.GetBaseException().Message}");
            return false;
        }

        _english = completed.Result;
        return !MapText.IsChinese;
    }

    internal static string Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "";

        if (!MapText.IsChinese && _english != null && _english.TryGetValue(key, out var english))
            return english;

        var manager = LocalizationManager.Instance;
        var locale = MapText.IsChinese ? "ch" : "en";
        if (manager == null)
            return MapText.Get(key);

        if (manager.TryGetLocalization(key, locale, out var value) && !string.IsNullOrEmpty(value))
            return value;

        // A third-party item or quest may only have a name in the active language.
        return MapText.Get(key.BsgLocalized());
    }
}
