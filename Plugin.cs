using System;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace SuperLoneSurvivorHan;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;

    public override void Load()
    {
        Log = base.Log;
        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

        Harmony.CreateAndPatchAll(typeof(Hooks));
    }

}

/// <summary>
/// Harmony Patch coordinator class
/// </summary>
public static class Hooks
{
    [HarmonyPatch(typeof(TELEPLAY), nameof(TELEPLAY.readString))]
    [HarmonyPostfix]
    public static void TELEPLAY_readString_Postfix(ref string __result)
    {
        if (string.IsNullOrEmpty(__result)) return;

        TranslationManager.Initialize();
        MissingStringTracker.Initialize();

        if (TranslationManager.TryGetTranslation(__result, out string translation))
        {
            if (!string.IsNullOrEmpty(translation))
            {
                __result = translation;
            }
        }
        else if (!TranslationManager.ShouldSkipString(__result))
        {
            Plugin.Log.LogWarning("[TELEPLAY.readString] unable to find translation for: " + 
                __result.Substring(0, Math.Min(100, __result.Length)));
            MissingStringTracker.RecordMissingSubtitle(__result);
            __result = TranslationManager.TranslateChangedScript(__result);
        }
    }

    [HarmonyPatch(typeof(UIText), nameof(UIText.recalcFrame))]
    [HarmonyPrefix]
    public static void UIText_recalcFrame_Prefix(UIText __instance)
    {
        UITextWrapper.PrepareForWrapping(__instance);
    }

    [HarmonyPatch(typeof(UIText), nameof(UIText.recalcFrame))]
    [HarmonyPostfix]
    public static void UIText_recalcFrame_Postfix(UIText __instance)
    {
        UITextWrapper.RestoreOriginalState(__instance);
    }

    private static readonly string[] colorPrefixes = new string[] { "{DARKGREY}", "{LIGHTGREY}" };

    [HarmonyPatch(typeof(UIText), nameof(UIText.text), MethodType.Setter)]
    [HarmonyPrefix]
    public static void UIText_text_Setter_Prefix(UIText __instance, ref string value)
    {
        if (string.IsNullOrEmpty(value)) return;

        // handle subtitle verb-noun translation
        if (TELEPLAY.subtitle != null && __instance.Pointer == TELEPLAY.subtitle.Pointer)
        {
            GamePatchers.TranslateSubtitleVerbNoun(ref value, colorPrefixes);
            return;
        }

        // handle summary screen page numbers and exit button
        if (LoneSurvivor.summary != null && LoneSurvivor.summary.text2 != null && 
            __instance.Pointer == LoneSurvivor.summary.text2.Pointer)
        {
            if (value.StartsWith("{YELLOW}<page "))
            {
                value = value.Replace("page", "第").Replace(">", " 页>");
            }
            else if (value.EndsWith("{YELLOW}EXIT"))
            {
                value = value.Replace("EXIT", "退出");
            }
        }
    }

    [HarmonyPatch(typeof(UI), nameof(UI.init))]
    [HarmonyPostfix]
    public static void UI_init_Postfix()
    {
        FontExtension.ExpandUISystem();
    }

    [HarmonyPatch(typeof(UIText), nameof(UIText.readFont))]
    [HarmonyPostfix]
    public static void UIText_readFont_Postfix(int index)
    {
        FontExtension.UpdateFontRects(index);
    }

    [HarmonyPatch(typeof(Resources), nameof(Resources.Load), [typeof(string), typeof(Il2CppSystem.Type)])]
    [HarmonyPostfix]
    public static void Resources_Load_Postfix(string path, Il2CppSystem.Type systemTypeInstance, ref UnityEngine.Object __result)
    {
        if (ResourcePatcher.TryGetCustomTexture(path, out var texture))
        {
            __result = texture;
        }
    }

    [HarmonyPatch(typeof(OptionsScreen), nameof(OptionsScreen.Update))]
    [HarmonyPrefix]
    public static void OptionsScreen_Update_Prefix()
    {
        OptionsScreen.opt[0][0] = "键盘";
        OptionsScreen.opt[1][0] = "键盘";
    }

