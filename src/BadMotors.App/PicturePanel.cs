using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using BadMotors.Core;

namespace BadMotors.App;

/// <summary>
/// A picture of your own on the car: save a template, paint on it in any program, load it here. As long as the car stays the same type, the file is watched:
/// save it once more in the paint program, and the car changes too.
/// </summary>
public sealed class PicturePanel : StackPanel
{
    private const string Hint = "Save a template, paint on it in any program that writes PNG, and load it here. Grey parts take no paint. Get the shape right first, because the template only fits this shape.";
    private static readonly FilePickerFileType Pictures = new("PNG picture") { Patterns = ["*.png"] };

    private readonly EditorSession _session;
    private readonly TextBlock _note = new() { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, Text = Hint };
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromSeconds(1) };
    private string? _file, _watchedType, _ownId;
    private DateTime _fileTime;
    private bool _busy;

    public PicturePanel(EditorSession session)
    {
        _session = session;
        (Spacing, Margin) = (5, new Thickness(0, 10, 0, 4));
        Button Add(string text, string tip, Func<Task> action)
        {
            var button = new Button { Classes = { "small" }, Content = text };
            ToolTip.SetTip(button, tip);
            AutomationProperties.SetName(button, text);
            button.Click += async (_, _) => await action();
            return button;
        }
        var off = Add("Take off", "Back to plain paint", () =>
        {
            _file = null;
            _session.Edit("", r => r with { Art = null });
            return Task.CompletedTask;
        });
        Children.Add(new TextBlock { Text = "Your own picture" });
        Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4,
            Children = { Add("Save template", "The car from five sides, as a PNG to paint on", SaveTemplate), Add("Load picture", "A template that you painted", LoadPicture), off },
        });
        Children.Add(_note);
        session.RecipeChanged += () =>
        {
            string? id = session.Recipe.Art;
            off.IsVisible = id is not null;
            if (id is null) _note.Text = Hint;
            else if (!PictureGallery.Has(id)) _note.Text = "The picture painted on this car isn't in the folder art beside its recipe, so it's left off.";
            else if (id != _ownId) _note.Text = "Rust and dirt go over your picture.";
            if (id != _ownId || session.Recipe.Type != _watchedType) _file = null; // undone, or another car
        };
        _watch.Tick += async (_, _) => await LookAgain();
        _watch.Start();
    }

    private async Task SaveTemplate()
    {
        var recipe = _session.Recipe with { Lod = 0 };
        var file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(new() { Title = "Save template", SuggestedFileName = GlbWriter.DefaultName(recipe) + "_sheet.png", FileTypeChoices = [Pictures] });
        if (file?.TryGetLocalPath() is not { } path) return;
        try
        {
            await File.WriteAllBytesAsync(path, await Task.Run(() => PaintingSheet.Draw(CarBuilder.Build(recipe)).ToTransparentPng()));
            _note.Text = $"Saved {Path.GetFileName(path)}. Paint inside the lines, then load it here.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _note.Text = e.Message; }
    }

    private async Task LoadPicture()
    {
        var files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new() { Title = "Load picture", FileTypeFilter = [Pictures] });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path) await Wear(path);
    }

    private async Task LookAgain()
    {
        if (_file is null || _busy || !File.Exists(_file) || File.GetLastWriteTimeUtc(_file) == _fileTime) return;
        await Wear(_file);
    }

    private async Task Wear(string path)
    {
        _busy = true;
        var (design, type) = (_session.Design, _session.Recipe.Type);
        try
        {
            var time = File.GetLastWriteTimeUtc(path);
            var (id, wasOpaque) = await Task.Run(() =>
            {
                var picture = OwnPicture.Read(File.ReadAllBytes(path), design);
                return (PictureGallery.Add(picture.Png), picture.WasOpaque);
            });
            if (_session.Recipe.Type != type) return; // another car was chosen in the meantime
            (_ownId, _watchedType) = (id, type);
            _session.Edit("", r => r with { Art = id });
            (_file, _fileTime) = (path, time);
            _note.Text = $"Wearing {Path.GetFileName(path)}. Save it again in your paint program and the car follows."
                + (wasOpaque ? " It has no transparency, so everything in the colour of its corner was taken as empty." : "");
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            // A paint program may still be writing: then the next look finds it finished. Any other trouble is told once.
            if (e is not IOException) _fileTime = File.GetLastWriteTimeUtc(path);
            _note.Text = e.Message;
        }
        finally { _busy = false; }
    }
}
