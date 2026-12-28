using System.Numerics;
using BadMotors.Core;
using Silk.NET.OpenGL;

namespace BadMotors.Rendering;

/// <summary>Draws a model with the look of plain glTF materials, a shadow map and 4x MSAA. Works on GL 3.3 and GLES 3.0.</summary>
public sealed unsafe class CarRenderer : IDisposable
{
    private const int ShadowSize = 2048;
    /// <summary>From the middle of the ground to its edge, in metres. It grows under something large.</summary>
    private const float GroundSize = 60;
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(0.45f, 0.85f, 0.5f));

    /// <summary>Buffers of one mesh, for drawing it as triangles and as lines.</summary>
    private sealed record Gpu(uint Triangles, uint Lines, uint[] Buffers, int Count);
    private readonly record struct Draw(Gpu Mesh, Surface Surface, (uint Colour, uint Finish)? Paint, Matrix4x4 Place);

    private readonly GL _gl;
    private readonly bool _es;
    private readonly uint _car, _depth, _plane, _shadowMap, _shadowTarget;
    private readonly Dictionary<(uint, string), int> _uniforms = [];
    private readonly Dictionary<ModelMesh, Gpu> _meshes = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ModelTexture, (uint Colour, uint Finish)> _paints = new(ReferenceEqualityComparer.Instance);
    private readonly Gpu _ground;
    private Model? _model;
    private uint _msaa, _msaaColour, _msaaDepth;
    private (int, int) _size;

    public CarRenderer(Func<string, nint> getProcAddress, bool es)
    {
        _gl = GL.GetApi(getProcAddress);
        _es = es;
        _car = Program(Shaders.Vertex, Shaders.Car);
        _depth = Program(Shaders.Vertex, Shaders.Depth);
        _plane = Program(Shaders.Vertex, Shaders.Ground);

        _shadowMap = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, _shadowMap);
        _gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.DepthComponent24, ShadowSize, ShadowSize, 0, PixelFormat.DepthComponent, PixelType.UnsignedInt, null);
        void Parameter(TextureParameterName name, GLEnum value) => _gl.TexParameter(TextureTarget.Texture2D, name, (int)value);
        Parameter(TextureParameterName.TextureMinFilter, GLEnum.Linear);
        Parameter(TextureParameterName.TextureMagFilter, GLEnum.Linear);
        Parameter(TextureParameterName.TextureWrapS, GLEnum.ClampToEdge);
        Parameter(TextureParameterName.TextureWrapT, GLEnum.ClampToEdge);
        Parameter(TextureParameterName.TextureCompareMode, GLEnum.CompareRefToTexture);
        Parameter(TextureParameterName.TextureCompareFunc, GLEnum.Lequal);
        _shadowTarget = _gl.GenFramebuffer();
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, _shadowTarget);
        _gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, _shadowMap, 0);
        var none = GLEnum.None;
        _gl.DrawBuffers(1, &none);
        _gl.ReadBuffer(ReadBufferMode.None);
        CheckTarget();

        _ground = Create([-GroundSize, 0, GroundSize, GroundSize, 0, GroundSize, GroundSize, 0, -GroundSize, -GroundSize, 0, -GroundSize], [0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], [], [0, 1, 2, 0, 2, 3]);
    }

    /// <summary>What to draw from now on.</summary>
    public void Show(Model? model)
    {
        if (ReferenceEquals(model, _model)) return;
        ReleaseModel();
        _model = model;
    }

    public FrameStats Render(View v)
    {
        // Everything is uploaded first, because that changes the bindings.
        var draws = new List<Draw>();
        var cargo = new List<Draw>();
        if (_model is { } model)
        {
            void Add(List<Draw> to, IEnumerable<ModelPart> parts)
            {
                foreach (var part in parts)
                {
                    var place = model.Place(part, v.Open, v.Pose) * v.Drift;
                    foreach (var mesh in part.Meshes) to.Add(new(Upload(mesh), mesh.Surface, mesh.Texture is { } paint ? Upload(paint) : null, place));
                }
            }
            Add(draws, model.Parts);
            if (v.People) Add(draws, model.People);
            if (v.Cargo) Add(cargo, model.Cargo);
        }
        var hull = v.Collision && _model?.Hull is { } h ? Upload(h) : null;
        var (min, max) = _model is null ? (-Vector3.One, Vector3.One) : v.Pose is null ? (_model.Min, _model.Max) : _model.Bounds(0, v.Pose);
        var centre = (min + max) / 2;
        float reach = Vector3.Distance(min, max) / 2 * (1.3f + v.Open * 0.4f);
        EnsureTarget(v.Width, v.Height);
        Reset();

        var light = Matrix4x4.CreateLookAt(centre + Sun * reach * 3, centre, Vector3.UnitY) * Matrix4x4.CreateOrthographic(reach * 2, reach * 2, 0.01f, reach * 6);
        DrawShadows(draws, light);

        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, _msaa);
        _gl.Viewport(0, 0, (uint)v.Width, (uint)v.Height);
        _gl.ClearColor(v.Background.X, v.Background.Y, v.Background.Z, 1);
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        _gl.ActiveTexture(TextureUnit.Texture0);
        _gl.BindTexture(TextureTarget.Texture2D, _shadowMap);
        bool water = _model?.OnWater == true, ground = v.Mode != ViewMode.Triangles;
        if (ground && !water) DrawGround();
        Use(_car);
        DrawCar(draws, v.Mode);
        if (ground && water) // over the hull, which shines through
        {
            Blend(true);
            DrawGround();
            Blend(false);
            Use(_car);
        }
        if (cargo.Count > 0) // shines through the body
        {
            _gl.Disable(EnableCap.DepthTest);
            DrawCar(cargo, ViewMode.Shaded);
            _gl.Enable(EnableCap.DepthTest);
        }
        if (hull is not null) DrawLines(hull, v.Drift, new(0.35f, 0.85f, 0.55f));

        _gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, _msaa);
        _gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, v.Framebuffer);
        _gl.BlitFramebuffer(0, 0, v.Width, v.Height, 0, 0, v.Width, v.Height, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, v.Framebuffer);
        _gl.BindVertexArray(0);
        _gl.UseProgram(0);
        var error = _gl.GetError();
        if (error != GLEnum.NoError) throw new InvalidOperationException($"OpenGL error {error} while drawing.");
        return new(draws.Sum(d => d.Mesh.Count / 3), draws.Count);

        void DrawGround()
        {
            Use(_plane);
            Set(_plane, "uBackground", v.Background);
            Set(_plane, "uCentre", centre with { Y = 0 });
            Set(_plane, "uReach", reach * 3);
            Set(_plane, "uWater", water ? 1 : 0);
            Set(_plane, "uModel", Matrix4x4.CreateScale(MathF.Max(1, (reach * 3 + centre.Length()) / GroundSize)) * Matrix4x4.CreateTranslation(0, -0.001f, 0));
            Elements(_ground.Triangles, PrimitiveType.Triangles, _ground.Count);
        }

        void Use(uint program)
        {
            _gl.UseProgram(program);
            Set(program, "uViewProjection", v.Camera * v.Projection);
            Set(program, "uLight", light);
            Set(program, "uSun", Sun);
            Set(program, "uEye", v.Eye);
            Set(program, "uTexel", reach * 2 / ShadowSize);
            Set(program, "uShadow", 0);
            Set(program, "uPaint", 1);
            Set(program, "uFinish", 2);
        }
    }

    /// <summary>The same as a picture of its own.</summary>
    public Image Photograph(Model model, View view)
    {
        Show(model);
        uint width = (uint)view.Width, height = (uint)view.Height, colour = _gl.GenRenderbuffer(), frame = _gl.GenFramebuffer();
        _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, colour);
        _gl.RenderbufferStorage(RenderbufferTarget.Renderbuffer, InternalFormat.Rgba8, width, height);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, frame);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, RenderbufferTarget.Renderbuffer, colour);
        Render(view with { Framebuffer = frame });
        var raw = new byte[width * height * 4];
        fixed (byte* p = raw) _gl.ReadPixels(0, 0, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, p);
        _gl.DeleteFramebuffer(frame);
        _gl.DeleteRenderbuffer(colour);
        // GL starts at the bottom.
        var picture = new Image((int)width, (int)height);
        for (int y = 0; y < height; y++) Array.Copy(raw, (height - 1 - y) * width * 4, picture.Pixels, y * width * 4, width * 4);
        return picture;
    }

    private void DrawShadows(List<Draw> draws, Matrix4x4 light)
    {
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, _shadowTarget);
        _gl.Viewport(0, 0, ShadowSize, ShadowSize);
        _gl.Clear(ClearBufferMask.DepthBufferBit);
        _gl.UseProgram(_depth);
        Set(_depth, "uViewProjection", light);
        _gl.Disable(EnableCap.CullFace);
        _gl.Enable(EnableCap.PolygonOffsetFill);
        _gl.PolygonOffset(1.5f, 3);
        foreach (var draw in draws.Where(d => d.Surface.Opacity >= 1))
        {
            Set(_depth, "uModel", draw.Place);
            Elements(draw.Mesh.Triangles, PrimitiveType.Triangles, draw.Mesh.Count);
        }
        _gl.Disable(EnableCap.PolygonOffsetFill);
        _gl.Enable(EnableCap.CullFace);
    }

    private void DrawCar(List<Draw> draws, ViewMode mode)
    {
        if (mode == ViewMode.Triangles)
        {
            foreach (var draw in draws) DrawLines(draw.Mesh, draw.Place, new(0.93f, 0.72f, 0.36f));
            return;
        }
        Set(_car, "uMode", mode == ViewMode.Shape ? 2 : 0);
        foreach (var draw in draws.Where(d => d.Surface.Opacity >= 1)) Solid(draw);
        // Glass goes last, over everything behind it.
        if (mode == ViewMode.Shaded) Blend(true);
        foreach (var draw in draws.Where(d => d.Surface.Opacity < 1)) Solid(draw);
        Blend(false);

        void Solid(Draw draw)
        {
            var s = draw.Surface;
            Set(_car, "uModel", draw.Place);
            Set(_car, "uColour", s.Colour);
            Set(_car, "uMetal", s.Metal);
            Set(_car, "uRough", s.Rough);
            Set(_car, "uOpacity", s.Opacity);
            Set(_car, "uCoat", s.ClearCoat);
            Set(_car, "uPainted", draw.Paint is null ? 0 : 1);
            if (draw.Paint is { } paint)
            {
                Bind(TextureUnit.Texture1, paint.Colour);
                Bind(TextureUnit.Texture2, paint.Finish);
            }
            Elements(draw.Mesh.Triangles, PrimitiveType.Triangles, draw.Mesh.Count);
        }
    }

    /// <summary>For glass and water: they mix with what's behind them, and don't hide each other.</summary>
    private void Blend(bool on)
    {
        if (on) _gl.Enable(EnableCap.Blend); else _gl.Disable(EnableCap.Blend);
        _gl.BlendFuncSeparate(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha, BlendingFactor.Zero, BlendingFactor.One);
        _gl.DepthMask(!on);
    }

    private void DrawLines(Gpu mesh, Matrix4x4 place, Vector3 colour)
    {
        Set(_car, "uMode", 1);
        Set(_car, "uColour", colour);
        Set(_car, "uModel", place);
        Elements(mesh.Lines, PrimitiveType.Lines, mesh.Count * 2);
    }

    // ---------------------------------------------------------------- the API underneath

    private void Elements(uint vao, PrimitiveType kind, int count)
    {
        _gl.BindVertexArray(vao);
        _gl.DrawElements(kind, (uint)count, DrawElementsType.UnsignedInt, null);
    }

    // Avalonia shares its context, so nothing about the state can be taken for granted.
    private void Reset()
    {
        foreach (var cap in new[] { EnableCap.ScissorTest, EnableCap.StencilTest, EnableCap.Blend }) _gl.Disable(cap);
        _gl.Enable(EnableCap.DepthTest);
        _gl.DepthFunc(DepthFunction.Lequal);
        _gl.DepthMask(true);
        _gl.ColorMask(true, true, true, true);
        _gl.Enable(EnableCap.CullFace);
        _gl.CullFace(TriangleFace.Back);
        _gl.FrontFace(FrontFaceDirection.Ccw);
        for (uint unit = 0; unit < 3; unit++) _gl.BindSampler(unit, 0);
    }

    private Gpu Upload(ModelMesh mesh) => _meshes.TryGetValue(mesh, out var known) ? known : _meshes[mesh] = Create(mesh.Positions, mesh.Normals, mesh.Uvs, mesh.Indices);

    private void Bind(TextureUnit unit, uint texture)
    {
        _gl.ActiveTexture(unit);
        _gl.BindTexture(TextureTarget.Texture2D, texture);
    }

    private (uint, uint) Upload(ModelTexture paint)
    {
        if (_paints.TryGetValue(paint, out var known)) return known;
        return _paints[paint] = (Create(InternalFormat.Srgb8Alpha8, paint.Colour), Create(InternalFormat.Rgba8, paint.Finish));

        uint Create(InternalFormat format, byte[] pixels)
        {
            uint texture = _gl.GenTexture();
            Bind(TextureUnit.Texture1, texture);
            _gl.PixelStore(PixelStoreParameter.UnpackAlignment, 4);
            _gl.PixelStore(PixelStoreParameter.UnpackRowLength, 0);
            fixed (byte* p = pixels) _gl.TexImage2D(TextureTarget.Texture2D, 0, format, (uint)paint.Width, (uint)paint.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, p);
            _gl.GenerateMipmap(TextureTarget.Texture2D);
            foreach (var (name, value) in new[]
            {
                (TextureParameterName.TextureMinFilter, GLEnum.LinearMipmapLinear), (TextureParameterName.TextureMagFilter, GLEnum.Linear),
                (TextureParameterName.TextureWrapS, GLEnum.ClampToEdge), (TextureParameterName.TextureWrapT, GLEnum.ClampToEdge),
            }) _gl.TexParameter(TextureTarget.Texture2D, name, (int)value);
            return texture;
        }
    }

    /// <param name="normals">May be empty for something that's only drawn as lines.</param>
    /// <param name="uvs">May be empty for something without a texture.</param>
    private Gpu Create(float[] positions, float[] normals, float[] uvs, int[] indices)
    {
        var lines = new int[indices.Length * 2];
        for (int i = 0; i < indices.Length; i++) (lines[i * 2], lines[i * 2 + 1]) = (indices[i], indices[i % 3 == 2 ? i - 2 : i + 1]);
        uint p = Buffer(BufferTargetARB.ArrayBuffer, positions), n = Buffer(BufferTargetARB.ArrayBuffer, normals.Length > 0 ? normals : positions);
        uint? t = uvs.Length > 0 ? Buffer(BufferTargetARB.ArrayBuffer, uvs) : null;
        uint a = Buffer(BufferTargetARB.ElementArrayBuffer, indices), b = Buffer(BufferTargetARB.ElementArrayBuffer, lines);
        return new(Vao(p, n, t, a), Vao(p, n, t, b), t is { } own ? [p, n, a, b, own] : [p, n, a, b], indices.Length);
    }

    private uint Vao(uint positions, uint normals, uint? uvs, uint indices)
    {
        uint vao = _gl.GenVertexArray();
        _gl.BindVertexArray(vao);
        Attribute(0, positions, 3);
        Attribute(1, normals, 3);
        if (uvs is { } own) Attribute(2, own, 2);
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, indices);
        _gl.BindVertexArray(0);
        return vao;

        void Attribute(uint slot, uint buffer, int size)
        {
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, buffer);
            _gl.EnableVertexAttribArray(slot);
            _gl.VertexAttribPointer(slot, size, VertexAttribPointerType.Float, false, (uint)size * 4, (void*)0);
        }
    }

    private uint Buffer<T>(BufferTargetARB target, T[] data) where T : unmanaged
    {
        _gl.BindVertexArray(0);
        uint buffer = _gl.GenBuffer();
        _gl.BindBuffer(target, buffer);
        fixed (T* p = data) _gl.BufferData(target, (nuint)(data.Length * sizeof(T)), p, BufferUsageARB.StaticDraw);
        return buffer;
    }

    private void EnsureTarget(int width, int height)
    {
        if (_size == (width, height)) return;
        ReleaseTarget();
        _size = (width, height);
        _msaaColour = Storage(InternalFormat.Rgba8);
        _msaaDepth = Storage(InternalFormat.DepthComponent24);
        _msaa = _gl.GenFramebuffer();
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, _msaa);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, RenderbufferTarget.Renderbuffer, _msaaColour);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, RenderbufferTarget.Renderbuffer, _msaaDepth);
        CheckTarget();

        uint Storage(InternalFormat format)
        {
            uint buffer = _gl.GenRenderbuffer();
            _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, buffer);
            _gl.RenderbufferStorageMultisample(RenderbufferTarget.Renderbuffer, 4, format, (uint)width, (uint)height);
            return buffer;
        }
    }

    private void CheckTarget()
    {
        var status = _gl.CheckFramebufferStatus(FramebufferTarget.Framebuffer);
        if (status != GLEnum.FramebufferComplete) throw new InvalidOperationException($"Framebuffer incomplete: {status}");
    }

    private uint Program(string vertex, string fragment)
    {
        string header = _es ? "#version 300 es\nprecision highp float;\nprecision highp int;\n" : "#version 330 core\n";
        uint program = _gl.CreateProgram();
        foreach (var (type, source) in new[] { (ShaderType.VertexShader, vertex), (ShaderType.FragmentShader, fragment) })
        {
            uint shader = _gl.CreateShader(type);
            _gl.ShaderSource(shader, header + source);
            _gl.CompileShader(shader);
            if (_gl.GetShader(shader, ShaderParameterName.CompileStatus) == 0) throw new InvalidOperationException($"{type}: {_gl.GetShaderInfoLog(shader)}");
            _gl.AttachShader(program, shader);
            _gl.DeleteShader(shader);
        }
        _gl.LinkProgram(program);
        if (_gl.GetProgram(program, ProgramPropertyARB.LinkStatus) == 0) throw new InvalidOperationException(_gl.GetProgramInfoLog(program));
        return program;
    }

    private int At(uint program, string name) => _uniforms.TryGetValue((program, name), out int at) ? at : _uniforms[(program, name)] = _gl.GetUniformLocation(program, name);
    private void Set(uint program, string name, Matrix4x4 value) => _gl.UniformMatrix4(At(program, name), 1, false, (float*)&value);
    private void Set(uint program, string name, Vector3 value) => _gl.Uniform3(At(program, name), value.X, value.Y, value.Z);
    private void Set(uint program, string name, float value) => _gl.Uniform1(At(program, name), value);
    private void Set(uint program, string name, int value) => _gl.Uniform1(At(program, name), value);

    private void Delete(Gpu mesh)
    {
        _gl.DeleteVertexArray(mesh.Triangles);
        _gl.DeleteVertexArray(mesh.Lines);
        foreach (uint buffer in mesh.Buffers) _gl.DeleteBuffer(buffer);
    }

    private void ReleaseModel()
    {
        foreach (var mesh in _meshes.Values) Delete(mesh);
        foreach (var (colour, finish) in _paints.Values)
        {
            _gl.DeleteTexture(colour);
            _gl.DeleteTexture(finish);
        }
        _meshes.Clear();
        _paints.Clear();
    }

    private void ReleaseTarget()
    {
        if (_msaa == 0) return;
        _gl.DeleteFramebuffer(_msaa);
        _gl.DeleteRenderbuffer(_msaaColour);
        _gl.DeleteRenderbuffer(_msaaDepth);
        _msaa = 0;
    }

    public void Dispose()
    {
        ReleaseModel();
        Delete(_ground);
        ReleaseTarget();
        _gl.DeleteFramebuffer(_shadowTarget);
        _gl.DeleteTexture(_shadowMap);
        foreach (uint program in new[] { _car, _depth, _plane }) _gl.DeleteProgram(program);
    }
}