    [HarmonyPatch(typeof(OptionsScreen), nameof(OptionsScreen.open))]
    [HarmonyPrefix]
    public static void OptionsScreen_open_Prefix()
    {
        TranslationManager.Initialize();
        
        for (int i = 0; i < OptionsScreen.cat.Length; i++)
        {
            OptionsScreen.cat[i] = TranslationManager.ExtraTranslations.TryGetValue(OptionsScreen.cat[i], out string translated) 
                ? translated : OptionsScreen.cat[i];
        }
        
        for (int i = 0; i < OptionsScreen.opt.Length; i++)
        {
            var value = OptionsScreen.opt[i];
            for (int j = 0; j < value.Length; j++)
            {
                value[j] = TranslationManager.ExtraTranslations.TryGetValue(value[j], out string translated) 
                    ? translated : value[j];
                if ((i == 4 || i == 5) && j == 1)
                {
                    value[j] = "弱";
                }
            }
        }
    }

    [HarmonyPatch(typeof(Textbox), nameof(Textbox.message))]
    [HarmonyPrefix]
    public static void Textbox_message_Prefix(string messenger, ref string theMessage, bool isRemark = false)
    {
        TranslationManager.Initialize();
        theMessage = TranslationManager.ExtraTranslations.TryGetValue(theMessage, out string translated) 
            ? translated : theMessage;
    }

    [HarmonyPatch(typeof(TELEPLAY), nameof(TELEPLAY.Update))]
    [HarmonyPostfix]
    public static void TELEPLAY_Update_Postfix()
    {
        if (!isFullItemdTranslated && Time.time - lastInventoryCheckTime > 1f)
        {
            lastInventoryCheckTime = Time.time;
            if (Item.items != null && Item.items.Count > 0)
            {
                TranslationManager.Initialize();
                foreach (var item in Item.items)
                {
                    if (TranslationManager.ItemTranslations.TryGetValue(item.Value.displayName, out string translatedName))
                    {
                        item.Value.displayName = translatedName;
                    }
                }
                isFullItemdTranslated = true;
            }
        }
    }

    private static bool isFullItemdTranslated = false;
    private static float lastInventoryCheckTime = 0f;

    private static readonly (Regex Pattern, string Template)[] CatSummaryRules = new[]
    {
        (new Regex(@"^Opened up to .*\.$", RegexOptions.Compiled), "向 {0} 敞开心扉。"),
        (new Regex(@"^Brought joy to .* with Sleepy Cat\.$", RegexOptions.Compiled), "用瞌睡猫给 {0} 带来了快乐。"),
        (new Regex(@"^Spoke to .*\.?$", RegexOptions.Compiled), "与 {0} 交谈。"),
        (new Regex(@"^Petted .*\.$", RegexOptions.Compiled), "收养了 {0}。"),
        (new Regex(@"^Talked to .* about The Director\.$", RegexOptions.Compiled), "与 {0} 谈论了主管。"),
        (new Regex(@"^Said something interesting to .*\.$", RegexOptions.Compiled), "对 {0} 说了些有趣的话。"),
    };

