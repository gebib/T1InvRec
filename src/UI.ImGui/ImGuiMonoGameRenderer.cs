using System.Runtime.InteropServices;
using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using Vector2 = System.Numerics.Vector2;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace T1InvRec.UI.ImGui;

/// <summary>
///     Minimal MonoGame backend for ImGui.NET — editor / debug tools only.
/// </summary>
public sealed class ImGuiMonoGameRenderer : IDisposable {
    private GraphicsDevice _device = null!;
    private BasicEffect _effect = null!;
    private Texture2D? _fontTexture;
    private IndexBuffer _indexBuffer = null!;
    private int _indexBufferSize;
    private byte[] _indexData = [];
    private int _previousScrollWheel;
    private int _previousHorizontalWheel;
    private RasterizerState _rasterizerState = null!;
    private DynamicVertexBuffer _vertexBuffer = null!;
    private int _vertexBufferSize;
    private byte[] _vertexData = [];
    private int _windowHeight;
    private int _windowWidth;

    public void Dispose() {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
        _fontTexture?.Dispose();
        _effect?.Dispose();
        _rasterizerState?.Dispose();
        ImGuiNET.ImGui.DestroyContext();
    }

    public void Initialize(Game game) {
        _device = game.GraphicsDevice;
        _windowWidth = _device.PresentationParameters.BackBufferWidth;
        _windowHeight = _device.PresentationParameters.BackBufferHeight;

        ImGuiNET.ImGui.CreateContext();
        var io = ImGuiNET.ImGui.GetIO();
        io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.Fonts.AddFontDefault();
        CreateFontTexture();
        RebuildDeviceObjects();
    }

    public void BeginFrame(GameTime gameTime, bool updateInput) {
        var io = ImGuiNET.ImGui.GetIO();
        io.DisplaySize = new Vector2(_windowWidth, _windowHeight);
        io.DisplayFramebufferScale = Vector2.One;
        io.DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (updateInput) {
            UpdateInput(io);
        }

        ImGuiNET.ImGui.NewFrame();
    }

    public void EndFrame(SpriteBatch spriteBatch) {
        ImGuiNET.ImGui.Render();
        RenderDrawData(ImGuiNET.ImGui.GetDrawData(), spriteBatch);
    }

    public void OnResolutionChanged(int width, int height) {
        _windowWidth = width;
        _windowHeight = height;
    }

    private void UpdateInput(ImGuiIOPtr io) {
        var mouse = Mouse.GetState();
        if (!InputListen.WindowActive) {
            io.MouseDown[0] = false;
            io.MouseDown[1] = false;
            io.MouseDown[2] = false;
            io.MouseDown[3] = false;
            io.MouseDown[4] = false;
            io.MouseWheel = 0;
            io.MouseWheelH = 0;
            io.KeyCtrl = false;
            io.KeyShift = false;
            io.KeyAlt = false;
            _previousScrollWheel = mouse.ScrollWheelValue;
            _previousHorizontalWheel = mouse.HorizontalScrollWheelValue;
            return;
        }

        var keyboard = Keyboard.GetState();

        io.MousePos = new Vector2(mouse.X, mouse.Y);
        io.MouseDown[0] = mouse.LeftButton == ButtonState.Pressed;
        io.MouseDown[1] = mouse.RightButton == ButtonState.Pressed;
        io.MouseDown[2] = mouse.MiddleButton == ButtonState.Pressed;
        io.MouseDown[3] = mouse.XButton1 == ButtonState.Pressed;
        io.MouseDown[4] = mouse.XButton2 == ButtonState.Pressed;
        io.MouseWheel = (mouse.ScrollWheelValue - _previousScrollWheel) / 120f;
        io.MouseWheelH = (mouse.HorizontalScrollWheelValue - _previousHorizontalWheel) / 120f;
        _previousScrollWheel = mouse.ScrollWheelValue;
        _previousHorizontalWheel = mouse.HorizontalScrollWheelValue;

        io.KeyCtrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        io.KeyShift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        io.KeyAlt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
    }

    private void CreateFontTexture() {
        var io = ImGuiNET.ImGui.GetIO();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out var width, out var height, out var bytesPerPixel);
        var data = new byte[width * height * bytesPerPixel];
        Marshal.Copy(pixels, data, 0, data.Length);

