using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SuperLoneSurvivorHan;

/// <summary>
/// 处理字体扩展以支持中文字符
/// </summary>
public static class FontExtension
{
    private const int ORIGINAL_CHAR_LENGTH = 91;

    public static void ExpandUISystem()
    {
        try
        {
            if (UI.chrLookup == null)
            {
                Plugin.Log.LogWarning("UI.chrLookup is null, skipping expansion");
                return;
            }

            LogCharLookup();

            string uniqueChineseChars = ResourceLoader.GetUniqueChineseChars();
            var oldLookup = UI.chrLookup;
            int newCharCount = ORIGINAL_CHAR_LENGTH + uniqueChineseChars.Length;
            int fontCount = UIText.fontNames.Length;

            Plugin.Log.LogInfo($"Expanding UI System: Chars={newCharCount}, Fonts={fontCount}");

            ExpandChrLookup(oldLookup, uniqueChineseChars, newCharCount);
            ExpandRectsArray(newCharCount, fontCount);
            ReadAllFonts(fontCount);

            Plugin.Log.LogInfo("UI expansion completed successfully!");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Exception in UI expansion: {ex.Message}");
            Plugin.Log.LogError($"Stack trace: {ex.StackTrace}");
        }
    }

    private static void LogCharLookup()
    {
        for (int i = 0; i < UI.chrLookup.Length; i++)
        {
            Plugin.Log.LogInfo($"UI.chrLookup[{i}] = 0x{UI.chrLookup[i]:X}");
        }
    }

    private static void ExpandChrLookup(Il2CppStructArray<uint> oldLookup, string uniqueChineseChars, int newCharCount)
    {
        Plugin.Log.LogInfo("Expanding chrLookup array...");
        var newLookup = new Il2CppStructArray<uint>(newCharCount);
        
        for (int i = 0; i < Math.Min(oldLookup.Length, ORIGINAL_CHAR_LENGTH); i++)
        {
            newLookup[i] = oldLookup[i];
        }
        
        for (int i = 0; i < uniqueChineseChars.Length; i++)
        {
            newLookup[ORIGINAL_CHAR_LENGTH + i] = uniqueChineseChars[i];
        }
        
        UI.chrLookup = newLookup;
        Plugin.Log.LogInfo("chrLookup expanded successfully");
    }

    private static void ExpandRectsArray(int newCharCount, int fontCount)
    {
        Plugin.Log.LogInfo("Expanding UIText.rects array...");

        IntPtr rectClassPtr = Il2CppClassPointerStore<Rect>.NativeClassPtr;
        IntPtr rectArrayClassPtr = GetRectArrayClassPtr(rectClassPtr);

        if (rectArrayClassPtr == IntPtr.Zero)
        {
            Plugin.Log.LogError("Failed to get Rect[,] class pointer, aborting");
            return;
        }

        ulong[] dims = new ulong[] { (ulong)fontCount, (ulong)newCharCount };
        ulong[] bounds = new ulong[] { 0, 0 };

        IntPtr newArrayPtr = IL2CPP.il2cpp_array_new_full(rectArrayClassPtr, ref dims[0], ref bounds[0]);

        if (newArrayPtr == IntPtr.Zero)
        {
            Plugin.Log.LogError("il2cpp_array_new_full returned null pointer");
            return;
        }

        UIText.rects = new Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase(newArrayPtr);
        Plugin.Log.LogInfo("UIText.rects expanded successfully");
    }

    private static IntPtr GetRectArrayClassPtr(IntPtr rectClassPtr)
    {
        IntPtr rectArrayClassPtr = IntPtr.Zero;
        
        try
        {
            rectArrayClassPtr = Il2CppClassPointerStore<Rect[,]>.NativeClassPtr;
            Plugin.Log.LogInfo($"Method 1 - Rect[,] class pointer: 0x{rectArrayClassPtr.ToInt64():X}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Method 1 failed: {ex.Message}");
        }

        if (rectArrayClassPtr == IntPtr.Zero)
        {
            Plugin.Log.LogInfo("Trying method 2: il2cpp_array_class_get");
            rectArrayClassPtr = IL2CPP.il2cpp_array_class_get(rectClassPtr, 2);
            Plugin.Log.LogInfo($"Method 2 - Rect[,] class pointer: 0x{rectArrayClassPtr.ToInt64():X}");
        }

        return rectArrayClassPtr;
    }

    private static void ReadAllFonts(int fontCount)
    {
        Plugin.Log.LogInfo("Reading all fonts...");
        for (int i = 0; i < fontCount; i++)
        {
            Plugin.Log.LogInfo($"Reading font {i}...");
            UIText.readFont(i);
        }
    }

    public static void UpdateFontRects(int fontIndex)
    {
        Plugin.Log.LogInfo($"Updating font rects for font {fontIndex}");

        var rectsFieldInfo = typeof(UIText).GetField("NativeFieldInfoPtr_rects",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (rectsFieldInfo == null)
        {
            Plugin.Log.LogError("Cannot find NativeFieldInfoPtr_rects field");
            return;
        }

        IntPtr rectsFieldPtr = (IntPtr)rectsFieldInfo.GetValue(null);
        if (rectsFieldPtr == IntPtr.Zero)
        {
            Plugin.Log.LogError("NativeFieldInfoPtr_rects is zero");
            return;
        }

        IntPtr rectsArrayPtr = IntPtr.Zero;
        unsafe
        {
            IL2CPP.il2cpp_field_static_get_value(rectsFieldPtr, &rectsArrayPtr);
        }

        var rects = new Il2CppStructArray<Rect>(rectsArrayPtr);
        Plugin.Log.LogInfo($"Rects array length: {rects.Length}");

        int charCount = UIText.chrLookup.Length;
        for (int yOffset = 0; yOffset <= (charCount - ORIGINAL_CHAR_LENGTH) / 100; yOffset++)
        {
            for (int xOffset = 0; xOffset < Math.Min(100, charCount - ORIGINAL_CHAR_LENGTH - yOffset * 100); xOffset++)
            {
                int charIndex = ORIGINAL_CHAR_LENGTH + yOffset * 100 + xOffset;
                rects[charIndex + (fontIndex * charCount)] = new Rect(xOffset * 10 + 1, (1 + yOffset) * 10, 10, 9);
            }
        }
    }
}