    private static bool TryTranslateCatSummary(string text, out string translated)
    {
        translated = null;
        var catName = HAL.GETSTR("catname");

        for (int i = 0; i < CatSummaryRules.Length; i++)
        {
            if (CatSummaryRules[i].Pattern.IsMatch(text))
            {
                translated = string.Format(CatSummaryRules[i].Template, catName);
                return true;
            }
        }

        return false;
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.open))]
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.prevObject))]
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.nextObject))]
    [HarmonyPostfix]
    public static void Inventory_open_Postfix(Inventory __instance)
    {
        if (__instance.text0 != null && (__instance.text0.text.StartsWith("handgun") || __instance.text0.text.StartsWith("手枪")))
        {
            __instance.text0.text = __instance.text0.text
                .Replace("手枪", "手枪{GREEN}")
                .Replace("handgun", "手枪{GREEN}")
                .Replace("rounds", "发子弹")
                .Replace("round", "发子弹")
                .Replace("empty", "空")
                .Replace("custom", "自定义");
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.setText))]
    [HarmonyPrefix]
    public static void Inventory_setText_Prefix(int lineNumber, ref string s, bool highlight = false)
    {
        TranslationManager.Initialize();
        if (TranslationManager.OptionTranslations.TryGetValue(s, out string translatedOption))
        {
            s = translatedOption;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.prevVerb))]
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.nextVerb))]
    [HarmonyPostfix]
    public static void Inventory_verb_Postfix(Inventory __instance)
    {
        if (__instance.text0 == null) return;

        if (__instance.text0.text.Equals("Change battery..."))
        {
            __instance.text0.text = "更换 电池...";
            return;
        }
        if (__instance.text0.text.StartsWith("Cut with"))
        {
            __instance.text0.text = __instance.text0.text.Replace("Cut with", "用").Replace("...", "") + " 剪...";
            return;
        }

        TranslationManager.Initialize();
        __instance.text0.text = __instance.text0.text.Replace("handgun", "手枪");
        
        foreach (var verEntry in TranslationManager.SortedVerbs)
        {
            if (__instance.text0.text.StartsWith(verEntry.Key))
            {
                __instance.text0.text = __instance.text0.text.Replace(verEntry.Key, verEntry.Value);
            }
        }
    }

    [HarmonyPatch(typeof(LoneSurvivor), nameof(LoneSurvivor.OnMessageFormatName))]
    [HarmonyPostfix]
    public static void LoneSurvivor_OnMessageFormatName_Postfix(ref string __result)
    {
        if (string.IsNullOrEmpty(__result)) return;
        __result = GamePatchers.TranslateNameTag(__result);
    }

    [HarmonyPatch(typeof(TELEPLAY), nameof(TELEPLAY.loadRoom))]
    [HarmonyPostfix]
    public static void TELEPLAY_loadRoom_Postfix(string name, string hotspotName)
    {
        TranslationManager.Initialize();
        
        var parentTransform = TELEPLAY.teleplay.transform;
        for (int i = 0; i < parentTransform.childCount; i++)
        {
            var child = parentTransform.GetChild(i);
            if (child != null && child.name == "[UI] Text")
            {
                // Unity 6000.3 的 Transform.Find 依赖缺失的 ReadOnlySpan 包装器。
                for (int j = 0; j < child.childCount; j++)
                {
                    if (child.GetChild(j).name != "[UI] 9-Slice") continue;
                    var label = child.GetComponent<UIText>();
                    if (label != null && !string.IsNullOrEmpty(label.text) &&
                        TranslationManager.AreaTranslations.TryGetValue(label.text, out string translatedName))
                    {
                        label.text = translatedName;
                    }
                    break;
                }
            }
        }
    }

    [HarmonyPatch(typeof(SummaryScreen), nameof(SummaryScreen.generateLog))]
    [HarmonyPostfix]
    public static void SummaryScreen_generateLog_Postfix(SummaryScreen __instance)
    {
        TranslationManager.Initialize();
        
        // translate textArray1
        for (int i = 0; i < __instance.textArray1.Count; i++)
        {
            string text = __instance.textArray1[i];
            if (TranslationManager.SummaryTranslations.TryGetValue(text, out string translatedSummary))
            {
                __instance.textArray1[i] = translatedSummary;
            }
            else if (TryTranslateCatSummary(text, out string catSummaryTranslated))
            {
                __instance.textArray1[i] = catSummaryTranslated;
            }
        }
        
        // translate ending colors in textArray2
        for (int i = 0; i < __instance.textArray2.Count; i++)
        {
            string text = __instance.textArray2[i];
            text = text.Replace("Green", "绿色")
                       .Replace("Blue", "蓝色")
                       .Replace("Red", "红色")
                       .Replace("Yellow", "黄色")
                       .Replace("White", "白色");
            __instance.textArray2[i] = text;
        }
    }
}
