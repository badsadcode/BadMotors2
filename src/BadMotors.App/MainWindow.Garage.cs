using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using BadMotors.Core;
using AvaloniaImage = Avalonia.Controls.Image;

namespace BadMotors.App;

/// <summary>The garage on the shelf, and the conversation with AI helpers, who use the same folder.</summary>
public sealed partial class MainWindow
{
    private const string MyGarage = "My garage";

    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromSeconds(1) };
    private List<SavedCar> _garage = [];
    private DateTime _garageRead, _lastWish;
    private CarRecipe? _told;
    private Action? _offer;

    private void OpenGarage()
    {
        _lastWish = HomeFolder.Wanted.Changed; // whatever was asked before today is old news
        ReadGarage();
        _watch.Tick += (_, _) => Watch();
        _watch.Start();
        OfferButton.Click += (_, _) =>
        {
            var offer = _offer;
            Say("");
            offer?.Invoke();
        };
    }

    /// <summary>Puts a line at the top, with a button if there's something to do about it.</summary>
    private void Say(string message, string offer = "", Action? act = null)
    {
        (StatusText.Text, OfferButton.Content, OfferButton.IsVisible, _offer) = (message, offer, act is not null, act);
    }

    private void Watch()
    {
        try
        {
            if (HomeFolder.Garage.Changed != _garageRead) ReadGarage();
            if (!HomeFolder.Exists) return; // nobody to talk to yet
            if (HomeFolder.Wanted.Changed is var asked && asked > _lastWish)
            {
                _lastWish = asked;
                if (HomeFolder.Wanted.Take() is { } wanted)
                {
                    _session.Open(wanted);
                    Say("An AI helper put this on screen. Undo brings yours back.");
                }
            }
            if (_session.Recipe.Equals(_told)) return;
            HomeFolder.Current.Put(_session.Recipe);
            _told = _session.Recipe;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // it'll be tried again in a second
    }

    private void ReadGarage()
    {
        var garage = HomeFolder.Garage;
        (_garageRead, _garage) = (garage.Changed, garage.List());
        if (GroupList.SelectedItem as string == MyGarage) FillShelf();
        Many.Show(_session.Recipe);
    }

    // ---------------------------------------------------------------- saving

    private async Task Park()
    {
        var recipe = _session.Recipe;
        string? typed = await new NameDialog(CarType.Get(recipe.Type).Label, [.. _garage.Select(c => c.Name)]).ShowDialog<string?>(this);
        if (typed is null) return;
        try
        {
            var picture = await View.Portrait();
            string name = HomeFolder.Garage.Save(typed, recipe, picture?.ToPng());
            ReadGarage();
            Say($"{name} is in the garage.", "Show", () => GroupList.SelectedItem = MyGarage);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) { Say("It could not be saved: " + e.Message); }
    }

    private void Remove(SavedCar car)
    {
        try
        {
            byte[]? picture = car.Picture is { } file ? File.ReadAllBytes(file) : null;
            HomeFolder.Garage.Remove(car.Name);
            ReadGarage();
            Say($"{car.Name} removed.", "Put it back", () =>
            {
                HomeFolder.Garage.Save(car.Name, car.Recipe, picture);
                ReadGarage();
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say("It could not be removed: " + e.Message); }
    }

    // ---------------------------------------------------------------- tiles

    private static Button Tile(string label, Bitmap? picture)
    {
        var content = new StackPanel();
        if (picture is not null) content.Children.Add(new AvaloniaImage { Source = picture, Height = 58 });
        content.Children.Add(new TextBlock { Text = label, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1), TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis });
        var tile = new Button { Classes = { "tile" }, Content = content };
        ToolTip.SetTip(tile, label);
        AutomationProperties.SetName(tile, label);
        return tile;
    }

    /// <summary>The picture that comes with the app.</summary>
    private static Bitmap? PictureOf(string type)
    {
        var picture = new Uri($"avares://BadMotors/Assets/{type}.png");
        return AssetLoader.Exists(picture) ? new Bitmap(AssetLoader.Open(picture)) : null;
    }

    private Panel GarageTile(SavedCar car)
    {
        Bitmap? picture;
        try { picture = car.Picture is { } file ? new Bitmap(new MemoryStream(File.ReadAllBytes(file))) : null; } // not from the file itself, or it couldn't be replaced
        catch (Exception) { picture = null; }
        var tile = Tile(car.Name, picture ?? PictureOf(car.Recipe.Type));
        tile.Click += (_, _) => _session.Open(car.Recipe);
        var bin = new Button { Content = "×", Classes = { "small" }, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4) };
        ToolTip.SetTip(bin, "Remove from the garage");
        AutomationProperties.SetName(bin, "Remove " + car.Name);
        bin.Click += (_, _) => Remove(car);
        return new Panel { Children = { tile, bin } };
    }
}
