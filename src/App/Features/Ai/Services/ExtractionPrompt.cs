namespace ObjectColor.Features.Ai.Services;

/// <summary>Plain text only: the generator adds the model's chat format. The examples avoid the challenge sentences.</summary>
internal static class ExtractionPrompt
{
    private const string Instructions = """
        Extract the object and its color from the sentence.
        Answer with JSON only, with exactly the keys "object" and "color".
        Copy the words from the sentence. If the sentence names no color, use "".

        Sentence: She needs a red apple
        JSON: {"object": "apple", "color": "red"}

        Sentence: They sold the house
        JSON: {"object": "house", "color": ""}

        Sentence: We bought a small old boat
        JSON: {"object": "boat", "color": ""}

        Sentence: He painted a dark green fence
        JSON: {"object": "fence", "color": "dark green"}

        Sentence: Good morning everyone
        JSON: {"object": "", "color": ""}
        """;

    public static string For(string sentence) => $"{Instructions}\n\nSentence: {sentence}\nJSON:";
}
