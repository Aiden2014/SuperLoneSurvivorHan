using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ResourceLoader
{
    // Unity 6000.3 的 LoadImage(byte[]) 包装器调用了 interop 中缺失的
    // ReadOnlySpan.GetPinnableReference。直接将固定的 PNG 数据传给同一解码入口。
    private static unsafe bool LoadPng(Texture2D texture, byte[] data)
    {
        if (data.Length == 0) return false;
        var nativeTexture = texture.GetCachedPtr();
        if (nativeTexture == IntPtr.Zero) return false;

        fixed (byte* bytes = data)
        {
            var span = new UnityEngine.Bindings.ManagedSpanWrapper(bytes, data.Length);
            return ImageConversion.LoadImage_Injected(nativeTexture, ref span, false);
        }
    }

    public static Texture2D GetCustomTexture(string photoName)
    {

        // 获取插件 DLL 所在目录下的 resources 文件夹
        string pluginDir = Path.GetDirectoryName(typeof(ResourceLoader).Assembly.Location);
        string path = Path.Combine(pluginDir, "resources", photoName);

        Texture2D tex = null;
        try
        {
            byte[] fileData = File.ReadAllBytes(path);
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;

            if (!LoadPng(tex, fileData))
                throw new InvalidDataException("Unity could not decode the PNG.");

            tex.name = Path.GetFileNameWithoutExtension(photoName);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.anisoLevel = 1;
            tex.mipMapBias = 0;
            UnityEngine.Object.DontDestroyOnLoad(tex);
            return tex;
        }
        catch (Exception ex)
        {
            // 单张图片失败时保留游戏原图，避免整个贴图缓存初始化失败。
            if (tex != null) UnityEngine.Object.Destroy(tex);
            SuperLoneSurvivorHan.Plugin.Log.LogError($"Unable to load texture {path}: {ex}");
            return null;
        }
    }

    public static string GetUniqueChineseChars()
    {
        var assembly = typeof(ResourceLoader).Assembly;
        using (Stream stream = assembly.GetManifestResourceStream("SuperLoneSurvivorHan.resources.unique_chinese_chars.txt"))
        {
            if (stream == null)
            {
                SuperLoneSurvivorHan.Plugin.Log.LogError("[GetUniqueChineseChars] Unable to load embedded resource unique_chinese_chars.txt");
                return string.Empty;
            }
            using (StreamReader reader = new StreamReader(stream))
            {
                string content = reader.ReadToEnd();
                return content;
            }
        }
    }

    public static Dictionary<string, string> GetTranslations(string csvFileName)
    {
        Dictionary<string, string> translationMap = new Dictionary<string, string>();

        try
        {
            // 从plugin资源目录读取翻译文件
            string pluginDir = Path.GetDirectoryName(typeof(ResourceLoader).Assembly.Location);
            string translationPath = Path.Combine(pluginDir, "resources", csvFileName);
            if (File.Exists(translationPath))
            {
                string[] lines = File.ReadAllLines(translationPath, System.Text.Encoding.UTF8);
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // 使用正确的CSV解析（处理引号内的逗号）
                    string[] parts = ParseCsvLine(line);
                    if (parts.Length >= 3)
                    {
                        // 第二列作为key，第三列作为value
                        string key = parts[1];
                        string value = parts[2];

                        if (!string.IsNullOrEmpty(key) && !translationMap.ContainsKey(key))
                        {
                            translationMap[key] = value;
                        }
                    }
                    else if (parts.Length == 2)
                    {
                        var key = parts[1];
                        if (!string.IsNullOrEmpty(key) && !translationMap.ContainsKey(key))
                        {
                            translationMap[key] = parts[1];
                        }
                    }
                }
            }
            else
            {
                SuperLoneSurvivorHan.Plugin.Log.LogWarning($"[GetTranslations] Translation file does not exist: {translationPath}");
            }
        }
        catch (System.Exception ex)
        {
            SuperLoneSurvivorHan.Plugin.Log.LogError($"[GetTranslations] Failed to load translation file: {ex.Message}");
        }

        return translationMap;
    }

    private static string[] ParseCsvLine(string line)
    {
        List<string> fields = new List<string>();
        bool inQuotes = false;
        System.Text.StringBuilder currentField = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // 转义的引号 ""
                    currentField.Append('"');
                    i++; // 跳过下一个引号
                }
                else
                {
                    // 切换引号状态
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                // 字段分隔符（不在引号内）
                fields.Add(currentField.ToString());
                currentField.Clear();
            }
            else
            {
                currentField.Append(c);
            }
        }

        // 添加最后一个字段
        fields.Add(currentField.ToString());

        return fields.ToArray();
    }
}
