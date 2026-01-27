using System.Text;

namespace SuperLoneSurvivorHan;

/// <summary>
/// 处理 UI 文本的自动换行逻辑
/// </summary>
public static class UITextWrapper
{
    private static string _originalText;
    private static int _originalWidth;

    public static void PrepareForWrapping(UIText instance)
    {
        if (instance.windowWidth > 0 && !string.IsNullOrEmpty(instance._text))
        {
            _originalText = instance._text;
            _originalWidth = instance.windowWidth;

            string wrappedText = InsertManualBreaks(instance, _originalText, _originalWidth);
            instance._text = wrappedText;
            instance.windowWidth = -1; // 禁用原生换行逻辑
        }
    }

    public static void RestoreOriginalState(UIText instance)
    {
        if (_originalText != null)
        {
            instance._text = _originalText;
            instance.windowWidth = _originalWidth;
            _originalText = null;
        }
    }

    private static string InsertManualBreaks(UIText instance, string text, int maxWidth)
    {
        StringBuilder sb = new StringBuilder();
        float currentX = 0;
        int newLineIndex = -1;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            if (c == '\n' || c == '\r')
            {
                currentX = 0;
                sb.Append(c);
                continue;
            }

            if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9'))
            {
                newLineIndex = i;
            }

            float charW = instance.getWidth(c.ToString());

            if (currentX > 0 && currentX + charW > maxWidth)
            {
                currentX = 0;
                if (newLineIndex != -1)
                {
                    int charsToRemove = i - newLineIndex;
                    sb.Length -= charsToRemove;
                    sb.Append('\n');
                    i = newLineIndex - 1;
                    newLineIndex = -1;
                    continue;
                }
                sb.Append('\n');
                newLineIndex = -1;
            }

            sb.Append(c);
            currentX += charW;
        }

        return sb.ToString();
    }
}
