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
    /// <summary>The paint of the car, or null if it only needs its colours.</summary>
    public CarPaint? Paint { get; private set; }
    /// <summary>The six colours this car could have left the factory in.</summary>
    public string[] Paints
    {
        get
        {
            var era = CarEra.Get(Recipe.Era);
            return CarType.Get(Recipe.Type).In(era).Paints ?? era.Paints;
        }
    }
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

    /// <summary>Another type, as it was in its best days. Job and seed stay, and so does what's locked.</summary>
    public void StartFrom(CarType type) => Edit("", r => KeepLocked(r with { Type = type.Id, Era = type.Home ?? r.Era, Set = null, Paint = null, Art = null }));

    /// <summary>The same type from another era. That's another car, so only what's locked stays.</summary>
    public void ChangeEra(string era) => Edit("", r => KeepLocked(r with { Era = era, Set = null, Paint = null, Art = null }));

    public void ChangeJob(string job) => Edit("", r => r with { Purpose = job == "civilian" ? null : job });

    /// <summary>Another seed; what was set by hand stays.</summary>
    public void Shuffle() => Edit("", r => KeepLocked(r with { Seed = NewSeed() }));

    /// <summary>Another seed, other options and other proportions.</summary>
    public void Surprise() => Edit("", r =>
    {
        var random = Random.Shared;
        var next = r with { Seed = NewSeed(), Set = null, Paint = null };
        var usual = Designer.Design(next);
        foreach (var slider in CarControl.All.Where(c => !c.Fixed))
        {
            if (usual.Number(slider.Key) is not { } value) continue;
            // Most changes are small: the sum of two dice, over a reach that suits the slider.
            double reach = Math.Min((slider.Max - slider.Min) * 0.2, Math.Max(Math.Abs(value) * 0.1, slider.Step * 2));
            value += reach * (random.NextDouble() + random.NextDouble() - 1);
            next = next.With(slider.Key, Snap(slider, value, r.Type));
        }
        foreach (var option in CarOption.All.Where(o => usual.Applies(o.Key) && (o.Group != "Wasteland" || r.Purpose == "wasteland")))
            if (random.NextDouble() < 0.25) next = next.With(option.Key, option.Answers[random.Next(option.Answers.Length)].Id);
        return KeepLocked(next);
    });

    /// <summary>The nearest value that the slider can stand on.</summary>
    public static double Snap(CarControl slider, double value, string type)
    {
        var (min, max) = slider.RangeOn(CarType.Get(type));
        return Math.Clamp(Math.Round(Math.Round(value / slider.Step) * slider.Step, 4), min, max);
    }

    private CarRecipe KeepLocked(CarRecipe next)
    {
        foreach (string key in Locked.Where(Design.Applies)) next = next.With(key, CarOption.ByKey.ContainsKey(key) ? Design.Choice(key) : Design.Number(key));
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
                (Car, Paint) = await Task.Run(() =>
                {
                    var car = CarBuilder.Build(recipe);
                    return (car, CarPaint.Of(car, 0.5)); // rust takes time, so at first it's a rough sketch
                });
                CarChanged?.Invoke();
                if (_dirty || Paint is null) continue;
                var finished = Car;
                Paint = await Task.Run(() => CarPaint.Of(finished));
                if (!_dirty) CarChanged?.Invoke();
            }
            catch (Exception e) { Failed?.Invoke("This car can't be built: " + e.Message); }
        }
        _busy = false;
    }
}
