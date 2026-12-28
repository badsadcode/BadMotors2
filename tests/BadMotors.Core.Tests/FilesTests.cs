using System.Text;
using System.Text.Json.Nodes;
using BadMotors.Cli;

namespace BadMotors.Core.Tests;

/// <summary>Batches, the garage and the server for AI helpers. Everything is written to a folder that's gone afterwards.</summary>
public sealed class FilesTests : IDisposable
{
    private static readonly CarRecipe Tipper = new() { Type = "tipper", Era = "80s" };
    private readonly string _home = Path.Combine(Path.GetTempPath(), "badmotors-" + Guid.NewGuid().ToString("N"));

    public FilesTests() => Environment.SetEnvironmentVariable(HomeFolder.Variable, _home);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(HomeFolder.Variable, null);
        if (Directory.Exists(_home)) Directory.Delete(_home, true);
    }

    // ---------------------------------------------------------------- batches

    [Fact]
    public void Every_vehicle_in_a_batch_has_its_own_name()
    {
        var jobs = Batch.Plan([Tipper, Tipper.With("length", 7.0), new() { Type = "sedan", Era = "70s", Purpose = "taxi" }], [1, 2], [0]);
        Assert.Equal(["tipper_80s_1", "tipper_80s_2", "tipper_80s_1_v2", "tipper_80s_2_v2", "sedan_70s_taxi_1", "sedan_70s_taxi_2"], jobs.Select(j => j.Name));
    }

    [Fact]
    public void Lists_have_a_row_for_every_part_and_place()
    {
        var (files, entry) = Batch.Make(new("tipper", Tipper, [2]));
        var car = CarBuilder.Build(Tipper with { Lod = 2 });
        var lists = Batch.Lists([entry]);
        string[] rows = Encoding.UTF8.GetString(lists[0].Data).TrimEnd().Split("\r\n");
        Assert.Equal(1 + car.Parts.Count + car.Places.Count + car.Spaces.Count, rows.Length);
        Assert.All(rows, r => Assert.Equal(17, r.Split(',').Length));
        Assert.Equal("tipper/tipper_lod2.glb", Assert.Single(files).Name);
    }

    [Fact]
    public void Batch_can_be_run_again_from_its_own_list()
    {
        var recipe = Tipper.With("length", 7.5) with { Seed = 3 };
        string file = Batch.Save(_home, Batch.Lists([Batch.Make(new("one", recipe, [2])).Entry]))[1];
        Assert.Equal(recipe, Assert.Single(Batch.ReadRecipes(file)));
    }

    // ---------------------------------------------------------------- the garage

    [Fact]
    public void Looking_into_the_garage_creates_nothing()
    {
        Assert.Empty(HomeFolder.Garage.List());
        Assert.Null(HomeFolder.Current.Take());
        Assert.False(Directory.Exists(_home));
    }

    [Fact]
    public void Garage_gives_back_what_was_saved()
    {
        var garage = HomeFolder.Garage;
        Assert.Equal("Łajba nr 1", garage.Save(" Łajba: nr 1? ", Tipper));
        Assert.Equal(Tipper, garage.Find("łajba NR 1")!.Recipe);
        garage.Remove("Łajba nr 1");
        Assert.Empty(garage.List());
    }

    [Fact]
    public void Garage_passes_over_files_that_are_not_ours()
    {
        var garage = HomeFolder.Garage;
        garage.Save("mine", Tipper);
        File.WriteAllText(Path.Combine(garage.Folder, "broken.json"), "{");
        File.WriteAllText(Path.Combine(garage.Folder, "strange.json"), """{"recipe": {"type": "unicycle", "era": "80s"}}""");
        Assert.Equal("mine", Assert.Single(garage.List()).Name);
    }

    [Theory, InlineData("con", "con_"), InlineData("../../x", ".. .. x"), InlineData("a. ", "a")]
    public void Names_are_safe_for_files(string typed, string expected) => Assert.Equal(expected, SafeFile.NameOf(typed));

    [Theory, InlineData(""), InlineData("???"), InlineData(null)]
    public void Name_must_have_something_in_it(string? typed) => Assert.Throws<FormatException>(() => SafeFile.NameOf(typed));

    // ---------------------------------------------------------------- the server for AI helpers

    private static JsonNode Ask(string message)
    {
        using var server = new McpServer();
        var output = new StringWriter();
        server.Serve(new StringReader(message), output);
        return JsonNode.Parse(output.ToString())!;
    }

    private static JsonNode Call(string tool, string arguments) =>
        Ask($$$"""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"{{{tool}}}","arguments":{{{arguments}}}}}""");

    [Fact]
    public void Server_introduces_itself_and_its_tools()
    {
        Assert.Equal("2025-03-26", (string?)Ask("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26"}}""")["result"]!["protocolVersion"]);
        Assert.Equal(9, Ask("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""")["result"]!["tools"]!.AsArray().Count);
    }

    [Theory, InlineData("nonsense", -32700), InlineData("[1]", -32600), InlineData("""{"id":1,"method":"dance"}""", -32601), InlineData("""{"id":1,"method":"tools/call","params":{"name":"dance"}}""", -32602)]
    public void Server_says_what_was_wrong(string message, int code) => Assert.Equal(code, (int)Ask(message)["error"]!["code"]!);

    [Theory, InlineData("""{"type":"unicycle","era":"80s"}"""), InlineData("""{"type":"sedan","era":"80s","length":4}"""), InlineData("""{"type":"sedan","era":"80s","set":{"wings":2}}""")]
    public void Recipe_that_cannot_be_built_is_a_tool_error(string recipe) => Assert.True((bool)Call("describe_vehicle", $$"""{"recipe":{{recipe}}}""")["result"]!["isError"]!);

    [Fact]
    public void Server_shows_a_vehicle_in_the_app()
    {
        Call("show_in_app", """{"recipe":{"type":"tipper","era":"80s"}}""");
        Assert.Equal(Tipper, HomeFolder.Wanted.Take());
    }

    [Fact]
    public void Server_does_not_replace_a_saved_vehicle_unasked()
    {
        HomeFolder.Garage.Save("mine", Tipper);
        Assert.True((bool)Call("save_to_garage", """{"name":"Mine","recipe":{"type":"sedan","era":"80s"}}""")["result"]!["isError"]!);
        Assert.Equal(Tipper, HomeFolder.Garage.Find("mine")!.Recipe);
    }
}
