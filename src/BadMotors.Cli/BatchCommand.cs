using System.Text.Json.Nodes;
using BadMotors.Core;

namespace BadMotors.Cli;

/// <summary>`badmotors batch`: many vehicles in one go.</summary>
internal static class BatchCommand
{
    private const int MostSeeds = 10_000;

    public static int Run(Arguments a)
    {
        var recipes = Recipes(a);
        var changes = a.Changes();
        List<long>? seeds = a.Text("seeds") is { } text ? Range(text, "seeds", 1_000_000_000) : null;
        int[] lods = [.. Range(a.Text("lods") ?? "0", "lods", 2).Select(l => (int)l)];
        string folder = a.Text("out") ?? "export";
        a.Finish();

        var jobs = Batch.Plan(recipes.Select(changes), seeds, lods);
        foreach (var job in jobs) Designer.Design(job.Recipe); // better now than after an hour
        var entries = new List<JsonObject>();
        long size = 0;
        foreach (var job in jobs)
        {
            var (files, entry) = Batch.Make(job);
            Batch.Save(folder, files);
            entries.Add(entry);
            size += files.Sum(f => (long)f.Data.Length);
            Console.WriteLine($"{entries.Count}/{jobs.Count} {job.Name}: {string.Join(" / ", entry["lods"]!.AsArray().Select(l => l!["triangles"]))} triangles");
        }
        Batch.Save(folder, Batch.Lists(entries));
        Console.WriteLine($"{jobs.Count} vehicles, {size / 1e6:F1} MB in {folder}");
        return 0;
    }

    /// <summary>What to build, before any changes: the recipes in a file, and each of the types in each era and job.</summary>
    private static List<CarRecipe> Recipes(Arguments a)
    {
        var recipes = a.Text("recipes") is { } file ? Batch.ReadRecipes(file) : [];
        var types = new List<CarType>();
        if (a.Text("types") is { } names) types.AddRange(names == "all" ? CarType.All : names.Split(',').Select(n => CarType.Get(n.Trim())));
        if (a.Text("group") is { } group)
        {
            var members = CarType.All.Where(t => string.Equals(t.Group, group, StringComparison.OrdinalIgnoreCase)).ToList();
            if (members.Count == 0) throw new FormatException($"There's no group \"{group}\". There are: {string.Join(", ", CarType.All.Select(t => t.Group).Distinct())}.");
            types.AddRange(members);
        }
        string[]? eras = a.Text("eras")?.Split(',', StringSplitOptions.TrimEntries), jobs = a.Text("jobs")?.Split(',', StringSplitOptions.TrimEntries);
        foreach (var type in types.Distinct())
        {
            bool isCar = type.Shape is null; // anything else has no era and no job
            foreach (string era in isCar && eras is not null ? eras : [type.Home ?? "80s"])
                foreach (string job in isCar && jobs is not null ? jobs : ["civilian"])
                    recipes.Add(new() { Type = type.Id, Era = era, Purpose = job == "civilian" ? null : job });
        }
        return recipes.Count > 0 ? recipes : throw new FormatException("Which vehicles? Say --types tipper,mixer or --types all, --group Construction, or --recipes FILE.");
    }

    /// <summary>Reads "3", "1-5" or "1,4,9".</summary>
    private static List<long> Range(string text, string name, long most)
    {
        long Number(string word) => long.TryParse(word.Trim(), out long n) && n >= 0 && n <= most ? n : throw new FormatException($"--{name} takes whole numbers from 0 to {most}, like 3 or 1-5 or 1,4,9.");
        var found = new List<long>();
        foreach (string word in text.Split(','))
        {
            string[] ends = word.Split('-');
            long from = Number(ends[0]), to = ends.Length == 1 ? from : Number(ends[^1]);
            if (ends.Length > 2 || to < from || to - from >= MostSeeds) throw new FormatException($"--{name} can't be {word}.");
            for (long n = from; n <= to; n++) found.Add(n);
        }
        return [.. found.Distinct()];
    }
}
