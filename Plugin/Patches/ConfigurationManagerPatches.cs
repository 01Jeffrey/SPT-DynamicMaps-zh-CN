using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace DynamicMaps.Patches;

internal static class ConfigurationManagerPatches
{
    private static readonly HashSet<string> TranslatableStrings = new(StringComparer.Ordinal)
    {
        "Plugin / mod settings",
        "Normal settings",
        "Keyboard shortcuts",
        "Advanced settings",
        "Debug info",
        "Open Log",
        "Close",
        "Search: ",
        "Clear",
        "Collapse All",
        "Expand All",
        "Tip: You can drag this window to move it. It will stay open while you interact with the game.",
        "Tip: Click plugin names to expand. Click setting and group names to see their descriptions.",
        "Plugins with no options available: ",
        "Reset",
        "Failed to draw this field, check log for details.",
        "Enabled",
        "Disabled",
        "Press any key",
        "Press any key combination",
        "Cancel",
        "Set...",
        "Set the key by pressing any key on your keyboard."
    };

    private static readonly MethodInfo MapTextGet = AccessTools.Method(typeof(MapText), nameof(MapText.Get), new[] { typeof(string) });
    private static PropertyInfo _settingWindowRectProp, _leftColumnProp, _rightColumnProp;

    internal static void Enable()
    {
        try { ApplyPatches(); }
        catch (Exception e) { Plugin.Log?.LogWarning($"Failed to patch ConfigurationManager: {e.Message}"); }
    }

    private static void ApplyPatches()
    {
        var cmType = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
        if (cmType == null)
            return;

        _settingWindowRectProp = AccessTools.Property(cmType, "SettingWindowRect");
        _leftColumnProp = AccessTools.Property(cmType, "LeftColumnWidth");
        _rightColumnProp = AccessTools.Property(cmType, "RightColumnWidth");

        var harmony = new Harmony("com.mpstark.dynamicmaps.configmanager");
        var transpiler = new HarmonyMethod(typeof(ConfigurationManagerPatches), nameof(TranspileUiStrings));

        foreach (var name in new[] { "OnGUI", "SettingsWindow", "DrawWindowHeader", "DrawTips", "DrawDefaultButton", "DrawSingleSetting" })
        {
            if (AccessTools.Method(cmType, name) is MethodInfo m)
                harmony.Patch(m, transpiler: transpiler);
        }

        if (AccessTools.TypeByName("ConfigurationManager.SettingFieldDrawer") is Type drawerType)
        {
            foreach (var name in new[] { "DrawBoolField", "DrawKeyCode", "DrawKeyboardShortcut", "DrawKeyboardShortcutObsolete" })
                if (AccessTools.Method(drawerType, name) is MethodInfo m)
                    harmony.Patch(m, transpiler: transpiler);
        }

        if (AccessTools.Method(cmType, "CalculateWindowRect") is MethodInfo calcRect)
            harmony.Patch(calcRect, postfix: new HarmonyMethod(typeof(ConfigurationManagerPatches), nameof(CalculateWindowRectPostfix)));

        RecalculateExistingWindow(cmType);
    }

    private static IEnumerable<CodeInstruction> TranspileUiStrings(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string text && TranslatableStrings.Contains(text))
                yield return new CodeInstruction(OpCodes.Call, MapTextGet);
        }
    }

    private static void CalculateWindowRectPostfix(object __instance)
    {
        var rect = (Rect)_settingWindowRectProp.GetValue(__instance);
        var width = Mathf.Min(Mathf.Max(Screen.width - 40, 650), 880);
        rect.width = width;
        rect.x = Mathf.RoundToInt((Screen.width - width) / 2f);
        _settingWindowRectProp.SetValue(__instance, rect);

        var left = Mathf.RoundToInt(width * 0.30f);
        _leftColumnProp?.SetValue(__instance, left);
        _rightColumnProp?.SetValue(__instance, width - left - 95);
    }

    private static void RecalculateExistingWindow(Type cmType)
    {
        var calc = AccessTools.Method(cmType, "CalculateWindowRect");
        if (calc == null)
            return;

        foreach (var plugin in BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.Values)
            if (plugin?.Instance?.GetType() == cmType)
                calc.Invoke(plugin.Instance, null);
    }
}
