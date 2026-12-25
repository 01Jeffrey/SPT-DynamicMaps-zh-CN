# SPT Dynamic Maps 中文版

适用于 **SPT 5.0 / EFT 48982**。游戏语言设为中文时，地图界面、标记和插件选项自动显示中文，其他语言沿用原版英文。客户端与服务端版本均为 1.4.1。

这是基于 [acidphantasm/SPT-DynamicMaps 的 5.0x-dev 分支](https://github.com/acidphantasm/SPT-DynamicMaps/tree/45d317168deaa14f7babbeef4dcf02d3d962719b) 制作的非官方中文本地化版本。原项目由 mpstark 创建，dirtbikercj、acidphantasm 等开发者参与维护。

## 安装

最新安装包位于 [GitHub Releases](https://github.com/01Jeffrey/SPT-DynamicMaps-zh-CN/releases)。

1. 退出游戏并关闭 SPT 服务端。
2. 将压缩包中的 `BepInEx` 和 `SPT_Runtime` 两个文件夹解压到含有 `EscapeFromTarkov.exe` 的游戏根目录。使用模组管理器时可直接导入包含这两个文件夹的压缩包。
3. 如果之前修改过 `SPT_Runtime/user/mods/mpstark-dynamicmaps/config.json`，升级时保留自己的配置。
4. 启动服务端和游戏，在游戏的语言设置中选择中文并应用。打开物品栏的地图页，确认地图列表显示“海关”“中心区”等中文名称。

## 语言与快捷键

插件默认跟随游戏语言自动切换：SPT 中文代码（`ch`、`zh`、`zh-CN` 等）自动显示简体中文，其他语言显示原版英文。你也可以在 `F12` 配置窗口的 `1. 常规 → 界面语言` 中随时在 **跟随游戏语言 / 简体中文 / English** 之间手动切换，修改后 F12 菜单与地图界面会立即同步刷新。

地图标注、撤离点、动态标记、六种新增地图物品，以及 F12 插件设置中的分类、选项名、说明、开关（已启用/已禁用）、快捷键键名、清除/重置按钮、滑块与颜色控件均已汉化。店名、钥匙编号和玩家昵称等保留原文；第三方内容缺少对应译文时保留可用的原文。配置文件继续使用原来的英文键名和选项值，切换回英文时自动还原原版界面。

| 功能 | 当前安装或插件默认键位 | 在设置中查找 |
| --- | --- | --- |
| 打开模组设置 | F12 | Configuration Manager → General → Show config manager |
| 快速查看地图 | M | DynamicMaps → 战局内 → 快速查看地图快捷键 |
| 显示或隐藏小地图 | End | DynamicMaps → 小地图 → 小地图开关键 |
| 拖动小地图 | 左 Ctrl + 左 Shift + Z | DynamicMaps → 小地图 → 移动小地图快捷键 |

以上按键均可修改。打开设置窗口，找到对应选项，点击当前键位并按下想用的按键或组合键。修改第一项会影响所有插件共用的设置窗口。若忘记设置窗口的快捷键，退出游戏后可在 `BepInEx/config/com.bepis.bepinex.configurationmanager.cfg` 的 `[General]` 段查看或修改 `Show config manager = F12`。

## 编译和检查

先运行一次 SPT，让 BepInEx 生成所需的 interop 程序集。安装 .NET 10 SDK，在项目根目录用 PowerShell 7.6 或更高版本执行以下命令。默认仅生成安装包，不会写入游戏目录。

```powershell
$env:SPT_GAME_DIR = Read-Host '请输入 SPT 游戏根目录'
dotnet build Plugin/DynamicMaps.csproj -c Release
./Tests/Localization.Tests.ps1
```

构建输出位于 `Plugin/release/`。也可用 MSBuild 参数 `TarkovDir` 指定游戏目录。插件中文词条在 `Plugin/Localization/Chinese.json`，会嵌入客户端 DLL。新增地图物品的中文名称和说明在 `Server/DynamicMapsServer.cs`。

## 许可与署名

客户端和服务端代码沿用上游的 MIT 许可，见 [Plugin/LICENSE](Plugin/LICENSE) 和 [Server/LICENSE](Server/LICENSE)。地图图层及图标保留各自的署名和许可，部分图层采用 CC BY-NC-SA 4.0。分发时请保留各地图目录中的许可文件，另见[图标署名](Plugin/Resources/Markers/marker_credits.txt)和[上游说明](Plugin/README.md)。
