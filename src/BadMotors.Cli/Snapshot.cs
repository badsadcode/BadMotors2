using BadMotors.Core;
using BadMotors.Rendering;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;

namespace BadMotors.Cli;

/// <summary>Renders pictures through a hidden window, with the renderer of the app.</summary>
internal sealed unsafe class Snapshot : IDisposable
{
    private readonly IWindow _window;
    private readonly GL _gl;
    private readonly CarRenderer _renderer;

    public Snapshot()
    {
        _window = Window.Create(WindowOptions.Default with { IsVisible = false, Size = new Vector2D<int>(64, 64), API = new GraphicsAPI(ContextAPI.OpenGL, new APIVersion(3, 3)) });
        _window.Initialize();
        _gl = _window.CreateOpenGL();
        _renderer = new CarRenderer(name => _window.GLContext!.TryGetProcAddress(name, out nint address) ? address : 0, false);
    }

    public Image Take(Model model, View view)
    {
        _renderer.Show(model);
        uint width = (uint)view.Width, height = (uint)view.Height, colour = _gl.GenRenderbuffer(), frame = _gl.GenFramebuffer();
        _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, colour);
        _gl.RenderbufferStorage(RenderbufferTarget.Renderbuffer, InternalFormat.Rgba8, width, height);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, frame);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, RenderbufferTarget.Renderbuffer, colour);
        _renderer.Render(view with { Framebuffer = frame });
        var raw = new byte[width * height * 4];
        fixed (byte* p = raw) _gl.ReadPixels(0, 0, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, p);
        _gl.DeleteFramebuffer(frame);
        _gl.DeleteRenderbuffer(colour);
        // GL starts at the bottom.
        var picture = new Image((int)width, (int)height);
        for (int y = 0; y < height; y++) Array.Copy(raw, (height - 1 - y) * width * 4, picture.Pixels, y * width * 4, width * 4);
        return picture;
    }

    public void Dispose()
    {
        _renderer.Dispose();
        _window.Dispose();
    }
}
