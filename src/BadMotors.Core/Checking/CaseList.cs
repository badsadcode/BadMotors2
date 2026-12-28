using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>A car that's built by both versions.</summary>
public sealed record CheckCase(string Name, CarRecipe Recipe);

/// <summary>
/// The sedans that are compared with the old version. Each setting is tried at least once; sliders are moved to both of their ends, because that's where bodies get into trouble.
/// </summary>
public static class CaseList
{
    /// <summary>A handful that covers every era and every level of detail. The tests keep the old version's answers to these.</summary>
    public static IEnumerable<CheckCase> Few()
    {
        int i = 0;
        foreach (var era in CarEra.All.Where(e => e.Ready))
        {
            yield return New($"{era.Id}_plain", era.Id, 0, i % 3);
            yield return New($"{era.Id}_seed", era.Id, 11 + i * 7, (i + 1) % 3);
            i++;
        }
        yield return New("options_a", "80s", 5, 0, ("hood", "hinged"), ("lamps", "popup"), ("grille", "split"), ("rim", "ringed"), ("spare", "tail"), ("duo", "belt"), ("leather", "tan"));
        yield return New("options_b", "60s", 6, 0, ("hood", "vents"), ("grille", "slots"), ("tyres", "white"), ("wing", "wing"), ("scoop", "big"), ("stripes", "twin"), ("top", "canvas"));
        yield return New("round", "90s", 7, 0, ("round", 0.8), ("grille", "band"), ("lamps", "twin"));
    }

    /// <summary>Everything: several seeds of each era in all levels of detail, every option, and every slider at both ends.</summary>
    public static IEnumerable<CheckCase> Many()
    {
        string[] eras = [.. CarEra.All.Where(e => e.Ready).Select(e => e.Id)];
        foreach (string era in eras)
            foreach (long seed in new long[] { 0, 1, 42, 1234, 987654 })
                for (int lod = 0; lod < 3; lod++) yield return New($"{era}_{seed}_{lod}", era, seed, lod);

        int turn = 0; // options and sliders take turns through eras and levels
        foreach (var option in CarOption.All)
            foreach (var (id, _) in option.Answers)
                for (int k = 0; k < 2; k++, turn++)
                    yield return New($"{option.Key}_{id}_{k}", eras[turn % eras.Length], k * turn, k == 0 ? 0 : 1 + turn / 2 % 2, (option.Key, id));
        foreach (var slider in CarControl.All)
            foreach (double value in new[] { slider.Min, slider.Max })
                yield return New(FormattableString.Invariant($"{slider.Key}_{value}"), eras[turn % eras.Length], turn % 3, turn++ % 4 == 3 ? 1 : 0, (slider.Key, value));

        // Whole cars at random, so that settings meet each other.
        var random = new Rng(2026);
        for (int k = 0; k < 60; k++)
        {
            var set = new List<(string, object)>();
            foreach (var option in CarOption.All)
                if (random.Next() < 0.6) set.Add((option.Key, option.Answers[(int)(random.Next() * option.Answers.Length)].Id));
            foreach (var slider in CarControl.All)
                if (random.Next() < 0.15) set.Add((slider.Key, Maths.Round((slider.Min + random.Next() * (slider.Max - slider.Min)) * 1000) / 1000));
            yield return New($"mixed_{k}", eras[(int)(random.Next() * eras.Length)], (long)(random.Next() * 100000), k % 3, [.. set]);
        }
    }

    private static CheckCase New(string name, string era, long seed, int lod, params (string Key, object Value)[] set)
    {
        var recipe = new CarRecipe { Type = "sedan", Era = era, Seed = seed, Lod = lod };
        return new(name, set.Aggregate(recipe, (r, s) => r.With(s.Key, s.Value)));
    }

    /// <summary>The list as tools/dump-old.mjs reads it.</summary>
    public static string ToJson(IEnumerable<CheckCase> cases) =>
        new JsonArray([.. cases.Select(c => (JsonNode)new JsonObject { ["name"] = c.Name, ["recipe"] = JsonNode.Parse(c.Recipe.ToJson(false)) })]).ToJsonString(new JsonSerializerOptions { WriteIndented = true });
}
