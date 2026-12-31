# SuperLoneSurvivorHan

《Super Lone Survivor》完整中文汉化补丁，通过运行时动态字符串替换和字体图集扩展实现无侵入式翻译。同时包含游戏增强补丁，修复高帧率下的输入失效等问题。

## 项目概述

本项目为独立游戏《Super Lone Survivor》提供完整的中文本地化支持。与传统资源包替换方案不同，本补丁采用运行时字符串拦截和动态翻译的方式，避免了游戏硬编码字符串带来的兼容性问题。

核心组件：

1. **汉化补丁** - 基于 BepInEx 的运行时字符串替换系统
2. **游戏增强** - 修复原版高帧率 bug，默认限制 60 FPS（可配置）
3. **工具链** - 完整的文本提取、字体扩展和翻译处理自动化流程

技术特点：

- 使用 [Harmony](https://harmony.pardeike.net/) 库在运行时拦截游戏方法，动态替换文本内容
- 扩展游戏字体图集以支持 2000+ 中文字符
- 模块化架构设计，代码按功能拆分为 7 个独立管理类
- 不修改游戏原始文件，仅通过插件加载实现功能

## 技术亮点

### C# 运行时补丁

- **[Harmony Patching](https://harmony.pardeike.net/articles/patching.html)** - 使用 Prefix/Postfix 模式拦截游戏方法：
  - 拦截 `TELEPLAY.readString()` 实现字幕翻译
  - 拦截 `UIText.text` setter 处理 UI 文本
  - 拦截 `Resources.Load()` 替换字体和图片资源
- **模块化设计** - 代码按功能拆分为 7 个独立类（详见下方代码架构）
- **帧率限制** - 通过 `Application.targetFrameRate` 修复原版无限帧率导致的输入失效 bug

### Python 自动化工具链

- **资源提取** - 使用 [AssetStudio](https://github.com/Perfare/AssetStudio) 从游戏包提取字体图集和加密文本
- **文本解密** - [`teleplay_crypt.py`](scripts/teleplay_crypt.py) 解密游戏 TELEPLAY_ORIGINAL 文件用于分析
- **特定词提取** - 自动提取区域名、信使名、心理医生消息等上下文相关文本：
  - [`extract_area_names.py`](scripts/extract_area_names.py)
  - [`extract_messenger_names.py`](scripts/extract_messenger_names.py)
  - [`extract_psycholog_messages.py`](scripts/extract_psycholog_messages.py)
- **字体扩展** - [`extend_font_image.py`](scripts/extend_font_image.py) 使用 [Pillow](https://python-pillow.org/) 扩展字体图集，支持中文字符渲染
- **字符分析** - [`extract_unique_chinese_chars.py`](scripts/extract_unique_chinese_chars.py) 统计翻译文件中所有唯一中文字符
- **翻译合并** - [`merge_missing_strings.py`](scripts/merge_missing_strings.py) 处理 ParaTranz 无法直接导入的重复字符串

## 使用的技术与库

### .NET / C#

- **[BepInEx 6.x (IL2CPP)](https://github.com/BepInEx/BepInEx)** - Unity 游戏模组框架，支持 IL2CPP 编译的游戏
- **[HarmonyLib 2.x](https://github.com/pardeike/Harmony)** - 运行时方法补丁库，实现无侵入式代码注入

### Python 3.x

- **[Pillow (PIL Fork)](https://python-pillow.org/)** - 图像处理库，用于扩展字体图集

### 逆向工程工具

- **[AssetStudio](https://github.com/Perfare/AssetStudio)** - Unity 资源提取工具，用于导出字体图集和游戏资源
- **[IDA Pro](https://hex-rays.com/ida-pro/)** - 反汇编和逆向分析工具，用于分析游戏逻辑
- **[Il2CppDumper](https://github.com/Perfare/Il2CppDumper)** - IL2CPP 游戏元数据提取工具，用于获取类型和方法签名
- **[UnityExplorer](https://github.com/originalnicodr/CinematicUnityExplorer)** - 运行时 Unity 游戏检查和调试工具，用于探索游戏对象和组件

### 翻译协作

- **[ParaTranz](https://paratranz.cn/)** - 无偿汉化协作平台

## 项目结构

```
SuperLoneSurvivorHan/
├── bin/                      # 编译输出目录
│   └── Debug/
├── obj/                      # 中间编译文件
├── resources/                # 翻译数据和字体资源
├── scripts/                  # Python 自动化工具
└── SuperLoneSurvivorEnhance/ # 独立游戏增强补丁（英文用户）
```

### 核心目录说明

- **[`resources/`](resources/)** - 包含所有翻译 CSV 文件：
  - `strings.csv` - 主翻译文件（游戏对话、字幕）
  - `strings-area.csv` - 区域名称翻译
  - `strings-item.csv` - 物品名称翻译
  - `strings-messenger.csv` - 信使名字翻译
  - `strings-noun.csv` / `strings-verb.csv` - 名词/动词翻译（用于动态组合）
  - `strings-option.csv` - 选项界面翻译
  - `strings-summary.csv` - 结局统计翻译
  - `strings-paratranz-missing.csv` - ParaTranz 平台无法导入的重复字符串
  - `teleplay_final.csv` - 解密后的剧情文本（分析用）
  
- **[`scripts/`](scripts/)** - 完整的自动化工具链：
  - 文本解密和提取工具
  - 字体图集扩展工具
  - 翻译数据处理工具

- **[`SuperLoneSurvivorEnhance/`](SuperLoneSurvivorEnhance/)** - 独立的游戏增强补丁，供不需要汉化的英文玩家使用

## 代码架构

### 模块划分

代码按功能拆分为 7 个独立类，每个类负责一个明确的功能领域：

#### 1. **[TranslationManager.cs](TranslationManager.cs)** - 翻译管理
管理所有翻译字典（strings, extra, item, messenger, area, option, noun, summary），提供统一的翻译查找接口。

**主要方法：**
- `Initialize()` - 初始化所有翻译字典
- `TryGetTranslation()` - 查找翻译
- `ShouldSkipString()` - 判断是否应该跳过某个字符串

#### 2. **[MissingStringTracker.cs](MissingStringTracker.cs)** - 缺失翻译追踪
追踪和记录缺失的翻译字符串，管理已记录的字符串避免重复，自动创建 CSV 文件记录缺失内容。

**主要方法：**
- `Initialize()` - 初始化追踪器
- `RecordMissingSubtitle()` - 记录缺失的字幕
- `RecordMissingNoun()` - 记录缺失的名词

**辅助类：**
- `CsvHelper` - 提供 CSV 格式解析和转义功能

#### 3. **[UITextWrapper.cs](UITextWrapper.cs)** - UI 文本换行处理
处理 UI 文本的自动换行逻辑，解决原生换行 Bug，支持中英文混排的智能断行。

**主要方法：**
- `PrepareForWrapping()` - 在渲染前准备换行
- `RestoreOriginalState()` - 渲染后恢复原始状态

#### 4. **[FontExtension.cs](FontExtension.cs)** - 字体扩展
扩展游戏字体系统以支持中文字符，动态扩容字符查找表和字形矩形数组，管理中文字符的显示位置。

**主要方法：**
- `ExpandUISystem()` - 扩展整个 UI 系统
- `UpdateFontRects()` - 更新字体矩形数据

#### 5. **[ResourcePatcher.cs](ResourcePatcher.cs)** - 资源替换
管理自定义资源（字体、贴图等），拦截游戏资源加载，替换为自定义资源。

**主要方法：**
- `TryGetCustomTexture()` - 尝试获取自定义贴图

#### 6. **[GamePatchers.cs](GamePatchers.cs)** - 游戏特定逻辑
处理游戏特定的翻译逻辑，包括名字标签翻译、字幕中的动词+名词组合翻译、结局界面的特殊处理。

**主要方法：**
- `TranslateNameTag()` - 翻译名字标签
- `TranslateSubtitleVerbNoun()` - 翻译字幕中的动词+名词

#### 7. **[Plugin.cs](Plugin.cs)** - Harmony 补丁协调层
只负责拦截游戏方法，调用对应的处理类完成实际工作。保持简洁，每个 Patch 方法只做必要的调用。

### 初始化示例

```csharp
// 初始化翻译
TranslationManager.Initialize();
if (TranslationManager.TryGetTranslation(text, out string translation))
{
    // 使用翻译
}

// 记录缺失翻译
MissingStringTracker.Initialize();
MissingStringTracker.RecordMissingSubtitle(text);

// UI 文本换行
// Prefix
UITextWrapper.PrepareForWrapping(instance);
// Postfix
UITextWrapper.RestoreOriginalState(instance);
```

## 汉化实现原理

### 为什么不直接修改游戏资源？

游戏代码中存在大量硬编码字符串引用，直接修改 `TELEPLAY_ORIGINAL` 文件会导致：

- 字符串比对失败（部分逻辑依赖精确匹配）
- 特殊标记丢失（如颜色代码、换行标记）
- 代码逻辑错误（如结局判定、物品识别）

因此采用运行时拦截方案，在游戏读取字符串时动态替换翻译内容。

### 字体扩展流程

1. 使用 AssetStudio 提取 `font.png` 字体图集
2. 运行 [`extract_unique_chinese_chars.py`](scripts/extract_unique_chinese_chars.py) 统计所有翻译中的中文字符
3. 运行 [`extend_font_image.py`](scripts/extend_font_image.py) 扩展字体图集，添加中文字形
4. 在运行时通过 [`FontExtension.cs`](FontExtension.cs) 更新游戏的字符查找表和字形矩形数组

### 缺失翻译追踪

[`MissingStringTracker.cs`](MissingStringTracker.cs) 在运行时自动记录未翻译的字符串到 CSV 文件：

- 避免重复记录（内存去重）
- 自动创建文件和写入头部
- 提供 CSV 转义和格式化工具类（`CsvHelper`）

## 游戏增强功能

### 帧率限制

原版游戏未限制帧率，在高刷新率显示器上会导致：

- 躲藏/退出躲藏按键失效（帧率越高失效概率越大）
- 其他输入响应不稳定

增强补丁默认限制为 60 FPS，运行一次后可在 `BepInEx\config\com.aiden.superlonesurvivorenhance.cfg` 修改帧率上限。

**建议值**：60 FPS（144 FPS 测试仍有小概率失效）

### 使用说明

- Steam Windows x64 构建 `27231715` 使用 Unity `6000.3.28f1` 和 IL2CPP 元数据 39。本版汉化配套 BepInEx Unity IL2CPP x64 `6.0.0-be.794`。旧版 752 无法读取此格式，只换汉化 DLL 仍会启动失败。
- 升级时先退出游戏，将旧的 `BepInEx`、`dotnet`、`winhttp.dll`、`doorstop_config.ini` 和 `.doorstop_version` 移到备份目录，再把完整补丁包解压到游戏根目录。首次启动会重新生成 `BepInEx/interop`，请勿复制旧版生成文件。自定义帧率配置可以从备份恢复。
- 从源码构建前，先用配套加载器启动新版游戏一次。准备与 `font-extend.png` 对应的 `resources/unique_chinese_chars.txt`，使用支持 C# 12 的 .NET SDK 运行 `dotnet build SuperLoneSurvivorHan.csproj -c Release -p:GamePath="游戏根目录"`。发布时还需附带 `BepInEx/plugins/resources` 中的翻译表和图片。
- 新版脚本优先匹配整段译文。整段未匹配时，仅复用有唯一译文的相同对白和选项，保留新版脚本逻辑。`strings-missing.csv` 记录未整段匹配的原文，其中可能包含已部分翻译的脚本和内部标识。
- 汉化补丁已包含增强功能，无需同时安装两个 DLL
- `SuperLoneSurvivorEnhance/` 为独立增强补丁，供英文玩家使用

## 更新 ParaTranz 翻译表

用 Python 3.9+ 读取运行时采集文件。每行依次为房间名、制表符、UTF-8 原文的 Base64。默认从本地 `resources` 加载旧表，可用 `--resources` 指定另一份解压的译文。输出目录必须尚不存在。

~~~powershell
python scripts/prepare_paratranz.py obj/story-review/current.tsv bin/Release/ParaTranz-27231715
~~~

- `upload.zip` 只包含 `upload/` 里的 8 张无表头 CSV。先传到项目的新目录，按文件核对 `counts.csv` 中的总数。已沿用数包括原译相同的内部标识，平台翻译进度可能不同。
- Key 通常取原文。长文本取最多 238 字符的前缀、下划线和完整 UTF-8 原文的 SHA-256 前 16 位十六进制字符。含控制字符、首尾空白或恰为 key 的原文也用摘要，避免 Key 经清理或表头识别后丢失。第二列始终保留完整原文。
- 主表以本次采集为准，合并旧主表及可选的 `strings-paratranz-missing.csv` 后按原文精确匹配。辅助表保留旧条目，补充从脚本识别的名称及结算文本候选。
- `review.csv` 中的相似译文只供人工参考。翻译对白时保留新脚本的分支、变量和物品标识。`old-only.csv` 列出本次未采集到的旧主表原文，未采集到并不代表已从游戏中删除。核对表不上传，含空译文的上传表也不要直接替换游戏补丁资源。

## 许可证

### 本项目代码

本项目采用 **[GNU LGPL v2.1](LICENSE)** 协议发布。

### 第三方组件

- **BepInEx**: [LGPL-2.1](https://github.com/BepInEx/BepInEx/blob/master/LICENSE)
- **HarmonyLib**: [MIT](https://github.com/pardeike/Harmony/blob/master/LICENSE)

### 翻译内容

翻译内容来自 [ParaTranz 平台](https://paratranz.cn/projects/17628)，采用 **CC BY-NC 4.0** 协议。

---

**注意**：本项目仅供学习交流使用，请支持正版游戏。
