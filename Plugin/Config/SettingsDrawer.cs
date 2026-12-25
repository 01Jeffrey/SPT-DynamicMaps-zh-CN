using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace DynamicMaps.Config;

internal static class SettingsDrawer
{
    private static readonly Dictionary<ConfigEntryBase, string> NumberTextBuffers = new();
    private static readonly Dictionary<ConfigEntryBase, (Texture2D Tex, Color Last)> ColorSwatches = new();
    private static readonly KeyCode[] AllKeyCodes = Enum.GetValues<KeyCode>();

    private static void DrawResetButton(ConfigEntryBase entry)
    {
        if (GUILayout.Button(MapText.Get("Reset"), GUILayout.Width(48f)))
        {
            entry.BoxedValue = entry.DefaultValue;
            NumberTextBuffers.Remove(entry);
        }
    }

    internal static void DrawBool(ConfigEntryBase entry)
    {
        var setting = (ConfigEntry<bool>)entry;
        var label = setting.Value ? MapText.Get("Enabled") : MapText.Get("Disabled");
        var next = GUILayout.Toggle(setting.Value, label, GUILayout.ExpandWidth(true));
        if (next != setting.Value)
            setting.Value = next;

        DrawResetButton(entry);
    }

    internal static Action<ConfigEntryBase> ChoiceDrawer<T>(T[] choices, int columns)
    {
        Il2CppStringArray labels = choices.Select(value => MapText.Get(value.ToString())).ToArray();
        return entry =>
        {
            var setting = (ConfigEntry<T>)entry;
            var current = Array.IndexOf(choices, setting.Value);
            var selected = GUILayout.SelectionGrid(current, labels, Math.Min(columns, choices.Length), GUILayout.ExpandWidth(true));
            if (selected != current && selected >= 0 && selected < choices.Length)
                setting.Value = choices[selected];

            DrawResetButton(entry);
        };
    }

    internal static void DrawHotkey(ConfigEntryBase entry, ref bool isAcceptingInput)
    {
        var setting = (ConfigEntry<KeyboardShortcut>)entry;
        if (isAcceptingInput)
        {
            GUIUtility.keyboardControl = -1;
            GUILayout.Label(MapText.Get("Press any key combination"), GUI.skin.box, GUILayout.ExpandWidth(true));
            if (GUILayout.Button(MapText.Get("Cancel"), GUILayout.Width(54f)))
            {
                isAcceptingInput = false;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                isAcceptingInput = false;
                return;
            }

            foreach (var key in AllKeyCodes)
            {
                if (key == KeyCode.None || key == KeyCode.Mouse0 || !Input.GetKeyUp(key))
                    continue;

                var modifiers = AllKeyCodes.Where(k => k != KeyCode.None && k != key && Input.GetKey(k)).ToArray();
                setting.Value = new KeyboardShortcut(key, modifiers);
                isAcceptingInput = false;
                break;
            }
            return;
        }

        if (GUILayout.Button(KeyCodeFormatter.Format(setting.Value), GUILayout.ExpandWidth(true)))
            isAcceptingInput = true;

        if (GUILayout.Button(MapText.Get("Clear"), GUILayout.Width(48f)))
            setting.Value = KeyboardShortcut.Empty;

        DrawResetButton(entry);
    }

    internal static void DrawFloatRange(ConfigEntryBase entry)
    {
        var setting = (ConfigEntry<float>)entry;
        var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
        var slider = GUILayout.HorizontalSlider(setting.Value, range.MinValue, range.MaxValue, GUILayout.ExpandWidth(true));
        if (!Mathf.Approximately(slider, setting.Value))
        {
            setting.Value = (float)Math.Round(slider, 2);
            NumberTextBuffers[entry] = setting.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        if (!NumberTextBuffers.TryGetValue(entry, out var text))
            text = setting.Value.ToString("0.##", CultureInfo.InvariantCulture);

        var edited = GUILayout.TextField(text, GUILayout.Width(52f));
        if (edited != text)
        {
            NumberTextBuffers[entry] = edited;
            if (float.TryParse(edited, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                setting.Value = Mathf.Clamp(parsed, range.MinValue, range.MaxValue);
        }

        DrawResetButton(entry);
    }

    internal static void DrawIntRange(ConfigEntryBase entry)
    {
        var setting = (ConfigEntry<int>)entry;
        var range = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
        var slider = Mathf.RoundToInt(GUILayout.HorizontalSlider(setting.Value, range.MinValue, range.MaxValue, GUILayout.ExpandWidth(true)));
        if (slider != setting.Value)
        {
            setting.Value = slider;
            NumberTextBuffers[entry] = slider.ToString(CultureInfo.InvariantCulture);
        }

        if (!NumberTextBuffers.TryGetValue(entry, out var text))
            text = setting.Value.ToString(CultureInfo.InvariantCulture);

        var edited = GUILayout.TextField(text, GUILayout.Width(52f));
        if (edited != text)
        {
            NumberTextBuffers[entry] = edited;
            if (int.TryParse(edited, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                setting.Value = Mathf.Clamp(parsed, range.MinValue, range.MaxValue);
        }

        DrawResetButton(entry);
    }

    internal static void DrawColor(ConfigEntryBase entry)
    {
        var setting = (ConfigEntry<Color>)entry;
        var c = setting.Value;

        var r = DrawChannel(MapText.Get("Red"), c.r);
        var g = DrawChannel(MapText.Get("Green"), c.g);
        var b = DrawChannel(MapText.Get("Blue"), c.b);
        var a = DrawChannel(MapText.Get("Alpha"), c.a);
        if (!Mathf.Approximately(r, c.r) || !Mathf.Approximately(g, c.g)
            || !Mathf.Approximately(b, c.b) || !Mathf.Approximately(a, c.a))
        {
            c = new Color(r, g, b, a);
            setting.Value = c;
        }

        if (!ColorSwatches.TryGetValue(entry, out var swatch) || swatch.Tex == null)
        {
            var tex = new Texture2D(1, 1);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, c);
            tex.Apply();
            swatch = (tex, c);
            ColorSwatches[entry] = swatch;
        }
        else if (swatch.Last != c)
        {
            swatch.Tex.SetPixel(0, 0, c);
            swatch.Tex.Apply();
            ColorSwatches[entry] = (swatch.Tex, c);
        }

        var rect = GUILayoutUtility.GetRect(26f, 18f, GUILayout.Width(26f), GUILayout.ExpandWidth(false));
        GUI.DrawTexture(rect, swatch.Tex);

        DrawResetButton(entry);
    }

    private static float DrawChannel(string label, float value)
    {
        GUILayout.Label(label, GUILayout.ExpandWidth(false));
        return GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.MinWidth(32f), GUILayout.ExpandWidth(true));
    }

    internal static void ClearBuffers() => NumberTextBuffers.Clear();

    internal static void RefreshConfigurationManager()
    {
        try
        {
            foreach (var plugin in BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.Values)
            {
                var instance = plugin?.Instance;
                if (instance == null || instance.GetType().FullName != "ConfigurationManager.ConfigurationManager")
                    continue;

                instance.GetType().GetMethod("BuildSettingList")?.Invoke(instance, null);
                break;
            }
        }
        catch (Exception e)
        {
            Plugin.Log?.LogDebug($"Could not refresh ConfigurationManager window: {e.Message}");
        }
    }
}
