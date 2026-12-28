using BadMotors.Core;
using BadMotors.Rendering;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace BadMotors.Cli;

/// <summary>Takes pictures through a hidden window, with the renderer of the app.</summary>
internal sealed class Snapshot : IDisposable
{
    private readonly IWindow _window;
    private readonly CarRenderer _renderer;

    public Snapshot()
    {
        _window = Window.Create(WindowOptions.Default with { IsVisible = false, Size = new Vector2D<int>(64, 64), API = new GraphicsAPI(ContextAPI.OpenGL, new APIVersion(3, 3)) });
        _window.Initialize();
        _renderer = new CarRenderer(name => _window.GLContext!.TryGetProcAddress(name, out nint address) ? address : 0, false);
    }

    public Image Take(Model model, View view) => _renderer.Photograph(model, view);

    public void Dispose()
    {
        _renderer.Dispose();
        _window.Dispose();
    }
}
