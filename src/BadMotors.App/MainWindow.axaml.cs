using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using BadMotors.Core;
using BadMotors.Rendering;
using AvaloniaImage = Avalonia.Controls.Image;

namespace BadMotors.App;

public sealed partial class MainWindow : Window
{
    private static readonly FilePickerFileType RecipeFiles = new("BadMotors recipe") { Patterns = ["*.motor.json", "*.json"] };
    private static readonly FilePickerFileType GlbFiles = new("glTF binary") { Patterns = ["*.glb"] };

    private readonly EditorSession _session = new();
    private const string AllGroups = "All vehicles";
    private readonly List<(Button Tile, CarType Type)> _starts = [];
    private string _shownType = "";
    private bool _updating;

    public MainWindow() : this(null) { }

    /// <param name="file">A recipe to open, from the command line.</param>
    public MainWindow(string? file)
    {
        InitializeComponent();
        BuildStarts();
        EraList.ItemsSource = CarEra.All.Select(e => e.Label).ToList();
        JobList.ItemsSource = CarJob.All.Select(j => j.Label).ToList();
        BuildViewButtons();
        Parameters.Bind(_session);

        _session.RecipeChanged += ShowRecipe;
        _session.CarChanged += ShowCar;
        _session.Failed += m => StatusText.Text = m;
        View.Failed += m => StatusText.Text = m;

        GroupList.SelectionChanged += (_, _) => FillShelf();
        SearchBox.TextChanged += (_, _) => FillShelf();
        EraList.SelectionChanged += (_, _) =>
        {
            if (!_updating && EraList.SelectedIndex >= 0) _session.ChangeEra(CarEra.All[EraList.SelectedIndex].Id);
        };
        JobList.SelectionChanged += (_, _) =>
        {
            if (!_updating && JobList.SelectedIndex >= 0) _session.ChangeJob(CarJob.All[JobList.SelectedIndex].Id);
        };
        SeedBox.ValueChanged += (_, e) =>
        {
            if (!_updating && e.NewValue is { } seed) _session.Edit("seed", r => r with { Seed = (long)seed });
        };
        UndoButton.Click += (_, _) => _session.Undo();
        RedoButton.Click += (_, _) => _session.Redo();
        ShuffleButton.Click += (_, _) => _session.Shuffle();
        SurpriseButton.Click += (_, _) => _session.Surprise();
        OpenButton.Click += async (_, _) => await OpenRecipe();
        SaveButton.Click += async (_, _) => await SaveRecipe();
        ExportButton.Click += async (_, _) => await Export();
        LevelList.SelectionChanged += (_, _) =>
        {
            if (!_updating) _session.Edit("lod", r => r with { Lod = LevelList.SelectedIndex });
        };
        ModeList.SelectionChanged += (_, _) => View.Change(v => v with { Mode = (ViewMode)ModeList.SelectedIndex });
        OpenSlider.ValueChanged += (_, e) => View.Change(v => v with { Open = (float)e.NewValue });
        CollisionBox.IsCheckedChanged += (_, _) => View.Change(v => v with { Collision = CollisionBox.IsChecked == true });
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);

