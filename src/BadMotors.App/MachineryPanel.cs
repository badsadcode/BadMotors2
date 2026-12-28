using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using BadMotors.Core;
using Control = BadMotors.Core.Control;

namespace BadMotors.App;

/// <summary>
/// Everything on the car that somebody can work: a slider for each control, and a switch that lets the machinery go through its working day by itself.
/// </summary>
public sealed class MachineryPanel : StackPanel
{
    /// <summary>A slider all the way over turns a spinning part this fast, in radians per second.</summary>
    private const double SpinSpeed = 6;

    private readonly CheckBox _work = new() { Content = "Show it at work" };
    private readonly Slider _bend = new() { Minimum = -1, Maximum = 1 };
    private readonly StackPanel _bending = new();
    private readonly StackPanel _levers = new();
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Dictionary<string, double> _held = [], _turned = [];
    private DateTime _ticked;
    private string _shown = "";
    private Car? _car;
    private Motion? _motion;
    /// <summary>The hour of the working day, and how far the machinery has got from rest into its work, from 0 to 1.</summary>
    private double _beat, _effort;

    /// <summary>The machinery has moved. Null means everything is the way it was built.</summary>
    public event Action<IReadOnlyDictionary<string, PartPose>?, Floating?>? Moved;

    public MachineryPanel()
    {
        Children.Add(new TextBlock { Text = "Controls", Classes = { "group" } });
        Children.Add(_work);
        AutomationProperties.SetName(_bend, "Bend");
        ToolTip.SetTip(_bend, "How far it turns at its joint");
        _bending.Children.Add(new TextBlock { Text = "Bend", Margin = new Thickness(0, 6, 0, 0) });
        _bending.Children.Add(_bend);
        Children.Add(_bending);
        Children.Add(_levers);
        _bend.ValueChanged += (_, _) => Pose();
        _work.IsCheckedChanged += (_, _) =>
        {
            _levers.IsEnabled = _work.IsChecked != true;
            Run();
        };
        _clock.Tick += (_, _) => Tick();
    }

    /// <summary>Another car. The sliders keep their place as long as there are the same things to work.</summary>
    public void Show(Car car)
    {
        (_car, _motion) = (car, new Motion(car));
        bool works = _motion.Beats > 0;
        if (!works) _work.IsChecked = false;
        _work.Content = car.Design switch
        {
            { Work: { } own } => own,
            { Trolley: true } => "Work the poles",
            _ => "Show it at work",
        };
        if (!_motion.Bends) _bend.Value = 0;
        AutomationProperties.SetName(_work, (string)_work.Content!);
        (IsVisible, _work.IsVisible, _bending.IsVisible) = (works || _motion.Bends || car.Controls.Count > 0, works, _motion.Bends);
        string shown = string.Join(",", car.Controls.Select(c => c.Id));
        if (shown != _shown)
        {
            _shown = shown;
            _held.Clear();
            _turned.Clear();
            _levers.Children.Clear();
            foreach (var control in car.Controls) AddLever(control);
        }
        Pose();
    }

    private void AddLever(Control control)
    {
        string name = control.Id.Replace('_', ' ');
        string who = control.By.Count == 0 ? "by hand" : string.Join(", ", control.By.Select(p => p.StartsWith("Place_") && !char.IsAsciiDigit(p[6]) ? p[6..] : p.Replace('_', ' ')));
        var slider = new Slider { Minimum = control.FromBothSides ? -1 : 0, Maximum = 1 };
        AutomationProperties.SetName(slider, name);
        ToolTip.SetTip(slider, control.Kind == ControlKind.Spin ? "How fast it turns" : "The middle or the left end is the way it was built");
        slider.ValueChanged += (_, e) =>
        {
            _held[control.Id] = e.NewValue;
            if (control.Kind == ControlKind.Spin) Run();
            Pose();
        };
        var worker = new TextBlock { Text = who, Classes = { "muted" } };
        Grid.SetColumn(worker, 1);
        _levers.Children.Add(new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(0, 6, 0, 0), Children = { new TextBlock { Text = name }, worker } });
        _levers.Children.Add(slider);
    }

    private void Run()
    {
        if (_clock.IsEnabled) return;
        _ticked = DateTime.UtcNow;
        _clock.Start();
    }

    private void Tick()
    {
        var now = DateTime.UtcNow;
        double passed = Math.Min(0.05, (now - _ticked).TotalSeconds);
        _ticked = now;

        double goal = _work.IsChecked == true ? 1 : 0;
        _effort = Math.Abs(goal - _effort) < 0.01 ? goal : _effort + (goal - _effort) * 0.08;
        if (goal > 0) _beat += passed * Animation.Tempo;

        bool spinning = false;
        foreach (var c in _car?.Controls ?? [])
            if (c.Kind == ControlKind.Spin && _held.GetValueOrDefault(c.Id) is not 0 and double speed)
            {
                _turned[c.Id] = (_turned.GetValueOrDefault(c.Id) + speed * passed * SpinSpeed) % Math.Tau;
                spinning = true;
            }
        Pose();
        if (_effort == 0 && !spinning) _clock.Stop();
    }

    private void Pose()
    {
        if (_car is null || _motion is null) return;
        var moves = new Dictionary<string, double>();
        if (_effort > 0)
            foreach (var (node, amount) in _motion.Work(_beat, _effort)) moves[node] = amount;
        else
            foreach (var c in _car.Controls)
                foreach (var (node, amount) in c.Moved((c.Kind == ControlKind.Spin ? _turned : _held).GetValueOrDefault(c.Id))) moves[node] = amount;
        Moved?.Invoke(_bend.Value != 0 || moves.Values.Any(m => m != 0) ? _motion.Pose(moves, _bend.Value) : null, _effort > 0 ? Floating.Of(_car, _beat, _effort) : null);
    }
}
