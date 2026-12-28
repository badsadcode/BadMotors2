using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BadMotors.Core;

/// <summary>
/// The folder that the app, the command line and AI helpers share. The environment variable BADMOTORS_HOME says where it is; without one it's BadMotors2 in Documents.
/// Nobody creates it before there's something to keep.
/// </summary>
public static class HomeFolder
{
    public const string Variable = "BADMOTORS_HOME";

    public static string Location => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } own ? Path.GetFullPath(own)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BadMotors2");

    public static bool Exists => Directory.Exists(Location);
    public static void Create() => Directory.CreateDirectory(Location);

    public static Garage Garage => new(Path.Combine(Location, "garage"));
    public static string Exports => Path.Combine(Location, "exports");

    /// <summary>What the app shows right now.</summary>
    public static readonly Desk Current = new(".current.json");
    /// <summary>What somebody else would like it to show.</summary>
    public static readonly Desk Wanted = new(".show.json");
}

/// <summary>A small file with one recipe, through which two programs tell each other something.</summary>
public sealed class Desk(string name)
{
    private string FilePath => Path.Combine(HomeFolder.Location, name);

    /// <summary>When something was last put on it.</summary>
    public DateTime Changed => File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath) : default;

    public void Put(CarRecipe recipe)
    {
        var json = new JsonObject { ["recipe"] = JsonNode.Parse(recipe.ToJson(false)), ["at"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
        PictureGallery.SaveBeside(FilePath, recipe);
        SafeFile.Write(FilePath, Encoding.UTF8.GetBytes(json.ToJsonString()));
    }

    /// <summary>The recipe on it, or null if there's none that can be read.</summary>
    public CarRecipe? Take()
    {
        try
        {
            if (JsonNode.Parse(File.ReadAllText(FilePath))?["recipe"] is not { } json) return null;
            var recipe = CarRecipe.FromJson(json.ToJsonString());
            Designer.Design(recipe);
            PictureGallery.LoadBeside(FilePath, recipe);
            return recipe;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException or InvalidOperationException) { return null; }
    }
}
