using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>A car that's built by both versions.</summary>
public sealed record CheckCase(string Name, CarRecipe Recipe);

/// <summary>
/// The cars that are compared with the old version. Each setting is tried at least once; sliders are moved to both of their ends, because that's where bodies get into trouble.
/// </summary>
public static class CaseList
{
    private static readonly string[] Eras = [.. CarEra.All.Select(e => e.Id)];

    /// <summary>A handful that covers every era, every level of detail and the most different types. The tests keep the old version's answers to these.</summary>
    public static IEnumerable<CheckCase> Few()
    {
        int i = 0;
        foreach (string era in Eras)
        {
            yield return New($"{era}_plain", "sedan", era, 0, i % 3);
            yield return New($"{era}_seed", "sedan", era, 11 + i * 7, (i + 1) % 3);
            i++;
        }
        yield return New("options_a", "sedan", "80s", 5, 0, ("hood", "hinged"), ("lamps", "popup"), ("grille", "split"), ("rim", "ringed"), ("spare", "tail"), ("duo", "belt"), ("leather", "tan"));
        yield return New("options_b", "sedan", "60s", 6, 0, ("hood", "vents"), ("grille", "slots"), ("tyres", "white"), ("wing", "wing"), ("scoop", "big"), ("stripes", "twin"), ("top", "canvas"));
        yield return New("round", "sedan", "90s", 7, 0, ("round", 0.8), ("grille", "band"), ("lamps", "twin"));
        foreach (string type in new[] { "speedster", "farmpickup", "roundvan", "gazik", "bryza", "marauder", "campervan", "motorhome", "mixer", "garbage", "fireengine", "rockettruck" })
            yield return Clean(New(type, type, CarType.Get(type).Home!, 0, 0));
        yield return Clean(New("police", "fullsize", "70s", 3, 0, "police"));
        yield return Clean(New("carrier", "laweta", "2000s", 4, 0, ("aboard", "maluch")));
        yield return Clean(New("gravel", "tipper", "70s", 5, 0, ("cargo", "gravel"), ("gear", "both")));
        // Behind a towbar, on rails, and everything that isn't a car.
        yield return Clean(New("eighteen", "eighteen", "90s", 0, 1));
        yield return Clean(New("hitched", "estate", "80s", 0, 1, ("tow", "caravan")));
        foreach (string type in new[] { "bendybus", "trolleybus", "schoolbus", "steam", "hopper", "horsecart", "excavator", "tractor", "tank", "motorbike", "helicopter", "airliner", "submarine", "cog", "lander", "rover", "walker" })
            yield return New(type, type, CarType.Get(type).Home!, 0, 2);
        // Paint and age, small enough to keep: from further away the pictures have fewer texels.
        yield return New("rusty", "sedan", "80s", 8, 2, ("condition", 15.0), ("dirt", 40.0));
        yield return Company();
        yield return New("taxi", "sedan", "70s", 10, 2, "taxi");
        yield return New("rally", "hatchback", "80s", 11, 2, "rally", ("dirt", 70.0));
        yield return New("wreck", "marauder", "70s", 12, 1, "wasteland", ("condition", 0.0));
    }

    /// <summary>Every type once, each in the era it was born in, with levels of detail taking turns.</summary>
    public static IEnumerable<CheckCase> Types() => CarType.All.Where(t => !t.IsNew).SelectMany((t, i) => new[] { 0, 1 + i % 2 }.Select(lod => New($"{t.Id}_{lod}", t.Id, t.Home ?? Eras[i % Eras.Length], 0, lod)));

