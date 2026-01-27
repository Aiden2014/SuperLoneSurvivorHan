using System.Text.RegularExpressions;

namespace SuperLoneSurvivorHan;

/// <summary>
/// 游戏特定逻辑的辅助类
/// </summary>
public static class GamePatchers
{
    private static readonly Regex NameTagRegex = new Regex(@"(\{.*?\})(.*?)(:?)(\{.*?\})", RegexOptions.Compiled);
    
    private static readonly System.Collections.Generic.Dictionary<string, string> endingColorMap = new System.Collections.Generic.Dictionary<string, string>
    {
        {"Green", "绿色"},
        {"Blue", "蓝色"},
        {"Red", "红色"},
        {"Yellow", "黄色"},
        {"White", "白色"},
    };

    private static readonly System.Collections.Generic.List<(string prefix, string suffix, string template)> catNamePatterns = new System.Collections.Generic.List<(string, string, string)>
    {
        ("Opened up to ", ".", "向 {0} 敞开心扉。"),
        ("Bought joy to ", " with Sleepy Cat.", "用瞌睡猫给 {0} 带来了快乐。"),
        ("Spoke to ", ".", "与 {0} 交谈。"),
        ("Petted ", ".", "收养了 {0}。"),
    };

    public static string TranslateNameTag(string text)
    {
        return NameTagRegex.Replace(text, match =>
        {
            string prefix = match.Groups[1].Value;
            string name = match.Groups[2].Value;
            string colon = match.Groups[3].Value;
            string suffix = match.Groups[4].Value;
            
            bool haveBrackets = false;
            if (name.StartsWith("[") && name.EndsWith("]"))
            {
                name = name.Substring(1, name.Length - 2);
                haveBrackets = true;
            }

            if (TranslationManager.MessengerTranslations.TryGetValue(name, out string translatedName))
            {
                if (colon.Equals(":"))
                {
                    colon = "：";
                }
                if (haveBrackets)
                {
                    translatedName = $"[{translatedName}]";
                }
                return $"{prefix}{translatedName}{colon}{suffix}";
            }
            
            Plugin.Log.LogWarning($"No translation found for name tag: '{name}'");
            return match.Value;
        });
    }

    public static void TranslateSummaryText(Il2CppSystem.Collections.Generic.List<string> textArray)
    {
        for (int i = 0; i < textArray.Count; i++)
        {
            string text = textArray[i];
            
            if (TranslationManager.SummaryTranslations.TryGetValue(text, out string translatedSummary))
            {
                textArray[i] = translatedSummary;
            }
            else
            {
                foreach (var pattern in catNamePatterns)
                {
                    if (text.StartsWith(pattern.prefix) && text.EndsWith(pattern.suffix))
                    {
                        textArray[i] = string.Format(pattern.template, HAL.GETSTR("catname"));
                        break;
                    }
                }
            }
        }
    }

    public static void TranslateEndingColors(Il2CppSystem.Collections.Generic.List<string> textArray)
    {
        for (int i = 0; i < textArray.Count; i++)
        {
            foreach (var colorEntry in endingColorMap)
            {
                if (textArray[i].Contains(colorEntry.Key))
                {
                    textArray[i] = textArray[i].Replace(colorEntry.Key, colorEntry.Value);
                }
            }
        }
    }

    public static void TranslateSubtitleVerbNoun(ref string value, string[] colorPrefixes)
    {
        if (value.Equals("{DARKGREY}???")) 
        {
            return;
        }

        foreach (var verbEntry in TranslationManager.SortedVerbs)
        {
            foreach (var colorPrefix in colorPrefixes)
            {
                if (value.StartsWith(colorPrefix + verbEntry.Key))
                {
                    string nounPart = value.Substring(System.Math.Min((colorPrefix + verbEntry.Key).Length + 1, value.Length));
                    value = value.Replace(verbEntry.Key, verbEntry.Value);
                    
                    if (TranslationManager.NounTranslations.TryGetValue(nounPart, out string translatedNoun))
                    {
                        value = value.Replace(nounPart, translatedNoun);
                    }
                    else if (TranslationManager.ItemTranslations.TryGetValue(nounPart, out string translatedItem))
                    {
                        value = value.Replace(nounPart, translatedItem);
                    }
                    else
                    {
                        MissingStringTracker.RecordMissingNoun(nounPart);
                    }
                }
            }
        }
    }
}
