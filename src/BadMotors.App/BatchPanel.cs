using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BadMotors.Core;

namespace BadMotors.App;

/// <summary>Exports many vehicles in one go, in all levels of detail, with a list of everything that's in them.</summary>
public sealed class BatchPanel : StackPanel
{
    private const int ThisVehicle = 0, WholeGroup = 1, WholeGarage = 2, EveryType = 3;

    private readonly ComboBox _what = new() { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
    private readonly NumericUpDown _count = new() { Minimum = 1, Maximum = 50, Value = 1, FormatString = "0", MinWidth = 0 };
    private readonly CheckBox[] _levels = [new() { Content = "Close by", IsChecked = true }, new() { Content = "In the middle", IsChecked = true }, new() { Content = "Far away", IsChecked = true }];
    private readonly TextBlock _summary = new() { Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(0, 6) };
    private readonly ProgressBar _progress = new() { IsVisible = false, Margin = new Thickness(0, 0, 0, 6), MinWidth = 0 };
    private readonly Button _go = new() { Content = "Export to a folder", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center };
    private CarRecipe _recipe = new();
    private CancellationTokenSource? _running;

    /// <summary>Asks for the vehicles in the garage.</summary>
    public Func<IReadOnlyList<SavedCar>> Garage { get; set; } = () => [];
    /// <summary>It's over: what to say, and the folder with the files if there is one.</summary>
    public event Action<string, string?>? Finished;

    public BatchPanel()
    {
        Children.Add(new TextBlock { Text = "Export many", Classes = { "group" } });
        _what.ItemsSource = new[] { "This vehicle", "Its whole group", "Everything in the garage", "Every type" };
        _what.SelectedIndex = ThisVehicle;
        AutomationProperties.SetName(_what, "What to export");
        AutomationProperties.SetName(_count, "Seeds");
        ToolTip.SetTip(_count, "How many variations of each vehicle, with one seed after another");
        Children.Add(_what);
        var seeds = new TextBlock { Text = "Seeds of each", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        Grid.SetColumn(_count, 1);
        Children.Add(new Grid { ColumnDefinitions = new("*,120"), Margin = new Thickness(0, 6, 0, 0), Children = { seeds, _count } });
        Children.AddRange(_levels);
        Children.Add(_summary);
        Children.Add(_progress);
        Children.Add(_go);

        _what.SelectionChanged += (_, _) => Summarise();
        _count.ValueChanged += (_, _) => Summarise();
        foreach (var level in _levels) level.IsCheckedChanged += (_, _) => Summarise();
        _go.Click += async (_, _) =>
        {
            if (_running is { } running) running.Cancel(); else await Start();
        };
        Summarise();
    }

    public void Show(CarRecipe recipe)
    {
        _recipe = recipe;
        Summarise();
    }

    // ---------------------------------------------------------------- what to build

    private int[] Levels => [.. Enumerable.Range(0, 3).Where(i => _levels[i].IsChecked == true)];

    private List<BatchJob> Plan()
    {
        int count = (int)(_count.Value ?? 1);
        var type = CarType.Get(_recipe.Type);
        if (_what.SelectedIndex is ThisVehicle or WholeGarage)
        {
            // One seed after another, from its own.
            IEnumerable<CarRecipe> cars = _what.SelectedIndex == ThisVehicle ? [_recipe] : Garage().Select(c => c.Recipe);
            return Batch.Plan(cars.SelectMany(r => Enumerable.Range(0, count).Select(i => r with { Seed = (r.Seed ?? 0) + i })), null, Levels);
        }
        // Whole groups are fresh designs, but as old and dirty as this one.
        var fresh = CarType.All.Where(t => _what.SelectedIndex == EveryType || t.Group == type.Group).Select(t =>
        {
            var recipe = new CarRecipe { Type = t.Id, Era = t.Home ?? "80s" };
            foreach (string key in new[] { "condition", "dirt" })
                if (_recipe.Set?.TryGetValue(key, out var value) == true) recipe = recipe.With(key, value);
            return recipe;
        });
        return Batch.Plan(fresh, [.. Enumerable.Range(0, count).Select(i => (long)i)], Levels);
    }

    private void Summarise()
    {
        if (_running is not null) return;
        int cars = Plan().Count, files = cars * Levels.Length;
        _go.IsEnabled = files > 0;
        _summary.Text = files > 0 ? $"{Count(cars, "vehicle")}, {Count(files, "GLB file")} and a parts list" : Levels.Length == 0 ? "Pick at least one level of detail." : "The garage is empty.";
    }

    private static string Count(int n, string what) => $"{n} {what}{(n == 1 ? "" : "s")}";

    // ---------------------------------------------------------------- building

    private async Task Start()
    {
        var jobs = Plan();
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage) return;
        var folders = await storage.OpenFolderPickerAsync(new() { Title = "Export into which folder?" });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not { } folder || _running is not null) return;

        using var stop = _running = new CancellationTokenSource();
        _go.Content = "Stop";
        (_progress.IsVisible, _progress.Maximum, _progress.Value) = (true, jobs.Count, 0);
        var entries = new List<JsonObject>();
        string message;
        try
        {
            foreach (var job in jobs)
            {
                stop.Token.ThrowIfCancellationRequested();
                _summary.Text = $"Building {entries.Count + 1} of {jobs.Count}: {job.Name}";
                entries.Add(await Task.Run(() =>
                {
                    var (files, entry) = Batch.Make(job);
                    Batch.Save(folder, files);
                    return entry;
                }));
                _progress.Value = entries.Count;
            }
            string lists = Path.Combine(folder, Batch.ListFolder(jobs));
            await Task.Run(() => Batch.Save(lists, Batch.Lists(entries)));
            message = $"{Count(jobs.Count, "vehicle")} exported.";
        }
        catch (OperationCanceledException) { message = entries.Count > 0 ? "Stopped. What was finished is in the folder." : "Stopped. Nothing was saved."; }
        catch (Exception e) { message = "The export did not go through: " + e.Message; }
        _running = null;
        (_go.Content, _progress.IsVisible) = ("Export to a folder", false);
        Summarise();
        Finished?.Invoke(message, entries.Count > 0 ? folder : null);
    }
}