        _fontTexture?.Dispose();
        _fontTexture = new Texture2D(_device, width, height, false, SurfaceFormat.Color);
        _fontTexture.SetData(data);
        io.Fonts.SetTexID(1);
    }

    private void RebuildDeviceObjects() {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
        _effect?.Dispose();
        _rasterizerState?.Dispose();

        _vertexBuffer = new DynamicVertexBuffer(_device, VertexPositionColorTexture.Declaration, 1000, BufferUsage.WriteOnly);
        _indexBuffer = new IndexBuffer(_device, IndexElementSize.SixteenBits, 2000, BufferUsage.WriteOnly);

        _effect = new BasicEffect(_device) {
            TextureEnabled = true,
            VertexColorEnabled = true,
            Projection = Matrix.CreateOrthographicOffCenter(0, _windowWidth, _windowHeight, 0, -1, 1),
            View = Matrix.Identity,
            World = Matrix.Identity
        };

        _rasterizerState = new RasterizerState {
            CullMode = CullMode.None,
            ScissorTestEnable = true
        };
    }

    private void RenderDrawData(ImDrawDataPtr drawData, SpriteBatch spriteBatch) {
        if (drawData.CmdListsCount == 0) {
            return;
        }

        spriteBatch.End();

        var io = ImGuiNET.ImGui.GetIO();
        drawData.ScaleClipRects(io.DisplayFramebufferScale);

        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = _rasterizerState;
        _device.SamplerStates[0] = SamplerState.PointClamp;

        _effect!.Projection = Matrix.CreateOrthographicOffCenter(0, io.DisplaySize.X, io.DisplaySize.Y, 0, -1, 1);

        for (var i = 0; i < drawData.CmdListsCount; i++) {
            var commandList = drawData.CmdLists[i];
            UploadBuffers(commandList);

            for (var cmd = 0; cmd < commandList.CmdBuffer.Size; cmd++) {
                var drawCommand = commandList.CmdBuffer[cmd];
                if (drawCommand.TextureId != 1 || _fontTexture is null) {
                    continue;
                }

                var clip = drawCommand.ClipRect;
                _device.ScissorRectangle = new Rectangle(
                    (int)clip.X,
                    (int)clip.Y,
                    (int)(clip.Z - clip.X),
                    (int)(clip.W - clip.Y));

                _effect.Texture = _fontTexture;
                _effect.TextureEnabled = true;
                _effect.CurrentTechnique.Passes[0].Apply();

                _device.SetVertexBuffer(_vertexBuffer);
                _device.Indices = _indexBuffer;
                _device.DrawIndexedPrimitives(
                    PrimitiveType.TriangleList,
                    (int)drawCommand.VtxOffset,
                    0,
                    commandList.VtxBuffer.Size,
                    (int)drawCommand.IdxOffset,
                    (int)drawCommand.ElemCount / 3);
            }
        }

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
    }

    private void UploadBuffers(ImDrawListPtr commandList) {
        var totalVertices = commandList.VtxBuffer.Size;
        var totalIndices = commandList.IdxBuffer.Size;
        var vertexStride = Marshal.SizeOf<ImDrawVert>();
        var vertexBytesRequired = totalVertices * vertexStride;
        var indexBytesRequired = totalIndices * sizeof(ushort);

        if (_vertexData.Length < vertexBytesRequired) {
            _vertexData = new byte[vertexBytesRequired];
        }

        if (_indexData.Length < indexBytesRequired) {
            _indexData = new byte[indexBytesRequired];
        }

        Marshal.Copy(commandList.VtxBuffer.Data, _vertexData, 0, vertexBytesRequired);
        Marshal.Copy(commandList.IdxBuffer.Data, _indexData, 0, indexBytesRequired);

        if (_vertexBufferSize < totalVertices) {
            _vertexBuffer?.Dispose();
            _vertexBuffer = new DynamicVertexBuffer(_device, VertexPositionColorTexture.Declaration, totalVertices, BufferUsage.WriteOnly);
            _vertexBufferSize = totalVertices;
        }

        if (_indexBufferSize < totalIndices) {
            _indexBuffer?.Dispose();
            _indexBuffer = new IndexBuffer(_device, IndexElementSize.SixteenBits, totalIndices, BufferUsage.WriteOnly);
            _indexBufferSize = totalIndices;
        }

        var vertices = new VertexPositionColorTexture[totalVertices];
        for (var i = 0; i < totalVertices; i++) {
            var offset = i * vertexStride;
            var x = BitConverter.ToSingle(_vertexData, offset);
            var y = BitConverter.ToSingle(_vertexData, offset + 4);
            var u = BitConverter.ToSingle(_vertexData, offset + 8);
            var v = BitConverter.ToSingle(_vertexData, offset + 12);
            var color = BitConverter.ToUInt32(_vertexData, offset + 16);
            vertices[i] = new VertexPositionColorTexture(
                new XnaVector2(x, y),
                UnpackColor(color),
                new XnaVector2(u, v));
        }

        _vertexBuffer.SetData(vertices, 0, totalVertices);

        var indices = new ushort[totalIndices];
        Buffer.BlockCopy(_indexData, 0, indices, 0, indexBytesRequired);
        _indexBuffer.SetData(indices, 0, totalIndices);
    }

    private static XnaColor UnpackColor(uint color) {
        return new XnaColor(
            (byte)((color >> 0) & 0xFF),
            (byte)((color >> 8) & 0xFF),
            (byte)((color >> 16) & 0xFF),
            (byte)((color >> 24) & 0xFF));
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private readonly struct VertexPositionColorTexture : IVertexType {
        public static readonly VertexDeclaration Declaration = new(
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));

        public readonly XnaVector2 Position;
        public readonly XnaColor Color;
        public readonly XnaVector2 TextureCoordinate;

        public VertexPositionColorTexture(XnaVector2 position, XnaColor color, XnaVector2 textureCoordinate) {
            Position = position;
            Color = color;
            TextureCoordinate = textureCoordinate;
        }

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }
}