    /// <summary>Everything about one type: each era in all levels of detail, each job, every option and every slider that applies, and cars at random.</summary>
    public static IEnumerable<CheckCase> Of(string type)
    {
        string home = CarType.Get(type).Home ?? "80s";
        int turn = 0; // options and sliders take turns through eras, seeds and levels
        foreach (string era in Eras)
            for (int lod = 0; lod < 3; lod++) yield return New($"{era}_{lod}", type, era, lod == 1 ? 42 : lod == 2 ? 1234 : 0, lod);
        foreach (var job in CarJob.All.Skip(1))
            for (int k = 0; k < 2; k++, turn++)
                yield return New($"{job.Id}_{k}", type, k == 0 ? home : Eras[turn % Eras.Length], k * turn, k == 0 ? 0 : turn % 3, job.Id);

        foreach (var option in CarOption.All.Where(o => !o.IsNew))
            foreach (var (id, _) in option.Answers)
                if (Setting($"{option.Key}_{id}", option.Key, id) is { } c) yield return c;
        foreach (var slider in CarControl.All.Where(c => !c.IsNew))
            foreach (double value in new[] { slider.Min, slider.Max })
                if (Setting(FormattableString.Invariant($"{slider.Key}_{value}"), slider.Key, value) is { } c) yield return c;

        // Every scheme on its own, on cars of different age.
        foreach (var (scheme, job, text, number, ink) in new[]
        {
            ("company", "civilian", "BAD IDEAS", "42", "#c4252a"), ("auto", "civilian", "Zażółć gęślą", null, null), ("auto", "civilian", null, "12-B", null), ("racing", "civilian", "NOOR", "7", null),
            ("stripes", "civilian", "EXPRESS", null, "#2c5fb0"), ("checks", "civilian", "RADIO", "5", null), ("blocks", "rescue", null, null, "#c8371c"), ("auto", "police", "POLICJA", "100", null), ("auto", "rescue", null, "9", null),
        })
        {
            var c = New($"scheme_{turn}", type, turn % 2 == 0 ? home : Eras[turn / 2 % Eras.Length], turn, turn % 3 == 2 ? 1 : 0, job, ("livery", scheme), ("condition", 100.0 - turn % 4 * 30), ("dirt", turn % 3 * 35.0));
            turn++;
            yield return c with { Recipe = c.Recipe with { Text = text, Number = number, Ink = ink } };
        }

        // Whole cars at random, so that settings meet each other.
        var random = new Rng(2026 + CarType.Get(type).Index);
        for (int k = 0; k < 40; k++)
        {
            string era = Eras[(int)(random.Next() * Eras.Length)], job = random.Next() < 0.3 ? CarJob.All[(int)(random.Next() * CarJob.All.Length)].Id : "civilian";
            var plain = Designer.Design(new() { Type = type, Era = era }); // a truck's body on a sedan is no fair question
            var set = new List<(string, object)>();
            foreach (var option in CarOption.All.Where(o => !o.IsNew))
                if (random.Next() < 0.5 && plain.Applies(option.Key)) set.Add((option.Key, option.Answers[(int)(random.Next() * option.Answers.Length)].Id));
            foreach (var slider in CarControl.All.Where(c => !c.IsNew))
                if (random.Next() < 0.12 && plain.Applies(slider.Key)) set.Add((slider.Key, Maths.Round((slider.Min + random.Next() * (slider.Max - slider.Min)) * 1000) / 1000));
            yield return New($"mixed_{k}", type, era, (long)(random.Next() * 100000), k % 3, job, [.. set]);
        }

        CheckCase? Setting(string name, string key, object value)
        {
            var c = New(name, type, turn % 2 == 0 ? home : Eras[turn / 2 % Eras.Length], turn % 3 == 0 ? 0 : turn, turn % 5 == 4 ? 1 + turn / 5 % 2 : 0, (key, value));
            if (!Designer.Design(c.Recipe with { Set = null }).Applies(key)) return null;
            turn++;
            return c;
        }
    }

    private static CheckCase New(string name, string type, string era, long seed, int lod, params (string Key, object Value)[] set) => New(name, type, era, seed, lod, "civilian", set);

    private static CheckCase New(string name, string type, string era, long seed, int lod, string job, params (string Key, object Value)[] set) =>
        new(name, AsBefore(set.Aggregate(new CarRecipe { Type = type, Era = era, Purpose = job == "civilian" ? null : job, Seed = seed, Lod = lod }, (r, s) => r.With(s.Key, s.Value))));

    /// <summary>The first version made some doors too narrow for people and its dropship was plainer. That's what is compared.</summary>
    public static CarRecipe AsBefore(CarRecipe recipe) => recipe.With("doorFit", "drawn").With("fittings", "plain");

    /// <summary>The same recipe without those settings, which the first version doesn't know.</summary>
    public static JsonNode AsOldRecipe(JsonNode recipe)
    {
        var copy = recipe.DeepClone();
        if (copy["set"] is JsonObject set)
        {
            set.Remove("doorFit");
            set.Remove("fittings");
            if (set.Count == 0) copy.AsObject().Remove("set");
        }
        return copy;
    }

    private static CheckCase Company()
    {
        var van = New("company", "van", "90s", 9, 2);
        return van with { Recipe = van.Recipe with { Text = "Zły Pomysł", Number = "7", Ink = "#c4252a" } };
    }

    /// <summary>The same car without markings and as good as new, so that the check is about its shape.</summary>
    private static CheckCase Clean(CheckCase c) => c with { Recipe = c.Recipe.With("condition", 100.0).With("dirt", 0.0).With("livery", "plain") };

    /// <summary>The list as tools/dump-old.mjs reads it.</summary>
    public static string ToJson(IEnumerable<CheckCase> cases) =>
        new JsonArray([.. cases.Select(c => (JsonNode)new JsonObject { ["name"] = c.Name, ["recipe"] = AsOldRecipe(JsonNode.Parse(c.Recipe.ToJson(false))!) })]).ToJsonString(new JsonSerializerOptions { WriteIndented = true });
}
