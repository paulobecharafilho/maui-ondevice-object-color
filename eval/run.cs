#!/usr/bin/env dotnet
#:project ../src/Extraction.Core/Extraction.Core.csproj
#:package Microsoft.ML.OnnxRuntimeGenAI@0.20.0
#:include ../src/App/Inference/OnnxGenAiTextGenerator.cs
#:property PublishAot=false

// Scores the real model through the app's own adapter and extraction service. Needs the model (scripts/build-model.sh).
// From the repository root: ORT_DISABLE_TELEMETRY=1 dotnet run eval/run.cs
using Extraction.Core;
using ObjectColor.Inference;

// Native code reads the process environment, so this must be set by the caller, not from here.
if (Environment.GetEnvironmentVariable("ORT_DISABLE_TELEMETRY") != "1")
{
    Console.Error.WriteLine("Set ORT_DISABLE_TELEMETRY=1 before running.");
    return 1;
}

using var generator = new OnnxGenAiTextGenerator("models/qwen2.5-0.5b-instruct-int4");
var service = new ExtractionService(generator);

foreach (var set in new[] { "tuning", "heldout" })
{
    var cases = File.ReadLines($"eval/{set}.txt").Where(line => line is not ['#', ..] and not "").Select(line => line.Split('|')).ToList();
    var correct = 0;
    var wrongColors = 0;
    Console.WriteLine($"== {set}");
    foreach (var @case in cases)
    {
        var (sentence, expected) = (@case[1], new ExtractionResult(@case[2], @case[3]));
        var actual = await service.ExtractAsync(sentence);
        var colorMatches = actual.Color.Equals(expected.Color, StringComparison.OrdinalIgnoreCase);
        wrongColors += actual.Color.Length > 0 && !colorMatches ? 1 : 0;
        if (colorMatches && actual.Object.Equals(expected.Object, StringComparison.OrdinalIgnoreCase))
        {
            correct++;
        }
        else
        {
            Console.WriteLine($"  miss: {sentence} -> [{actual.Object}] [{actual.Color}], expected [{expected.Object}] [{expected.Color}]");
        }
    }

    Console.WriteLine($"{set}: {correct}/{cases.Count} correct, {wrongColors} wrong colors shown");
}

return 0;
