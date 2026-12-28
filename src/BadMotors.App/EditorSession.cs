using BadMotors.Core;

namespace BadMotors.App;

/// <summary>The document: the recipe, its history and the finished car. Knows nothing about windows and buttons.</summary>
public sealed class EditorSession
{
    private readonly Stack<CarRecipe> _undo = new(), _redo = new();
    private string? _lastEdit;
    private DateTime _lastEditTime;
    private bool _busy, _dirty;

    public CarRecipe Recipe { get; private set; } = new() { Type = "sedan", Era = "80s", Seed = 0 };
    /// <summary>The design that belongs to the recipe. The sliders show its numbers.</summary>
    public CarDesign Design { get; private set; } = Designer.Design(new());
    public Car? Car { get; private set; }
    /// <summary>Settings that Shuffle and Surprise leave alone.</summary>
    public HashSet<string> Locked { get; } = [];
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public event Action? RecipeChanged;
    public event Action? CarChanged;
    public event Action<string>? Failed;

    /// <summary>One edit. Quick repeats of the same one, like dragging a slider, are a single step to undo.</summary>
    /// <param name="key">What's being edited, or "" for something that's always a step of its own.</param>
    public void Edit(string key, Func<CarRecipe, CarRecipe> change)
    {
        var next = change(Recipe);
        if (next.Equals(Recipe)) return;
        try { Designer.Design(next); }
        catch (FormatException e)
        {
            Failed?.Invoke(e.Message);
            return;
        }
        var now = DateTime.UtcNow;
        if (key == "" || key != _lastEdit || now - _lastEditTime > TimeSpan.FromSeconds(1)) _undo.Push(Recipe);
        (_lastEdit, _lastEditTime) = (key, now);
        _redo.Clear();
        Set(next);
    }

    public void Open(CarRecipe recipe) => Edit("", _ => recipe with { Lod = Recipe.Lod });

    /// <summary>A plain car of an era. Only what's locked stays as it is.</summary>
    public void StartFrom(string type, string era) => Edit("", r => KeepLocked(new CarRecipe { Type = type, Era = era, Seed = 0, Lod = r.Lod }));

    /// <summary>Another seed; what was set by hand stays.</summary>
    public void Shuffle() => Edit("", r => KeepLocked(r with { Seed = NewSeed() }));

    /// <summary>Another seed, other options and other proportions.</summary>
    public void Surprise() => Edit("", r =>
    {
        var random = Random.Shared;
        var next = new CarRecipe { Type = r.Type, Era = r.Era, Seed = NewSeed(), Lod = r.Lod };
        var usual = Designer.Design(next);
        foreach (var slider in CarControl.All.Where(c => !c.Fixed))
        {
            // Most changes are small: the sum of two dice, over a reach that suits the slider.
            double value = usual.Number(slider.Key)!.Value, reach = Math.Min((slider.Max - slider.Min) * 0.2, Math.Max(Math.Abs(value) * 0.1, slider.Step * 2));
            value += reach * (random.NextDouble() + random.NextDouble() - 1);
            next = next.With(slider.Key, Snap(slider, value));
        }
        foreach (var option in CarOption.All)
            if (random.NextDouble() < 0.25) next = next.With(option.Key, option.Answers[random.Next(option.Answers.Length)].Id);
        return KeepLocked(next);
    });

    /// <summary>The nearest value that the slider can stand on.</summary>
    public static double Snap(CarControl slider, double value) => Math.Clamp(Math.Round(Math.Round(value / slider.Step) * slider.Step, 4), slider.Min, slider.Max);

    private CarRecipe KeepLocked(CarRecipe next)
    {
        foreach (string key in Locked) next = next.With(key, CarOption.ByKey.ContainsKey(key) ? Design.Choice(key) : Design.Number(key));
        return next;
    }

    private static long NewSeed() => Random.Shared.Next(1, 1_000_000);

    public void Undo() => Step(_undo, _redo);
    public void Redo() => Step(_redo, _undo);
    public void Start() => Set(Recipe);

    private void Step(Stack<CarRecipe> from, Stack<CarRecipe> to)
    {
        if (!from.TryPop(out var recipe)) return;
        to.Push(Recipe);
        _lastEdit = null;
        Set(recipe);
    }

    private void Set(CarRecipe recipe)
    {
        (Recipe, Design) = (recipe, Designer.Design(recipe));
        RecipeChanged?.Invoke();
        _ = Rebuild();
    }

    /// <summary>Builds beside the window. Edits that come in meanwhile lead to one more run, not to many.</summary>
    private async Task Rebuild()
    {
        _dirty = true;
        if (_busy) return;
        _busy = true;
        while (_dirty)
        {
            _dirty = false;
            var recipe = Recipe;
            try
            {
                Car = await Task.Run(() => CarBuilder.Build(recipe));
                CarChanged?.Invoke();
            }
            catch (Exception e) { Failed?.Invoke("This car can't be built: " + e.Message); }
        }
        _busy = false;
    }
}
