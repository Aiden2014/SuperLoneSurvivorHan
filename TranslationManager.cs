using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SuperLoneSurvivorHan;

/// <summary>
/// 管理所有翻译字典和翻译查找逻辑
/// </summary>
public static class TranslationManager
{
    // 新版脚本可能修改分支或变量。只复用完全匹配、译文唯一的对白指令。
    private static readonly Regex Dialogue = new(
        @"(?<![^:])(say |reply |chrsay [^,:\[\]]+,|choice |let speech=)(\[[^\[\]]*\](?:,\[[^\[\]]*\])*)(?=:|,|$)",
        RegexOptions.Compiled);
    private static readonly Dictionary<string, string> dialogueTranslations = new();

    private static void IndexDialogue(string source, string translated)
    {
        if (string.IsNullOrEmpty(translated)) return;
        var originals = Dialogue.Matches(source);
        if (originals.Count == 0 || Dialogue.Replace(source, "$1") != Dialogue.Replace(translated, "$1")) return;
        var translations = Dialogue.Matches(translated);
        if (originals.Count != translations.Count) return;

        for (int i = 0; i < originals.Count; i++)
        {
            string original = originals[i].Value;
            string replacement = translations[i].Value;
            if (originals[i].Groups[1].Value != translations[i].Groups[1].Value ||
                original.Count(IsBracket) != replacement.Count(IsBracket)) continue;
            if (dialogueTranslations.TryGetValue(original, out var previous) && previous != replacement)
                dialogueTranslations[original] = null;
            else
                dialogueTranslations[original] = replacement;
        }
    }

    private static bool IsBracket(char c) => c == '[';

    public static string TranslateChangedScript(string source)
    {
        return Dialogue.Replace(source, ReplaceDialogue);
    }

    private static string ReplaceDialogue(Match match)
    {
        return dialogueTranslations.TryGetValue(match.Value, out string translated) && translated != null
            ? translated : match.Value;
    }

    private static Dictionary<string, string> translationMap = [];
    private static Dictionary<string, string> extraTranslationMap = [];
    private static Dictionary<string, string> itemTranslationMap = [];
    private static Dictionary<string, string> messengerTranslationMap = [];
    private static Dictionary<string, string> areaTranslationMap = [];
    private static Dictionary<string, string> optionTranslationMap = [];
    private static Dictionary<string, string> nounTranslationMap = [];
    private static Dictionary<string, string> summaryTranslationMap = [];
    private static List<KeyValuePair<string, string>> sortedVerbs;
    private static bool isInitialized = false;

    public static Dictionary<string, string> ExtraTranslations => extraTranslationMap;
    public static Dictionary<string, string> ItemTranslations => itemTranslationMap;
    public static Dictionary<string, string> MessengerTranslations => messengerTranslationMap;
    public static Dictionary<string, string> AreaTranslations => areaTranslationMap;
    public static Dictionary<string, string> OptionTranslations => optionTranslationMap;
    public static Dictionary<string, string> NounTranslations => nounTranslationMap;
    public static Dictionary<string, string> SummaryTranslations => summaryTranslationMap;
    public static List<KeyValuePair<string, string>> SortedVerbs => sortedVerbs;

    public static void Initialize()
    {
        if (isInitialized) return;

        try
        {
            Plugin.Log.LogInfo("Initializing translations...");
            
            translationMap = ResourceLoader.GetTranslations("strings.csv");
            var paratranslations = ResourceLoader.GetTranslations("strings-paratranz-missing.csv");
            foreach (var kvp in paratranslations)
            {
                translationMap[kvp.Key] = kvp.Value;
            }
            foreach (var entry in translationMap)
                IndexDialogue(entry.Key, entry.Value);
            extraTranslationMap = ResourceLoader.GetTranslations("strings-extra.csv");
            itemTranslationMap = ResourceLoader.GetTranslations("strings-item.csv");
            messengerTranslationMap = ResourceLoader.GetTranslations("strings-messenger.csv");
            areaTranslationMap = ResourceLoader.GetTranslations("strings-area.csv");
            optionTranslationMap = ResourceLoader.GetTranslations("strings-option.csv");
            nounTranslationMap = ResourceLoader.GetTranslations("strings-noun.csv");
            summaryTranslationMap = ResourceLoader.GetTranslations("strings-summary.csv");
            sortedVerbs = optionTranslationMap.OrderByDescending(x => x.Key.Length).ToList();
            
            isInitialized = true;
            Plugin.Log.LogInfo("Translations initialized successfully");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Failed to initialize translations: {ex.Message}");
            isInitialized = true; // 避免重复尝试
        }
    }

