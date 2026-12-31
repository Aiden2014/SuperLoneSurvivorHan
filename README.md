# SuperLoneSurvivorHan

> [中文文档](README.zh.md)

Complete Chinese localization mod for *Super Lone Survivor*, using runtime string interception and font atlas expansion for non-invasive translation. Includes game enhancements to fix high-framerate input bugs.

## Overview

This project provides full Simplified Chinese localization for *Super Lone Survivor*. Unlike traditional asset replacement approaches, this mod uses runtime string interception and dynamic translation to work around hardcoded string issues in the game.

Core components:

1. **Localization Mod** - BepInEx-based runtime string replacement system
2. **Game Enhancement** - Fixes vanilla high-framerate bugs, defaults to 60 FPS (configurable)
3. **Toolchain** - Complete automated pipeline for text extraction, font expansion, and translation processing

Technical features:

- Uses [Harmony](https://harmony.pardeike.net/) library to intercept game methods at runtime and replace text dynamically
- Expands game font atlas to support 2000+ Chinese characters
- Modular architecture with code split into 7 specialized manager classes
- No modification of original game files, works entirely through plugin loading

## Technical Highlights

### C# Runtime Patching

- **[Harmony Patching](https://harmony.pardeike.net/articles/patching.html)** - Uses Prefix/Postfix patterns to intercept game methods:
  - Hooks `TELEPLAY.readString()` for subtitle translation
  - Hooks `UIText.text` setter for UI text processing
  - Hooks `Resources.Load()` for font and image resource replacement
- **Modular Design** - Code split into 7 specialized classes (see Code Architecture below)
- **Frame Rate Limiting** - Uses `Application.targetFrameRate` to fix vanilla unlimited FPS input bugs

### Python Automation Pipeline

- **Resource Extraction** - Uses [AssetStudio](https://github.com/Perfare/AssetStudio) to extract font atlases and encrypted text from game package
- **Text Decryption** - [`teleplay_crypt.py`](scripts/teleplay_crypt.py) decrypts game TELEPLAY_ORIGINAL file for analysis
- **Context-Specific Extraction** - Automated extraction of area names, messenger names, psychologist messages:
  - [`extract_area_names.py`](scripts/extract_area_names.py)
  - [`extract_messenger_names.py`](scripts/extract_messenger_names.py)
  - [`extract_psycholog_messages.py`](scripts/extract_psycholog_messages.py)
- **Font Expansion** - [`extend_font_image.py`](scripts/extend_font_image.py) uses [Pillow](https://python-pillow.org/) to expand font atlas with Chinese character rendering
- **Character Analysis** - [`extract_unique_chinese_chars.py`](scripts/extract_unique_chinese_chars.py) collects all unique Chinese characters from translation files
- **Translation Merging** - [`merge_missing_strings.py`](scripts/merge_missing_strings.py) handles duplicate strings that ParaTranz cannot directly import

## Technologies and Libraries

### .NET / C#

- **[BepInEx 6.x (IL2CPP)](https://github.com/BepInEx/BepInEx)** - Unity game modding framework with IL2CPP support
- **[HarmonyLib 2.x](https://github.com/pardeike/Harmony)** - Runtime method patching library for non-invasive code injection

### Python 3.x

- **[Pillow (PIL Fork)](https://python-pillow.org/)** - Image processing library for font atlas expansion

### Reverse Engineering Tools

- **[AssetStudio](https://github.com/Perfare/AssetStudio)** - Unity asset extraction tool for exporting font atlases and game resources
- **[IDA Pro](https://hex-rays.com/ida-pro/)** - Disassembler and reverse analysis tool for analyzing game logic
- **[Il2CppDumper](https://github.com/Perfare/Il2CppDumper)** - IL2CPP game metadata extraction tool for retrieving type and method signatures
- **[UnityExplorer](https://github.com/originalnicodr/CinematicUnityExplorer)** - Runtime Unity game inspection and debugging tool for exploring game objects and components

### Translation Collaboration

- **[ParaTranz](https://paratranz.cn/)** - Non-profit localization collaboration platform

## Project Structure

```
SuperLoneSurvivorHan/
├── bin/                      # Build output directory
│   └── Debug/
├── obj/                      # Intermediate build files
├── resources/                # Translation data and font resources
├── scripts/                  # Python automation tools
└── SuperLoneSurvivorEnhance/ # Standalone game enhancement mod (for English users)
```

### Key Directories

- **[`resources/`](resources/)** - Contains all translation CSV files:
  - `strings.csv` - Main translation file (dialogue, subtitles)
  - `strings-area.csv` - Area name translations
  - `strings-item.csv` - Item name translations
  - `strings-messenger.csv` - Messenger name translations
  - `strings-noun.csv` / `strings-verb.csv` - Noun/verb translations (for dynamic combinations)
  - `strings-option.csv` - Options menu translations
  - `strings-summary.csv` - Ending summary translations
  - `strings-paratranz-missing.csv` - Duplicate strings that ParaTranz cannot import
  - `teleplay_final.csv` - Decrypted story text (for analysis)
  
- **[`scripts/`](scripts/)** - Complete automation pipeline:
  - Text decryption and extraction tools
  - Font atlas expansion tools
  - Translation data processing tools

- **[`SuperLoneSurvivorEnhance/`](SuperLoneSurvivorEnhance/)** - Standalone game enhancement mod for users who don't need localization

## Code Architecture

### Module Breakdown

Code is split into 7 specialized classes, each responsible for a specific functional domain:

#### 1. **[TranslationManager.cs](TranslationManager.cs)** - Translation Management
Manages all translation dictionaries (strings, extra, item, messenger, area, option, noun, summary) and provides unified translation lookup interface.

**Key Methods:**
- `Initialize()` - Initialize all translation dictionaries
- `TryGetTranslation()` - Look up translations
- `ShouldSkipString()` - Determine if a string should be skipped

#### 2. **[MissingStringTracker.cs](MissingStringTracker.cs)** - Missing Translation Tracking
Tracks and records missing translation strings, manages recorded strings to avoid duplicates, automatically creates CSV files to record missing content.

**Key Methods:**
- `Initialize()` - Initialize tracker
- `RecordMissingSubtitle()` - Record missing subtitles
- `RecordMissingNoun()` - Record missing nouns

**Helper Class:**
- `CsvHelper` - Provides CSV parsing and escaping utilities

#### 3. **[UITextWrapper.cs](UITextWrapper.cs)** - UI Text Wrapping
Handles automatic text wrapping logic, fixes native wrapping bugs, supports intelligent line breaking for mixed Chinese-English text.

**Key Methods:**
- `PrepareForWrapping()` - Prepare wrapping before rendering
- `RestoreOriginalState()` - Restore original state after rendering

#### 4. **[FontExtension.cs](FontExtension.cs)** - Font Extension
Extends game font system to support Chinese characters, dynamically expands character lookup tables and glyph rectangle arrays, manages Chinese character display positions.

**Key Methods:**
- `ExpandUISystem()` - Expand entire UI system
- `UpdateFontRects()` - Update font rectangle data

#### 5. **[ResourcePatcher.cs](ResourcePatcher.cs)** - Resource Replacement
Manages custom resources (fonts, textures, etc.), intercepts game resource loading to replace with custom resources.

**Key Methods:**
- `TryGetCustomTexture()` - Try to get custom texture

#### 6. **[GamePatchers.cs](GamePatchers.cs)** - Game-Specific Logic
Handles game-specific translation logic including name tag translation, verb+noun combination translation in subtitles, special handling for ending screens.

**Key Methods:**
- `TranslateNameTag()` - Translate name tags
- `TranslateSubtitleVerbNoun()` - Translate verb+noun combinations in subtitles

#### 7. **[Plugin.cs](Plugin.cs)** - Harmony Patch Coordinator
Only responsible for intercepting game methods and calling corresponding handler classes to do the actual work. Stays concise with each Patch method only making necessary calls.

### Initialization Example

```csharp
// Initialize translation
TranslationManager.Initialize();
if (TranslationManager.TryGetTranslation(text, out string translation))
{
    // Use translation
}

// Record missing translation
MissingStringTracker.Initialize();
MissingStringTracker.RecordMissingSubtitle(text);

// UI text wrapping
// Prefix
UITextWrapper.PrepareForWrapping(instance);
// Postfix
UITextWrapper.RestoreOriginalState(instance);
```

## Localization Implementation

### Why Not Directly Modify Game Assets?

The game code contains extensive hardcoded string references. Directly modifying the `TELEPLAY_ORIGINAL` file would cause:

- String comparison failures (some logic depends on exact matches)
- Loss of special markers (color codes, line break markers)
- Code logic errors (ending determination, item identification)

Therefore, a runtime interception approach is used to dynamically replace translation content when the game reads strings.

### Font Expansion Workflow

1. Use AssetStudio to extract `font.png` font atlas
2. Run [`extract_unique_chinese_chars.py`](scripts/extract_unique_chinese_chars.py) to collect all Chinese characters from translations
3. Run [`extend_font_image.py`](scripts/extend_font_image.py) to expand font atlas with Chinese glyphs
4. At runtime, [`FontExtension.cs`](FontExtension.cs) updates the game's character lookup table and glyph rectangle arrays

### Missing Translation Tracking

[`MissingStringTracker.cs`](MissingStringTracker.cs) automatically records untranslated strings to CSV files at runtime:

- Avoids duplicate recording (in-memory deduplication)
- Automatically creates files and writes headers
- Provides CSV escaping and formatting utilities (`CsvHelper` class)

## Game Enhancement Features

### Frame Rate Limiting

The vanilla game has no frame rate cap, which causes issues on high refresh rate displays:

- Hide/unhide input fails (higher framerate = higher failure probability)
- Other input responses become unstable

The enhancement mod defaults to 60 FPS. After running once, you can modify the frame rate cap in `BepInEx\config\com.aiden.superlonesurvivorenhance.cfg`.

**Recommended Value**: 60 FPS (144 FPS tested with occasional failures, 60 FPS has shown no failures)

### Usage Notes

- Steam build `27231715` for Windows x64 uses Unity `6000.3.28f1` and IL2CPP metadata 39. Use BepInEx Unity IL2CPP x64 `6.0.0-be.794` with this plugin. Build 752 cannot read this metadata.
- Close the game and move the old `BepInEx`, `dotnet`, `winhttp.dll`, `doorstop_config.ini` and `.doorstop_version` to a backup folder. Extract the full patch into the game directory. Let BepInEx generate fresh interop assemblies on first launch. You can restore your frame rate configuration from the backup.
- To build, launch the updated game once with the matching loader. Supply the `resources/unique_chinese_chars.txt` that matches `font-extend.png`. With a .NET SDK supporting C# 12, run `dotnet build SuperLoneSurvivorHan.csproj -c Release -p:GamePath="path to game"`. Include the translation tables and images in `BepInEx/plugins/resources` when packaging.
- When a script changes, the plugin reuses unambiguous matches for individual dialogue and choice commands. The original script still appears in `strings-missing.csv` for review.
- The localization mod already includes enhancement features, no need to install both DLLs
- `SuperLoneSurvivorEnhance/` is a standalone enhancement mod for English-speaking users who don't need localization

## License

### Project Code

This project is released under the **[GNU LGPL v2.1](LICENSE)** license.

### Third-Party Components

- **BepInEx**: [LGPL-2.1](https://github.com/BepInEx/BepInEx/blob/master/LICENSE)
- **HarmonyLib**: [MIT](https://github.com/pardeike/Harmony/blob/master/LICENSE)

### Translation Content

Translation content is from [ParaTranz Platform](https://paratranz.cn/projects/17628), licensed under **CC BY-NC 4.0**.

---

**Note**: This project is for educational purposes only. Please support the original game.

