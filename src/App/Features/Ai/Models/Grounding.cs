using System.Buffers;
using System.Globalization;
using System.Text;

namespace ObjectColor.Features.Ai.Models;

internal static class Grounding
{
    /// <summary>
    /// Returns the value as written in the sentence when it occurs there as whole words (ignoring case),
    /// otherwise an empty string.
    /// </summary>
    public static string Ground(string value, string sentence)
    {
        var words = value.Trim();
        if (!words.Any(char.IsLetterOrDigit))
        {
            return string.Empty;
        }

        for (var start = sentence.IndexOf(words, StringComparison.OrdinalIgnoreCase);
             start >= 0;
             start = sentence.IndexOf(words, start + 1, StringComparison.OrdinalIgnoreCase))
        {
            var before = Rune.DecodeLastFromUtf16(sentence.AsSpan(0, start), out var previous, out _);
            var after = Rune.DecodeFromUtf16(sentence.AsSpan(start + words.Length), out var next, out _);
            if (!(before == OperationStatus.Done && IsPartOfWord(previous))
                && !(after == OperationStatus.Done && IsPartOfWord(next)))
            {
                return sentence.Substring(start, words.Length);
            }
        }

        return string.Empty;
    }

    // Whole code points, so that emoji end a word while rare letters do not. Invisible format characters never split one.
    private static bool IsPartOfWord(Rune rune) =>
        Rune.IsLetterOrDigit(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark or UnicodeCategory.LetterNumber
            or UnicodeCategory.OtherNumber or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.Format;
}
