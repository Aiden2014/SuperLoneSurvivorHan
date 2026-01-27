using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;

namespace SuperLoneSurvivorHan;

/// <summary>
/// 追踪和记录缺失的翻译字符串
/// </summary>
public static class MissingStringTracker
{
    private static readonly string csvMissingFilePath = Path.Combine(Paths.PluginPath, "strings-missing.csv");
    private static readonly string nounMissingFilePath = Path.Combine(Paths.PluginPath, "strings-noun-missing.csv");
    private static readonly HashSet<string> existingSubtitles = [];
    private static readonly HashSet<string> existingNouns = [];
    private static bool isInitialized = false;

    public static HashSet<string> ExistingNouns => existingNouns;

    public static void Initialize()
    {
        if (isInitialized) return;

        try
        {
            InitMissingStrings(csvMissingFilePath, existingSubtitles);
            InitMissingStrings(nounMissingFilePath, existingNouns);
            isInitialized = true;
            Plugin.Log.LogInfo("Missing string tracker initialized");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Failed to initialize missing string tracker: {ex.Message}");
        }
    }

    private static void InitMissingStrings(string filePath, HashSet<string> missingStrings)
    {
        string directory = Path.GetDirectoryName(filePath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(filePath))
        {
            string[] lines = File.ReadAllLines(filePath, System.Text.Encoding.UTF8);
            foreach (string line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    string firstColumn = CsvHelper.ParseFirstColumn(line);
                    missingStrings.Add(firstColumn);
                }
            }
            Plugin.Log.LogInfo($"Loaded {missingStrings.Count} entries from {Path.GetFileName(filePath)}");
        }
    }

    public static void RecordMissingSubtitle(string text)
    {
        SaveMissingString(text, csvMissingFilePath, existingSubtitles);
    }

    public static void RecordMissingNoun(string text)
    {
        SaveMissingString(text, nounMissingFilePath, existingNouns);
    }

    private static void SaveMissingString(string missingString, string filePath, HashSet<string> missingStrings)
    {
        if (string.IsNullOrEmpty(missingString) || missingStrings.Contains(missingString))
        {
            return;
        }

        try
        {
            using (StreamWriter writer = new StreamWriter(filePath, true, System.Text.Encoding.UTF8))
            {
                string escapedResult = CsvHelper.EscapeCsvValue(missingString);
                writer.WriteLine($"{escapedResult},{escapedResult}");
            }
            
            missingStrings.Add(missingString);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Failed to write to {Path.GetFileName(filePath)}: {ex.Message}");
        }
    }
}

/// <summary>
/// CSV 格式处理辅助类
/// </summary>
public static class CsvHelper
{
    public static string ParseFirstColumn(string line)
    {
        if (string.IsNullOrEmpty(line)) return string.Empty;

        if (line.StartsWith("\""))
        {
            int endQuoteIndex = 1;
            while (endQuoteIndex < line.Length)
            {
                endQuoteIndex = line.IndexOf('"', endQuoteIndex);
                if (endQuoteIndex == -1)
                {
                    return line.Substring(1);
                }

                if (endQuoteIndex + 1 < line.Length && line[endQuoteIndex + 1] == '"')
                {
                    endQuoteIndex += 2;
                    continue;
                }

                string content = line.Substring(1, endQuoteIndex - 1);
                return content.Replace("\"\"", "\"");
            }
            return line.Substring(1);
        }
        else
        {
            int commaIndex = line.IndexOf(',');
            if (commaIndex > 0)
            {
                return line.Substring(0, commaIndex);
            }
            return line;
        }
    }

    public static string EscapeCsvValue(string value)
    {
        string escaped = value?.Replace("\"", "\"\"") ?? "";
        if (escaped.Contains(",") || escaped.Contains("\"") || escaped.Contains("\n"))
        {
            escaped = $"\"{escaped}\"";
        }
        return escaped;
    }
}
