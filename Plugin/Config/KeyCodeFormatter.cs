using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using UnityEngine;

namespace DynamicMaps.Config;

internal static class KeyCodeFormatter
{
    private static readonly Dictionary<KeyCode, string> ChineseKeyNames = new()
    {
        [KeyCode.None] = "未设置",
        [KeyCode.Backspace] = "退格键 (Backspace)",
        [KeyCode.Tab] = "Tab 键",
        [KeyCode.Return] = "回车键 (Enter)",
        [KeyCode.Escape] = "Esc 键",
        [KeyCode.Space] = "空格键 (Space)",
        [KeyCode.Delete] = "删除键 (Delete)",
        [KeyCode.Insert] = "插入键 (Insert)",
        [KeyCode.Home] = "Home 键",
        [KeyCode.End] = "End 键",
        [KeyCode.PageUp] = "上翻页 (PageUp)",
        [KeyCode.PageDown] = "下翻页 (PageDown)",
        [KeyCode.UpArrow] = "上方向键 (↑)",
        [KeyCode.DownArrow] = "下方向键 (↓)",
        [KeyCode.LeftArrow] = "左方向键 (←)",
        [KeyCode.RightArrow] = "右方向键 (→)",
        [KeyCode.CapsLock] = "大写锁定 (CapsLock)",
        [KeyCode.Numlock] = "小键盘锁定 (NumLock)",
        [KeyCode.ScrollLock] = "滚动锁定 (ScrollLock)",
        [KeyCode.Pause] = "暂停键 (Pause)",
        [KeyCode.Print] = "截屏键 (PrintScreen)",
        [KeyCode.LeftShift] = "左 Shift",
        [KeyCode.RightShift] = "右 Shift",
        [KeyCode.LeftControl] = "左 Ctrl",
        [KeyCode.RightControl] = "右 Ctrl",
        [KeyCode.LeftAlt] = "左 Alt",
        [KeyCode.RightAlt] = "右 Alt",
        [KeyCode.LeftCommand] = "左 Win",
        [KeyCode.RightCommand] = "右 Win",
        [KeyCode.Semicolon] = "分号 (;)",
        [KeyCode.Period] = "句号 (.)",
        [KeyCode.Comma] = "逗号 (,)",
        [KeyCode.Equals] = "等号 (=)",
        [KeyCode.Minus] = "减号 (-)",
        [KeyCode.Slash] = "斜杠 (/)",
        [KeyCode.Backslash] = "反斜杠 (\\)",
        [KeyCode.LeftBracket] = "左方括号 ([)",
        [KeyCode.RightBracket] = "右方括号 (])",
        [KeyCode.Quote] = "引号 (')",
        [KeyCode.BackQuote] = "波浪键 (`)",
        [KeyCode.KeypadEnter] = "小键盘回车",
        [KeyCode.KeypadPlus] = "小键盘 +",
        [KeyCode.KeypadMinus] = "小键盘 -",
        [KeyCode.KeypadMultiply] = "小键盘 *",
        [KeyCode.KeypadDivide] = "小键盘 /",
        [KeyCode.KeypadPeriod] = "小键盘 .",
        [KeyCode.KeypadEquals] = "小键盘 =",
        [KeyCode.Mouse0] = "鼠标左键",
        [KeyCode.Mouse1] = "鼠标右键",
        [KeyCode.Mouse2] = "鼠标中键",
        [KeyCode.Mouse3] = "鼠标侧键 4",
        [KeyCode.Mouse4] = "鼠标侧键 5",
        [KeyCode.Mouse5] = "鼠标侧键 6",
        [KeyCode.Mouse6] = "鼠标侧键 7",
        [KeyCode.AltGr] = "右 Alt (AltGr)",
        [KeyCode.Menu] = "菜单键 (Menu)",
        [KeyCode.SysReq] = "系统请求键 (SysReq)",
        [KeyCode.Break] = "中断键 (Break)"
    };

    internal static string Format(KeyboardShortcut shortcut)
    {
        if (shortcut.MainKey == KeyCode.None)
            return MapText.Get("Not set");

        var parts = shortcut.Modifiers.Select(FormatKey).Append(FormatKey(shortcut.MainKey));
        return string.Join(" + ", parts);
    }

    internal static string FormatKey(KeyCode key)
    {
        if (!MapText.IsChinese)
            return key.ToString();

        if (ChineseKeyNames.TryGetValue(key, out var name))
            return name;

        var raw = key.ToString();
        if (raw.StartsWith("Alpha") && raw.Length == 6)
            return raw[5..];
        if (raw.StartsWith("Keypad") && raw.Length > 6)
            return "小键盘 " + raw[6..];
        return raw;
    }
}
