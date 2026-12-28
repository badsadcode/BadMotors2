using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Avalonia.Threading;
using BadMotors.Core;
using BadMotors.Rendering;
using Image = BadMotors.Core.Image;

namespace BadMotors.App;

/// <summary>The live picture. It draws when something has changed and otherwise lets the graphics card rest.</summary>
public sealed class CarViewport : OpenGlControlBase, ICustomHitTest
{
    private CarRenderer? _renderer;
    private Model? _model;
    private float _yaw = 0.7f, _pitch = 0.24f, _distance = 10;
    private Vector3 _target, _framed;
    private Point _last;

    private TaskCompletionSource<Image?>? _portrait;

    public event Action<string>? Failed;

    /// <summary>Drawing, doors and so on; the camera is filled in here.</summary>
    public View Look { get; private set; } = new(1, 1, default, default);

    public CarViewport() => Focusable = true;
    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    public void Change(Func<View, View> change)
    {
        Look = change(Look);
        RequestNextFrameRendering();
    }

    public void Show(Model model)
    {
        _model = model;
        float size = (model.Max - model.Min).Length(), before = _framed.Length();
        // A car of another size gets a new view, small changes leave the camera alone.
        if (before == 0 || size > before * 1.25f || size < before * 0.8f) Frame();
        RequestNextFrameRendering();
    }

    /// <summary>A small picture of the car for the garage. It's taken the next time the graphics card is at work, and it's null if that fails.</summary>
    public Task<Image?> Portrait()
    {
        if (_renderer is null || _model is null) return Task.FromResult<Image?>(null);
        _portrait ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
        RequestNextFrameRendering();
        return _portrait.Task;
    }

    public void Frame(float? yaw = null, float? pitch = null)
    {
        (_yaw, _pitch) = (yaw ?? _yaw, pitch ?? _pitch);
        if (_model is null) return;
        _framed = _model.Max - _model.Min;
        var view = View.Of(_model.Min, _model.Max, (int)Math.Max(Bounds.Width, 100), (int)Math.Max(Bounds.Height, 100), _yaw, _pitch, 1);
        (_target, _distance) = (view.Target, Vector3.Distance(view.Eye, view.Target));
        RequestNextFrameRendering();
    }

    protected override void OnOpenGlInit(GlInterface gl)
    {
        try { _renderer = new CarRenderer(gl.GetProcAddress, GlVersion.Type == GlProfileType.OpenGLES); }
        catch (Exception e) { Report(e); }
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        _renderer?.Dispose();
        _renderer = null;
    }

    protected override void OnOpenGlRender(GlInterface gl, int framebuffer)
    {
        if (_renderer is null) return;
        if (_portrait is { } waiting && _model is { } model)
        {
            _portrait = null;
            try { waiting.SetResult(_renderer.Photograph(model, View.Portrait(model))); }
            catch (Exception) { waiting.SetResult(null); }
        }
        double scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        try
        {
            _renderer.Show(_model);
            _renderer.Render(Look with
            {
                Width = Math.Max(1, (int)(Bounds.Width * scaling)), Height = Math.Max(1, (int)(Bounds.Height * scaling)),
                Eye = _target + View.Way(_yaw, _pitch) * _distance, Target = _target, Framebuffer = (uint)framebuffer,
            });
        }
        catch (Exception e)
        {
            Report(e);
            _renderer = null;
        }
    }

    private void Report(Exception e) => Dispatcher.UIThread.Post(() => Failed?.Invoke("The picture can't be drawn: " + e.Message));

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        // The first real size comes after the first car.
        if (e.PreviousSize.Width < 1 || e.PreviousSize.Height < 1) Frame(); else RequestNextFrameRendering();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        Focus();
        _last = e.GetPosition(this);
        e.Pointer.Capture(this);
        if (e.ClickCount == 2) Frame();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var p = e.GetCurrentPoint(this);
        var delta = p.Position - _last;
        _last = p.Position;
        if (p.Properties.IsLeftButtonPressed)
        {
            _yaw -= (float)delta.X * 0.008f;
            _pitch = Math.Clamp(_pitch + (float)delta.Y * 0.008f, -1.5f, 1.55f);
        }
        else if (p.Properties.IsRightButtonPressed || p.Properties.IsMiddleButtonPressed)
        {
            float scale = _distance * 2 * MathF.Tan(View.Angle / 2) / MathF.Max((float)Bounds.Height, 1);
            Vector3 right = new(MathF.Cos(_yaw), 0, -MathF.Sin(_yaw)), up = Vector3.Cross(View.Way(_yaw, _pitch), right);
            _target += (right * (float)-delta.X + up * (float)delta.Y) * scale;
        }
        else return;
        RequestNextFrameRendering();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e) => e.Pointer.Capture(null);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        _distance = Math.Clamp(_distance * MathF.Pow(0.88f, (float)e.Delta.Y), 0.5f, Math.Max(100, _framed.Length() * 5));
        e.Handled = true;
        RequestNextFrameRendering();
    }
}