    public static bool TryGetTranslation(string original, out string translation)
    {
        return translationMap.TryGetValue(original, out translation);
    }

    public static bool ShouldSkipString(string text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        if (text.StartsWith("D:/Archive/Code/Tools/TELEPLAY 2 For Unity")) return true;
        if (text.Equals("if exploded=1,down:ifxrangeless 18,explode:ifxrangeless 64,run:iplay idle:break:run@:ifnotplayerfacing notshot:ifxrangegreater 34,notshot:ifnotstate player,shootdown,notshot:goto quicksplode:notshot@:iplay attack:faceplayer:moveforward 20,1:break:explode@:iplay explode:let etimer=30:moveloop@:moveforward 30,1:decrease etimer,1:ifnotplayerfacing notshot2:ifxrangegreater 34,notshot2:ifnotstate player,shootdown,notshot2:goto quicksplode:notshot2@:if etimer>0,moveloop:let etimer=40:pauseloop@:wait 1:ifnotplayerfacing notshot3:ifxrangegreater 34,notshot3:ifnotstate player,shootdown,notshot3:goto quicksplode:notshot3@:add etimer,-1:if etimer>0,pauseloop:isound [headpop]:ifstate player,hide,nodmg:ifstate player,down,nodmg:ifxrangegreater 44,nodmg:state player,hit:nodmg@:add sane,10:add psycholog,[Avoided unnecessary headaches. (sane +10)]:collideoff:let exploded=1:particlehere [bloodspurtup],16,6,0,0:particlehere [blood],-6,-6,40,-120:wait 10:particlehere [blood],6,-18,40,-20:flippedparticlehere [bloodspurtup],-16,2,0,0:wait 10:particlehere [blood],0,-12,30,-40:wait 10:particlehere [blood],-6,-14,-20,-20:wait 10:particlehere [blood],6,-6,-40,-20:wait 10:particlehere [blood],0,-8,-30,-60:wait 10:particlehere [blood],-6,-6,20,-20:wait 10:particlehere [blood],6,-8,40,-40:wait 10:particlehere [blood],0,-12,30,-40:wait 10:particlehere [blood],-6,-14,-20,-70:wait 10:particlehere [blood],6,-16,-40,-40:wait 10:particlehere [blood],0,-18,-30,-20:wait 10:wait 30:iplay dead:wait 90:istate down:break:goto explode:quicksplode@:iplay quickexplode:isound [headpop]:ifstate player,hide,nodmg2:ifstate player,down,nodmg2:ifxrangegreater 29,nodmg2:state player,hit:nodmg2@:add psycho,10:add psycholog,[Killed a Bloodman. (psycho +30)]:collideoff:let exploded=1:particlehere [bloodspurtup],16,6,0,0:particlehere [blood],-6,-6,40,-120:wait 10:particlehere [blood],6,-18,40,-20:flippedparticlehere [bloodspurtup],-16,2,0,0:wait 10:particlehere [blood],0,-12,30,-40:wait 10:particlehere [blood],-6,-14,-20,-20:wait 10:particlehere [blood],6,-6,-40,-20:wait 10:particlehere [blood],0,-8,-30,-60:wait 10:particlehere [blood],-6,-6,20,-20:wait 10:particlehere [blood],6,-8,40,-40:wait 10:particlehere [blood],0,-12,30,-40:wait 10:particlehere [blood],-6,-14,-20,-70:wait 10:particlehere [blood],6,-16,-40,-40:wait 10:particlehere [blood],0,-18,-30,-20:wait 10:wait 30:iplay dead:wait 90:down@:istate down:"))
            return true;
        
        return false;
    }
}
