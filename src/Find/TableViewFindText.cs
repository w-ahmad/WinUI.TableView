using System;
using System.Text;

namespace WinUI.TableView;

/// <summary>
/// Matches and replaces the text find and replace looks for inside the text of a cell.
/// </summary>
internal static class TableViewFindText
{
    private const int MaxReusedBuilderCapacity = 1024;

    [ThreadStatic]
    private static StringBuilder? t_builder;

    /// <summary>
    /// Returns the index of the first match at or after <paramref name="startIndex"/>, or -1 when there is none.
    /// </summary>
    public static int IndexOf(string text, string find, int startIndex, StringComparison comparison, bool wholeWord)
    {
        if (find.Length is 0)
        {
            return -1;
        }

        while (startIndex <= text.Length - find.Length)
        {
            var index = text.IndexOf(find, startIndex, comparison);

            if (index < 0)
            {
                return -1;
            }

            if (!wholeWord || IsWholeWord(text, index, find.Length))
            {
                return index;
            }

            startIndex = index + 1;
        }

        return -1;
    }

    /// <summary>
    /// Replaces every match in <paramref name="text"/>.
    /// </summary>
    /// <returns>The new text, or <paramref name="text"/> itself when it has no match.</returns>
    public static string Replace(string text, string find, string? replacement, StringComparison comparison, bool wholeWord)
    {
        var index = IndexOf(text, find, 0, comparison, wholeWord);

        if (index < 0)
        {
            return text;
        }

        // Replace All calls this for every cell it changes, so the builder is reused.
        var builder = t_builder ??= new StringBuilder();
        var position = 0;

        builder.Clear();

        while (index >= 0)
        {
            builder.Append(text, position, index - position).Append(replacement);
            position = index + find.Length;
            index = IndexOf(text, find, position, comparison, wholeWord);
        }

        var result = builder.Append(text, position, text.Length - position).ToString();

        if (builder.Capacity > MaxReusedBuilderCapacity)
        {
            t_builder = null;
        }

        return result;
    }

    private static bool IsWholeWord(string text, int index, int length)
    {
        var end = index + length;

        return (index is 0 || !IsWordCharacter(text[index - 1])) && (end == text.Length || !IsWordCharacter(text[end]));
    }

    private static bool IsWordCharacter(char character)
    {
        return char.IsLetterOrDigit(character) || character is '_';
    }
}