        _session.Start();
        if (file is not null) Load(file);
    }

    private async void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;
        // A text box has its own undo, but the numbers in the panel follow the recipe.
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Z: _session.Undo(); break;
            case Key.Y: _session.Redo(); break;
            case Key.R when e.KeyModifiers.HasFlag(KeyModifiers.Shift): _session.Surprise(); break;
            case Key.R: _session.Shuffle(); break;
            case Key.O: await OpenRecipe(); break;
            case Key.S: await SaveRecipe(); break;
            case Key.E: await Export(); break;
            default: e.Handled = false; break;
        }
    }

    private void BuildStarts()
    {
        foreach (var type in CarType.All.Where(t => t.IsReady))
        {
            var content = new StackPanel();
            var picture = new Uri($"avares://BadMotors/Assets/{type.Id}.png");
            if (AssetLoader.Exists(picture)) content.Children.Add(new AvaloniaImage { Source = new Bitmap(AssetLoader.Open(picture)), Height = 58 });
            content.Children.Add(new TextBlock { Text = type.Label, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1), TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis });
            var tile = new Button { Classes = { "tile" }, Content = content };
            ToolTip.SetTip(tile, type.Label);
            AutomationProperties.SetName(tile, type.Label);
            tile.Click += (_, _) => _session.StartFrom(type);
            _starts.Add((tile, type));
        }
        GroupList.ItemsSource = _starts.Select(s => s.Type.Group!).Distinct().Append(AllGroups).ToList();
    }

    /// <summary>Shows one group, or whatever the search finds in all of them.</summary>
    private void FillShelf()
    {
        string[] words = (SearchBox.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var group = GroupList.SelectedItem as string;
        bool Shown(CarType t) => words.Length > 0
            ? words.All(w => $"{t.Label} {t.Group} {t.Id}".Contains(w, StringComparison.OrdinalIgnoreCase))
            : group == AllGroups || t.Group == group;
        Starts.Children.Clear();
        foreach (var (tile, type) in _starts) if (Shown(type)) Starts.Children.Add(tile);
        NothingFound.IsVisible = Starts.Children.Count == 0;
        Shelf.Offset = default;
    }

    private void BuildViewButtons()
    {
        foreach (var (name, (yaw, pitch)) in Cameras.All)
        {
            var button = new Button { Content = char.ToUpperInvariant(name[0]) + name[1..] };
            button.Click += (_, _) => View.Frame(yaw, pitch);
            ViewButtons.Children.Add(button);
        }
    }

    private void ShowRecipe()
    {
        var recipe = _session.Recipe;
        _updating = true;
        SeedBox.Value = recipe.Seed ?? 0;
        LevelList.SelectedIndex = recipe.Lod ?? 0;
        EraList.SelectedIndex = Array.FindIndex(CarEra.All, e => e.Id == recipe.Era);
        JobList.SelectedIndex = Array.FindIndex(CarJob.All, j => j.Id == (recipe.Purpose ?? "civilian"));
        _updating = false;
        (UndoButton.IsEnabled, RedoButton.IsEnabled) = (_session.CanUndo, _session.CanRedo);
        OpenSlider.IsEnabled = (recipe.Lod ?? 0) == 0; // further away there's nothing behind the doors
        if (!OpenSlider.IsEnabled) OpenSlider.Value = 0;
        foreach (var (tile, type) in _starts) tile.Classes.Set("chosen", type.Id == recipe.Type);
        if (_shownType == recipe.Type) return;
        _shownType = recipe.Type;
        if (GroupList.SelectedItem as string != AllGroups) GroupList.SelectedItem = CarType.Get(recipe.Type).Group; // the shelf follows the car, however it got on screen
    }

    private void ShowCar()
    {
        var car = _session.Car!;
        View.Show(Model.Of(car, _session.Paint));
        StatusText.Text = car.OpenEdges == 0 ? "" : $"The body gapes at {car.OpenEdges} edges. Please keep this recipe, it's a bug.";
        Facts.Children.Clear();
        Facts.RowDefinitions.Clear();
        var size = car.Max - car.Min;
        Fact("Triangles", car.Triangles.ToString());
        Fact("Draw calls", $"{car.DrawCalls}, in {car.Parts.Count} parts");
        Fact("Length", $"{size.Z:F2} m");
        Fact("Width", $"{size.X:F2} m with mirrors");
        Fact("Height", $"{size.Y:F2} m");
        Fact("Mass", $"about {car.Mass:F0} kg");
        Fact("Drive", car.Drive switch { "front" => "front wheels", "rear" => "rear wheels", _ => "all wheels" });
    }

    private void Fact(string name, string value)
    {
        int row = Facts.RowDefinitions.Count;
        Facts.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var label = new TextBlock { Text = name, Classes = { "muted" }, Margin = new Thickness(0, 2) };
        var text = new TextBlock { Text = value, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(0, 2) };
        Grid.SetRow(label, row);
        Grid.SetRow(text, row);
        Grid.SetColumn(text, 1);
        Facts.Children.Add(label);
        Facts.Children.Add(text);
    }

    // ---------------------------------------------------------------- files

    private async Task OpenRecipe()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { Title = "Open recipe", FileTypeFilter = [RecipeFiles] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path) Load(path);
    }

    private void Load(string path)
    {
        try
        {
            var recipe = CarRecipe.FromJson(File.ReadAllText(path));
            PictureGallery.LoadBeside(path, recipe); // if it isn't there, the paint panel says so
            _session.Open(recipe);
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException) { StatusText.Text = e.Message; }
    }

    private Task SaveRecipe() => Save("Save recipe", ".motor.json", RecipeFiles, (recipe, path) =>
    {
        PictureGallery.SaveBeside(path, recipe);
        return System.Text.Encoding.UTF8.GetBytes(recipe.ToJson());
    });

    private Task Export() => Save("Export GLB", ".glb", GlbFiles, (recipe, path) => GlbWriter.Write(CarBuilder.Build(recipe), Path.GetFileNameWithoutExtension(path)));

    private async Task Save(string title, string ending, FilePickerFileType type, Func<CarRecipe, string, byte[]> write)
    {
        var recipe = _session.Recipe;
        var file = await StorageProvider.SaveFilePickerAsync(new() { Title = title, SuggestedFileName = GlbWriter.DefaultName(recipe) + ending, FileTypeChoices = [type] });
        if (file?.TryGetLocalPath() is not { } path) return;
        try
        {
            byte[] bytes = await Task.Run(() => write(recipe, path));
            await File.WriteAllBytesAsync(path, bytes);
            StatusText.Text = $"Saved {Path.GetFileName(path)}, {bytes.Length / 1024} kB";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { StatusText.Text = e.Message; }
    }
}
