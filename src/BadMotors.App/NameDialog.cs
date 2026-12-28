using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BadMotors.Core;

namespace BadMotors.App;

/// <summary>Asks for the name under which a vehicle goes into the garage. The answer is null if somebody thinks better of it.</summary>
public sealed class NameDialog : Window
{
    private readonly TextBox _name = new() { MaxLength = 60 };
    private readonly Button _save = new() { Content = "Save", Classes = { "primary" }, IsDefault = true };
    private readonly TextBlock _note = new() { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6) };

    public NameDialog() : this("", []) { }

    /// <param name="taken">Names that are in the garage already.</param>
    public NameDialog(string suggestion, IReadOnlyList<string> taken)
    {
        (Title, Width, SizeToContent, CanResize) = ("Save to the garage", 420, SizeToContent.Height, false);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (Application.Current?.FindResource("Panel") is IBrush panel) Background = panel;
        AutomationProperties.SetName(_name, "Name");
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                new TextBlock { Text = "Name", Margin = new Thickness(0, 0, 0, 4) }, _name, _note,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, _save } },
            },
        };
        _name.TextChanged += (_, _) => Check(taken);
        _name.Text = suggestion;
        Check(taken);
        cancel.Click += (_, _) => Close(null);
        _save.Click += (_, _) => Close(_name.Text);
        Opened += (_, _) =>
        {
            _name.Focus();
            _name.SelectAll();
        };
    }

    private void Check(IReadOnlyList<string> taken)
    {
        string? name = null;
        try { name = SafeFile.NameOf(_name.Text); } catch (FormatException) { }
        string? known = taken.FirstOrDefault(t => t.Equals(name, StringComparison.OrdinalIgnoreCase));
        _save.IsEnabled = name is not null;
        _save.Content = known is null ? "Save" : "Replace";
        _note.Text = known is null ? $"It's kept in {HomeFolder.Garage.Folder}" : $"{known} is in the garage already. Replace puts this one in its place.";
    }
}
