# MioCollect · MIO 全收集地图

在《MIO: Memories in Orbit》的原生地图里查看收集进度。按 **M** 打开地图，彩色菱形会标出还没取得的目标。按 **F6** 展开中文缺项清单，按 **F7** 只看某一类物品。插件直接读取当前游戏进度，无需上传存档。

**[下载 MioCollect 0.1 测试版](https://github.com/adfdsfvb3/MioCollect/releases/download/v0.1.0/MioCollect-0.1.zip)**　·　[发布记录与文件校验](https://github.com/adfdsfvb3/MioCollect/releases/tag/v0.1.0)　·　[反馈问题](https://github.com/adfdsfvb3/MioCollect/issues)

> 剧透提示　截图与插件均可能显示未探索的地点、物品名称和首领。

![Steam 实机截图，原生地图上的收集进度、缺项清单与彩色标记](docs/map.jpg)

## 安装

适用 **Windows x64、Steam Build 22054367（r21756）**。其他版本尚未验证。请先退出游戏并备份存档。

1. 确认已安装 [.NET 8 Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0)。在 Steam 库里右键 MIO，选择「管理 → 浏览本地文件」，找到 `mio.exe` 所在的文件夹。
2. 从 [Mod Loader 2.0.3 发布页](https://github.com/MIO-Modding/mod-loader/releases/tag/2.0.3) 下载 `mio-mod-loader.zip`，解压到游戏根目录。确认 `winhttp.dll` 和 `mio-mod-loader` 文件夹与 `mio.exe` 同级。
3. 在游戏根目录新建 `mods` 文件夹。从 [Modding API 2.0.3 发布页](https://github.com/MIO-Modding/mio-modding-api/releases/tag/2.0.3) 下载 `MioModdingApi.zip`，将压缩包内的文件解压到 `mods\MioModdingApi\`。已安装匹配版本前置的玩家可以跳过这两步。
4. 下载上方的 **MioCollect-0.1.zip**，把压缩包里的整个 `MioCollect` 文件夹放入 `mods`。GitHub 自动生成的 Source code 包只含源码。
5. 从 Steam 正常启动游戏。进入已有存档，打开原生地图。

```text
MIO/
├── mio.exe
├── winhttp.dll
├── mio-mod-loader/
│   └── MioBinds.dll 等前置文件
└── mods/
    ├── MioModdingApi/
    │   ├── MioModdingApi.dll
    │   └── mod.json
    └── MioCollect/
        ├── MioCollect.dll
        └── mod.json
```

## 地图操作

| 默认按键 | 功能 |
| --- | --- |
| M | 打开原生地图 |
| F6 | 在简洁模式、缺项清单、隐藏之间切换 |
| F7 | 循环切换有缺项的类别，最后回到全部 |
| F8 / F9 | 查看上一页或下一页，每页 8 项 |
| 方向键、Q / E | 使用游戏原有的平移和缩放 |

将菱形移近屏幕中央可查看名称和提示。打开清单后，当前页的可见点位会放大并高亮为金色。多个目标可能共用一个商店或对话位置。编辑原生标记时，收集提示会暂时隐藏。

| 标记颜色 | 目标 |
| --- | --- |
| 蓝色 | 护符、扩容 |
| 金色 | 老旧核心、蜡烛、钥匙、序列号 |
| 珊瑚红 | 首领、镀层、先祖遗产 |
| 青色 | 网络点、监管者、能力 |
| 紫色 | 古董、鉴定、记忆、日志等 |

## 统计范围与局限

- 完成度按本插件的 **255 项**等权计算。古董获取和鉴定分别计数，网络点和监管者也分别计数。首领按击败记录判断，已花掉的老旧核心仍计入。清单不覆盖可重复资源、普通母贝、全部对话或全部成就。
- **252 项有地图提示**。部分点位使用邻近地图边界、商店、对话或剧情区域作参照，尚未逐点走访。自我意识、序列号片段 04、地堡钥匙仅在清单中显示。
- “周边”按目标最近的网络点分组，可能跨房间或区域。“本屏缺”受当前筛选和视野影响。
- 可在游戏设置的 Mods 页停用或改键。底部提示始终显示默认键。其他修改原生地图的 Mod 可能存在冲突。

## 排查与卸载

如果没有显示，请核对文件层级和版本，查看游戏目录下的 `modconfig\local.mio.collect\status.log`。版本校验失败时插件会停用。反馈问题时请附游戏版本、现象和复现步骤，避免公开存档或个人路径。

卸载时退出游戏，把 `mods\MioCollect` 移出游戏目录即可。保留其他 Mod 依赖的社区前置。

## 从源码构建

在装有 VS 2022 Build Tools（Roslyn C# 编译器）、.NET 8 x64 和上述两个社区前置的 Windows 上，打开 PowerShell 7，在仓库根目录运行以下命令。把示例路径换成你的游戏目录。

```powershell
$env:MIO_GAME_DIR = 'D:\SteamLibrary\steamapps\common\MIO'
.\build.ps1 -Game $env:MIO_GAME_DIR
```

编译结果位于 `dist\MioCollect\`。仓库已附 `catalog.tsv`。仅需重新生成清单时，使用 Python 3.14 并取得指定版本的参考清单。

```powershell
git clone https://github.com/The-Black-Lodge/mio-save-analyzer.git research/analyzer
git -C research/analyzer checkout 4d8958ae9aea71529a7cc6175983244c53327e78
python catalog.py
python check.py
```

## 致谢

- [NativeMapTeleport](https://github.com/toph947/NativeMapTeleport) 提供渲染接口、矩阵换算和版本检查参考。本插件不含传送功能。
- [MIO Save Analyzer](https://github.com/The-Black-Lodge/mio-save-analyzer) 提供参考条目和测试存档。
- [MIO Decomp CLI](https://github.com/MIO-Modding/mio-decomp-cli) 提供 GIN 文件结构参考。[MIO Archipelago](https://github.com/ShackledMars261/mio-archipelago) 用于对照部分来源。
- 相关 MIT 许可声明随 [插件文件](dist/MioCollect) 附带。游戏名称、画面及相关素材归各自权利人所有。本项目为非官方玩家 Mod。
