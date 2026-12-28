using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <param name="Picture">A file with a small picture of it, if there is one.</param>
public sealed record SavedCar(string Name, CarRecipe Recipe, string? Picture);

/// <summary>Vehicles that somebody wants to keep: a folder with a small JSON file for each, as in the old version.</summary>
public sealed class Garage(string folder)
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Folder { get; } = folder;

    /// <summary>Changes whenever something was saved or removed.</summary>
    public DateTime Changed => Directory.Exists(Folder) ? Directory.GetLastWriteTimeUtc(Folder) : default;

    private string FileOf(string name, string ending) => Path.Combine(Folder, SafeFile.NameOf(name) + ending);

    /// <summary>Everything in it, the latest first. Files that aren't ours are passed over.</summary>
    public List<SavedCar> List()
    {
        if (!Directory.Exists(Folder)) return [];
        return [.. new DirectoryInfo(Folder).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Select(f => Read(f.FullName)).OfType<SavedCar>()];
    }

    private static SavedCar? Read(string file)
    {
        try
        {
            var json = JsonNode.Parse(File.ReadAllText(file)) as JsonObject;
            if ((json?["recipe"] ?? json) is not JsonObject recipe || recipe["type"] is null) return null;
            var car = CarRecipe.FromJson(recipe.ToJsonString());
            Designer.Design(car); // complains about what can't be built
            PictureGallery.LoadBeside(file, car);
            string picture = Path.ChangeExtension(file, ".png");
            return new(Path.GetFileNameWithoutExtension(file), car, File.Exists(picture) ? picture : null);
        }
        catch (Exception e) when (e is FormatException or JsonException or IOException or UnauthorizedAccessException or InvalidOperationException) { return null; }
    }

    /// <summary>The car with this name, whatever the capitals.</summary>
    public SavedCar? Find(string name) => List().FirstOrDefault(c => c.Name.Equals(SafeFile.NameOf(name), StringComparison.OrdinalIgnoreCase));

    /// <summary>Saves a car, in place of one with the same name.</summary>
    /// <param name="picture">A small PNG for the shelf.</param>
    /// <returns>The name it got: a few characters can't be in one.</returns>
    public string Save(string name, CarRecipe recipe, byte[]? picture = null)
    {
        recipe = recipe with { Lod = null };
        Designer.Design(recipe);
        string safe = SafeFile.NameOf(name), file = FileOf(safe, ".json");
        PictureGallery.SaveBeside(file, recipe);
        var json = new JsonObject { ["name"] = safe, ["recipe"] = JsonNode.Parse(recipe.ToJson(false)) };
        SafeFile.Write(file, Encoding.UTF8.GetBytes(json.ToJsonString(Indented)));
        if (picture is not null) SafeFile.Write(FileOf(safe, ".png"), picture); else File.Delete(FileOf(safe, ".png"));
        return safe;
    }

    /// <summary>Takes a car out. A picture painted for it stays, because another car may wear it too.</summary>
    public void Remove(string name)
    {
        File.Delete(FileOf(name, ".json"));
        File.Delete(FileOf(name, ".png"));
    }
}
