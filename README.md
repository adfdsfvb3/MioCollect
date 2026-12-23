# MioCollect · MIO 全收集地图

**0.3.2 版**在《MIO: Memories in Orbit》的原生地图里默认跟随角色所在区域，拖动地图时保留本区统计。同时按 **LT + RT**、按 **F3** 或点击「全图收集度」可查看全图进度和按区域排列的缺项，再次操作返回本区。左侧清单与地图上的金色编号对应，已收集项会从清单和 Mod 标记中消失。插件直接读取当前游戏进度，无需上传存档。

**[下载 MioCollect 0.3.2 安装包](https://github.com/adfdsfvb3/MioCollect/releases/download/v0.3.2/MioCollect-0.3.2.zip)**　·　[安装说明](#安装)　·　[更新记录](https://github.com/adfdsfvb3/MioCollect/releases)　·　[反馈问题](https://github.com/adfdsfvb3/MioCollect/issues)

> 剧透提示　截图与插件均可能显示未探索的地点、物品名称和首领。

**全图模式**　左侧清单按区域排列。图中全图还缺 45 项，其中 31 项在当前视野内，金色编号对应清单的这一页。

![Steam 实机截图，MIO 原生地图的全图收集度、区域名称和金色编号](docs/world.jpg)

**本区模式**　制造厂已收集 7/10，剩余的蜡烛、镀层部件和首领单独列出。点击底部「全图收集度」即可换回全图。

![Steam 实机截图，制造厂缺项和键鼠快捷键栏](docs/map.jpg)

## 安装

适用 **Windows x64、Steam Build 22054367（r21756）**。插件会在加载时校验游戏和前置文件，版本不匹配时会停用。请先退出游戏并备份存档。

1. 确认已安装 [.NET 8 Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0)。在 Steam 库里右键 MIO，选择「管理 → 浏览本地文件」，找到 `mio.exe` 所在的文件夹。
2. 从 [Mod Loader 2.0.3 发布页](https://github.com/MIO-Modding/mod-loader/releases/tag/2.0.3) 下载 `mio-mod-loader.zip`，解压到游戏根目录。确认 `winhttp.dll` 和 `mio-mod-loader` 文件夹与 `mio.exe` 同级。
3. 在游戏根目录新建 `mods` 文件夹。从 [Modding API 2.0.3 发布页](https://github.com/MIO-Modding/mio-modding-api/releases/tag/2.0.3) 下载 `MioModdingApi.zip`，将压缩包内的文件解压到 `mods\MioModdingApi\`。已安装匹配版本前置的玩家可以跳过这两步。
4. 下载 **MioCollect-0.3.2.zip**，把压缩包里的整个 `MioCollect` 文件夹放入 `mods`。升级时可覆盖同名插件文件。GitHub 自动生成的 Source code 包只含源码。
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

打开原生地图（键盘 **M**）后，底部会显示最近使用的操作方式。键盘和鼠标共用快捷键栏，移动鼠标不会隐藏 F 键。用左键直接点击按键或下方文字，悬停在地图标记上可查看详情。使用手柄时，提示栏自动换成手柄键位。

可在设置的 Mods 页改键，或打开「改为跟随地图中心」。当游戏没有提供可识别的房间时，插件也会按地图中心判断区域。默认还可把右摇杆垂直按下约半秒切换全图。给全图功能单独绑定手柄按键后，右摇杆只负责切换类别。两扳机组合键有独立开关。

| 手柄 | 键盘 | 功能 |
| --- | --- | --- |
| 同时按 LT + RT（Switch 上为 ZL + ZR） | F3 | 全图与本区切换，重置类别和页码 |
| 按下左摇杆 L3 | F6 | 清单 → 简洁 → 隐藏 → 清单。手动选区时先恢复跟随 |
| 短按右摇杆 R3 | F7 | 只在当前统计范围尚有缺项的类别和「全部」之间切换 |
| 十字键上 / 下 | F4 / F5 | 手动查看上个 / 下个区域的进度和缺项，地图位置不变 |
| 十字键左 / 右 | F8 / F9 | 清单上一页 / 下一页，每页 8 项 |
| 左摇杆 | 方向键 | 平移地图 |
| 单独按左或右扳机 | Q / E | 缩放地图 |

两个扳机一起按住只切换一次。要再次切换，先松开两个扳机再同按。L3 和 R3 指将左、右摇杆帽垂直按下，像按按钮一样。

**隐藏后怎么恢复？** 按一次 L3 或 F6，用鼠标点击底部恢复提示，或关掉地图再打开。重新打开地图会恢复跟随并清除分类和页码。编辑游戏原生标记时，收集提示会暂时隐藏。

将菱形移近屏幕中央可查看名称和提示。当页目标用金色编号标出，共用地点的条目可能共用编号。清单标明「本屏」「屏外」或「仅清单」。已收齐的区域只显示进度和操作提示。游戏原有的白色图标和玩家标记会保留。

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
- 以游戏房间边界和场景名称归并为 **19 个区域**。百分比按本区已取得数除以本区条目数计算，属于 Mod 统计。边界、过渡房间和无精确坐标的目标可能归到邻近区域。区域总数不受分类筛选影响，「本屏缺」只计筛选后落在视野内的目标。
- 部分游戏字体会把「鉴定」显示成「 定」。同一地点的古董鉴定条目可能共用编号。
- 其他修改原生地图的 Mod 可能存在冲突。

## 排查与卸载

如果没有显示，请核对文件层级和版本，查看游戏目录下的 `modconfig\local.mio.collect\status.log`。版本校验失败时插件会停用。反馈问题时请附游戏版本、现象和复现步骤，避免公开存档或个人路径。

卸载时退出游戏，把 `mods\MioCollect` 移出游戏目录即可。保留其他 Mod 依赖的社区前置。

## 从源码构建

在装有 VS 2022 Build Tools（Roslyn C# 编译器）、.NET 8 x64 和上述两个社区前置的 Windows 上，打开 PowerShell 7，在仓库根目录运行以下命令。把示例路径换成你的游戏目录。

```powershell
$env:MIO_GAME_DIR = 'D:\SteamLibrary\steamapps\common\MIO'
.\build.ps1 -Game $env:MIO_GAME_DIR
.\tests\run.ps1 -Game $env:MIO_GAME_DIR
```

编译结果位于 `dist\MioCollect\`。仓库已附 `catalog.tsv`、`zones.tsv` 和 `regions.tsv`。仅需重新生成清单时，使用 Python 3.14 并取得指定版本的参考清单。

```powershell
git clone https://github.com/The-Black-Lodge/mio-save-analyzer.git research/analyzer
git -C research/analyzer checkout 4d8958ae9aea71529a7cc6175983244c53327e78
python catalog.py
python regions.py
python check.py
```

## 致谢

- [NativeMapTeleport](https://github.com/toph947/NativeMapTeleport) 提供渲染接口、矩阵换算和版本检查参考。本插件不含传送功能。
- [MIO Save Analyzer](https://github.com/The-Black-Lodge/mio-save-analyzer) 提供参考条目和测试存档。
- [MIO Decomp CLI](https://github.com/MIO-Modding/mio-decomp-cli) 提供 GIN 文件结构参考。[MIO Archipelago](https://github.com/ShackledMars261/mio-archipelago) 用于对照部分来源。
- 相关 MIT 许可声明随 [插件文件](dist/MioCollect) 附带。游戏名称、画面及相关素材归各自权利人所有。本项目为非官方玩家 Mod。
