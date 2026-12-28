using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using BadMotors.Core;

namespace BadMotors.App;

/// <summary>
/// Builds itself from <see cref="CarControl"/> and <see cref="CarOption"/>: a fold for each part of the car, with its options, its main sliders and its fine ones.
/// A bright label means that the recipe sets this value; a grey one still follows the era and the seed.
/// </summary>
public sealed class ParameterPanel : StackPanel
{
    private EditorSession _session = null!;
    private readonly List<Action> _refresh = [];
    private bool _updating;

    public void Bind(EditorSession session)
    {
        _session = session;
        foreach (string group in new[] { "Overall", "Front", "Cabin", "Sides", "Rear", "Wheels", "Paint" }) Children.Add(Group(group));
        session.RecipeChanged += Refresh;
    }

    private void Refresh()
    {
        _updating = true; // controls report the values they're given; those aren't edits
        foreach (var refresh in _refresh) refresh();
        _updating = false;
    }

    private void Edit(string key, Func<CarRecipe, CarRecipe> change)
    {
        if (!_updating) _session.Edit(key, change);
    }

    private Expander Group(string name)
    {
        var rows = new StackPanel();
        if (name == "Paint") rows.Children.Add(Paints());
        foreach (var option in CarOption.All.Where(o => o.Group == name)) rows.Children.Add(Choice(option));
        foreach (var slider in CarControl.All.Where(c => c.Group == name && c.Main)) rows.Children.Add(Slider(slider));
        CarControl[] fine = [.. CarControl.All.Where(c => c.Group == name && !c.Main)];
        if (fine.Length > 0)
        {
            var more = new StackPanel { IsVisible = false };
            foreach (var slider in fine) more.Children.Add(Slider(slider));
            var button = new Button { Classes = { "small" }, Content = $"{fine.Length} more", Margin = new Thickness(-6, 4, 0, 2) };
            AutomationProperties.SetName(button, $"{name}: {fine.Length} more");
            button.Click += (_, _) =>
            {
                more.IsVisible = !more.IsVisible;
                button.Content = more.IsVisible ? "Fewer" : $"{fine.Length} more";
            };
            rows.Children.Add(button);
            rows.Children.Add(more);
        }
        var fold = new Expander { Header = name, Content = rows, IsExpanded = name == "Overall" };
        AutomationProperties.SetName(fold, name);
        return fold;
    }

    private Grid Choice(CarOption option)
    {
        var list = new ComboBox { ItemsSource = option.Answers.Select(a => a.Label).ToList(), HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 26 };
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex >= 0) Edit("", r => r.With(option.Key, option.Answers[list.SelectedIndex].Id));
        };
        _refresh.Add(() => list.SelectedIndex = Array.FindIndex(option.Answers, a => a.Id == _session.Design.Choice(option.Key)));
        return Row(option.Key, option.Label, list, null);
    }

    private Grid Slider(CarControl control)
    {
        int decimals = control.Step < 0.01 ? 3 : 2;
        var slider = new Slider { Minimum = control.Min, Maximum = control.Max, SmallChange = control.Step, LargeChange = control.Step * 10 };
        var box = new NumericUpDown
        {
            Minimum = (decimal)control.Min, Maximum = (decimal)control.Max, Increment = (decimal)control.Step, FormatString = "F" + decimals, NumberFormat = NumberFormatInfo.InvariantInfo,
            ShowButtonSpinner = false, Width = 58, MinWidth = 0, MinHeight = 24, Height = 24, Padding = new Thickness(6, 2), Margin = new Thickness(6, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center,
        };
        void Changed(double value) => Edit(control.Key, r => r.With(control.Key, EditorSession.Snap(control, value)));
        slider.ValueChanged += (_, e) => Changed(e.NewValue);
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } value) Changed((double)value);
        };
        _refresh.Add(() =>
        {
            // The design may correct a number that can't work. While dragging, the slider has to stay under the mouse all the same.
            double value = _session.Recipe.Set?.GetValueOrDefault(control.Key) as double? ?? _session.Design.Number(control.Key)!.Value;
            slider.Value = value;
            box.Value = Math.Clamp(Math.Round((decimal)value, decimals), box.Minimum, box.Maximum);
        });
        return Row(control.Key, control.Label, slider, box);
    }

    /// <summary>Label, input, number, a button that gives the value back to the design, and a lock.</summary>
    private Grid Row(string key, string label, Control input, Control? number)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("124,*,Auto,24,Auto"), Margin = new Thickness(0, 1) };
        var text = new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(text, label);
        var reset = new Button { Classes = { "small" }, Content = "×", Padding = new Thickness(6, 1) };
        ToolTip.SetTip(reset, "Let the era and the seed decide again");
        AutomationProperties.SetName(reset, "Reset " + label);
        reset.Click += (_, _) => _session.Edit("", r => r.With(key, null));
        var hold = new ToggleButton { Classes = { "lock" }, Content = "Lock", VerticalContentAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(hold, "Keep this when shuffling, with Surprise me and when starting from another era");
        AutomationProperties.SetName(hold, "Lock " + label);
        hold.IsCheckedChanged += (_, _) =>
        {
            if (hold.IsChecked == true) _session.Locked.Add(key); else _session.Locked.Remove(key);
        };
        AutomationProperties.SetName(input, label);
        if (number is not null) AutomationProperties.SetName(number, label + " value");

        Control?[] columns = [text, input, number, reset, hold];
        for (int i = 0; i < columns.Length; i++)
        {
            if (columns[i] is not { } c) continue;
            c.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(c, i);
            if (i == 1 && number is null) Grid.SetColumnSpan(c, 2);
            grid.Children.Add(c);
        }
        _refresh.Add(() =>
        {
            bool own = _session.Recipe.Set?.ContainsKey(key) == true;
            reset.IsVisible = own;
            text.Foreground = Brush(own ? "Ink" : "Muted");
        });
        return grid;
    }

    private static IBrush? Brush(string name) => Application.Current!.FindResource(name) as IBrush;

    /// <summary>The six paints of the era and a box for any other colour.</summary>
    private StackPanel Paints()
    {
        var swatches = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        var box = new TextBox { Width = 84, MinHeight = 26, PlaceholderText = "#rrggbb", VerticalContentAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(box, "Paint colour");
        box.TextChanged += (_, _) =>
        {
            string colour = box.Text?.Trim().ToLowerInvariant() ?? "";
            if (colour == _session.Design.Paint) return; // the box itself was refreshed; Avalonia tells us only later, so _updating is no help
            if (colour.Length == 7 && colour[0] == '#' && colour.Skip(1).All(char.IsAsciiHexDigit)) Edit("paint", r => r with { Paint = colour });
        };
        _refresh.Add(() =>
        {
            swatches.Children.Clear();
            foreach (string paint in CarEra.Get(_session.Recipe.Era).Paints)
            {
                var swatch = new Button { Classes = { "swatch" }, Background = new SolidColorBrush(Color.Parse(paint)) };
                AutomationProperties.SetName(swatch, "Paint " + paint);
                swatch.Classes.Set("chosen", paint == _session.Design.Paint);
                swatch.Click += (_, _) => _session.Edit("", r => r with { Paint = paint });
                swatches.Children.Add(swatch);
            }
            swatches.Children.Add(box);
            if (!box.IsFocused) box.Text = _session.Design.Paint;
        });
        return new StackPanel { Margin = new Thickness(0, 0, 0, 6), Children = { swatches } };
    }
}
