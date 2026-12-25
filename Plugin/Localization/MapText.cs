using System;
using System.Collections.Generic;
using System.Text.Json;

namespace DynamicMaps;

internal static class MapText
{
    private static readonly Lazy<Dictionary<string, string>> Chinese = new(() =>
    {
        using var stream = typeof(MapText).Assembly.GetManifestResourceStream("DynamicMaps.Chinese.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
    });

    private static string _gameCulture;
    private static ELanguageMode _mode = ELanguageMode.Auto;

    internal static bool IsChinese { get; private set; }
    internal static ELanguageMode Mode => _mode;

    internal static bool SetCulture(string culture)
    {
        _gameCulture = culture;
        return UpdateActiveLanguage();
    }

    internal static bool SetLanguageMode(ELanguageMode mode)
    {
        _mode = mode;
        return UpdateActiveLanguage();
    }

    private static bool UpdateActiveLanguage()
    {
        var chinese = _mode switch
        {
            ELanguageMode.Chinese => true,
            ELanguageMode.English => false,
            _ => IsChineseCulture(_gameCulture)
        };
        if (IsChinese == chinese)
            return false;

        IsChinese = chinese;
        return true;
    }

    private static bool IsChineseCulture(string culture)
    {
        // EFT uses "ch". Also accept standard Chinese locale tags from language packs.
        var code = culture?.Trim();
        return string.Equals(code, "ch", StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, "zh", StringComparison.OrdinalIgnoreCase)
            || code?.StartsWith("zh-", StringComparison.OrdinalIgnoreCase) == true
            || code?.StartsWith("zh_", StringComparison.OrdinalIgnoreCase) == true;
    }

    internal static string Get(string original)
    {
        return IsChinese && original != null && Chinese.Value.TryGetValue(original, out var translation)
            ? translation : original;
    }
}
