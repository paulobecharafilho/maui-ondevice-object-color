namespace ObjectColor.Features.Ai.Models;

/// <summary>
/// Grounding proves a word is in the sentence, not that it is a color. A color is shown only when it ends in one of these
/// names, so "navy blue" passes and "new" does not. Unlisted colors are left empty.
/// </summary>
internal static class ColorNames
{
    private static readonly HashSet<string> Known = new(
        """
        amber apricot aqua aquamarine auburn azure beige black blond blonde blue bronze brown burgundy carmine cerulean
        charcoal chartreuse cobalt copper coral cream crimson cyan ecru emerald fuchsia gold golden gray green grey indigo
        ivory jade khaki lavender lilac lime magenta maroon mauve mint mustard navy ochre olive orange peach periwinkle
        pink plum puce purple red russet salmon scarlet sepia sienna silver tan taupe teal turquoise ultramarine umber
        vermilion violet viridian white yellow
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
        StringComparer.OrdinalIgnoreCase);

    public static bool EndsInColorName(string value) => Known.Contains(value[(value.LastIndexOfAny([' ', '-']) + 1)..]);
}
