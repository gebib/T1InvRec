using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Client.Gameplay;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Live telemetry overlay. When the debug_hud flag is on it draws from the first
///     running frame (menus, loading, match). In a match it clips to the inner blue playable rect.
///     Left stack is color-coded by topic; rules are dark gray section breaks.
/// </summary>
public sealed class PlayDebugOverlay {
    private static readonly Color Render = new(255, 78, 68);
    private static readonly Color Cpu = new(110, 210, 255);
    private static readonly Color Memory = new(198, 128, 255);
    private static readonly Color Economy = new(255, 208, 64);
    private static readonly Color Player = new(255, 158, 56);
    private static readonly Color World = new(72, 224, 168);
    private static readonly Color Outcome = new(255, 96, 176);
    private static readonly Color Header = new(210, 216, 222);
    private static readonly Color Shadow = new(0, 0, 0, 200);
    private static readonly Color Panel = new(8, 10, 12, 170);
    private static readonly Color Rule = new(90, 92, 96);
    private static readonly RasterizerState ClipRaster = new() {
        CullMode = CullMode.None,
        ScissorTestEnable = true
    };
    private const int DividerHeight = 5;

    private readonly Stopwatch _update = new();
    private readonly Stopwatch _draw = new();
    private readonly List<Row> _rows = [];
    private readonly RollingAvg _avgFps = new();
    private readonly RollingAvg _avgFrameMs = new();
    private readonly RollingAvg _avgDrawMs = new();
    private readonly RollingAvg _avgDraws = new();
    private readonly RollingAvg _avgSprites = new();
    private readonly RollingAvg _avgUpdateMs = new();
    private readonly RollingAvg _avgSimSteps = new();
    private float _fps = 60f;
    private float _frameMs = 16.6f;
    private float _updateMs;
    private float _drawMs;
    private int _drawCount;
    private int _spriteCount;
    private int _gc0;
    private long _mem;

    /// <summary>Last drawn DEBUG panel in backbuffer pixels. Empty when it did not draw.</summary>
    public Rectangle LastPanelRect { get; private set; }

    public void BeginUpdate() {
        _update.Restart();
    }

    public void EndUpdate() {
        _update.Stop();
        _updateMs = (float)_update.Elapsed.TotalMilliseconds;
        _avgUpdateMs.Push(_updateMs);
    }

    public void SampleFps(GameTime gameTime) {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (dt <= 0.0001f) {
            return;
        }

        _frameMs = dt * 1000f;
        _fps = 1f / dt;
        _avgFps.Push(_fps);
        _avgFrameMs.Push(_frameMs);
    }

    public void BeginDraw() {
        _draw.Restart();
    }

    public void EndDraw(GraphicsDevice device) {
        _draw.Stop();
        _drawMs = (float)_draw.Elapsed.TotalMilliseconds;
        var metrics = device.Metrics;
        _drawCount = (int)metrics.DrawCount;
        _spriteCount = (int)metrics.SpriteCount;
        _avgDrawMs.Push(_drawMs);
        _avgDraws.Push(_drawCount);
        _avgSprites.Push(_spriteCount);
        _mem = GC.GetTotalMemory(false);
        _gc0 = GC.CollectionCount(0);
    }

    public void Draw(
        SpriteBatch batch,
        Texture2D pixel,
        CodeFont font,
        MatchPlay match,
        Rectangle viewport,
        bool inMatch = false) {
        _rows.Clear();
        var info = inMatch ? match.CaptureDebug() : new MatchDebugInfo();
        BuildRows(info, inMatch);

        var pad = 8;
        var x = viewport.X + pad;
        var y = viewport.Y + pad;
        var lineH = (int)CodeFont.LineHeight;
        var maxW = 0f;
        var contentH = 0;
        foreach (var row in _rows) {
            if (!row.Divider) {
                maxW = MathF.Max(maxW, font.Measure(row.Text).X);
            }

            contentH += row.Height > 0 ? row.Height : lineH;
        }

        var panel = new Rectangle(x - 4, y - 4, (int)MathF.Ceiling(maxW) + 12, contentH + 8);
        var device = batch.GraphicsDevice;
        var clip = Rectangle.Intersect(viewport, device.Viewport.Bounds);
        if (clip.Width < 1 || clip.Height < 1) {
            LastPanelRect = Rectangle.Empty;
            return;
        }

        LastPanelRect = panel;

        var prevScissor = device.ScissorRectangle;
        device.ScissorRectangle = clip;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UiBatch.Sampler, DepthStencilState.None, ClipRaster);
        batch.Draw(pixel, panel, Panel);
        var top = y;
        foreach (var row in _rows) {
            var height = row.Height > 0 ? row.Height : lineH;
            if (row.Divider) {
                var lineY = top + height / 2;
                var inset = 6;
                var ruleW = Math.Max(1, (int)MathF.Ceiling(maxW) - inset * 2);
                batch.Draw(pixel, new Rectangle(x + inset, lineY, ruleW, 1), Rule);
            } else {
                font.Draw(batch, row.Text, new Vector2(x + 1, top + 1), Shadow);
                font.Draw(batch, row.Text, new Vector2(x, top), row.Color);
            }

            top += height;
        }

        batch.End();
        device.ScissorRectangle = prevScissor;
    }

    private void BuildRows(MatchDebugInfo info, bool inMatch) {
        Add("DEBUG", Header);
        RuleOff();
        Add($"FPS   {_fps,5:0.0}  {_frameMs,5:0.0} ms/f  draw {_drawMs,4:0.0}  {_spriteCount} spr", Render);
        RuleOff();
        if (inMatch) {
            _avgSimSteps.Push(info.SimSteps);
            Add($"SIM   t {info.Tick}  +{info.SimSteps}/{info.TickRateHz}Hz  x{info.GameSpeed:0.00}  upd {_updateMs,4:0.0} ms", Cpu);
            var day = info.GameFrozen || info.ClockFrozen ? "day-hold" : $"day x{info.DayNightSpeed:0.00}";
            var simHold = info.GameFrozen ? "sim-freeze" : "running";
            Add($"TIME  {info.Clock}  {simHold}  {day}", World);
        } else {
            Add($"UPD   {_updateMs,4:0.0} ms", Cpu);
        }

        RuleOff();
        Add($"GC    {_mem / (1024f * 1024f):0.0} MB   gen0 {_gc0}", Memory);
        if (!inMatch) {
            return;
        }

        RuleOff();
        Add($"UNITS {info.UnitsAll}", Player);
        Add($"INF   {info.InfantryAll}", Player);
        Add($"VEH   {info.VehiclesAll}", Player);
        RuleOff();
        Add($"U     {info.UnitsMine}/{info.UnitsAll}  b {info.BuildingsMine}/{info.BuildingsAll}  sel {info.Selection}  P{info.LocalPlayer} {info.Faction}", Player);
        if (info.Winner >= 0) {
            Add(info.LocalWon ? "OUTCOME  WIN" : "OUTCOME  LOSS  P" + info.Winner, Outcome);
        }

        RuleOff();
        var fog = info.Fog ? "FOG ON" : "fog off";
        Add($"MAP   {info.MapId}  {info.MapW}x{info.MapH}  {fog}", World);
        var split = info.Team1Count > 0 && info.Team2Count > 0
            ? info.Team1Count + "v" + info.Team2Count
            : "";
        Add($"AUTO  {(info.AutoSkirmish ? "on" : "off")}  AI {AiDifficultyCatalog.DebugLabel(info.AutoSkirmishDifficulty)}  {split}  {info.AutoSkirmishMapLabel}", Player);
    }

    private void Add(string text, Color color) {
        _rows.Add(new Row(text, color, 0, false));
    }

    private void RuleOff() {
        _rows.Add(new Row("", Color.Transparent, DividerHeight, true));
    }

    private readonly record struct Row(string Text, Color Color, int Height, bool Divider);

    private sealed class RollingAvg {
        private readonly float[] _samples = new float[90];
        private int _count;
        private int _next;
        private double _sum;

        public float Value => _count == 0 ? 0f : (float)(_sum / _count);

        public void Push(float sample) {
            if (_count < _samples.Length) {
                _samples[_count++] = sample;
                _sum += sample;
                return;
            }

            _sum -= _samples[_next];
            _samples[_next] = sample;
            _sum += sample;
            _next = (_next + 1) % _samples.Length;
        }
    }
}

/// <summary>Live match fields the debug overlay samples each frame.</summary>
public sealed class MatchDebugInfo {
    public int Tick { get; init; }
    public int SimSteps { get; init; }
    public int TickRateHz { get; init; } = 10;
    public float GameSpeed { get; init; } = 1f;
    public float Zoom { get; init; } = 1f;
    public float UiScale { get; init; } = 1f;
    public int LookX { get; init; }
    public int LookY { get; init; }
    public int HoverX { get; init; }
    public int HoverY { get; init; }
    public int ViewportW { get; init; }
    public int ViewportH { get; init; }
    public int WorldViewW { get; init; }
    public int LocalPlayer { get; init; }
    public string Faction { get; init; } = "";
    public int Credits { get; init; }
    public int Ore { get; init; }
    public int PowerIn { get; init; }
    public int PowerOut { get; init; }
    public bool LowPower { get; init; }
    public int UnitsMine { get; init; }
    public int UnitsAll { get; init; }
    public int InfantryAll { get; init; }
    public int VehiclesAll { get; init; }
    public int BuildingsMine { get; init; }
    public int BuildingsAll { get; init; }
    public int Selection { get; init; }
    public int HoveredId { get; init; } = -1;
    public int QueueCount { get; init; }
    public string? FrontJob { get; init; }
    public bool FrontReady { get; init; }
    public bool FrontStandby { get; init; }
    public string MapId { get; init; } = "";
    public int MapW { get; init; }
    public int MapH { get; init; }
    public bool Fog { get; init; }
    public string Clock { get; init; } = "";
    public float DayNightSpeed { get; init; } = 1f;
    public bool GameFrozen { get; init; }
    public bool ClockFrozen { get; init; }
    public int Winner { get; init; } = -1;
    public bool LocalWon { get; init; }
    public string? PlaceMode { get; init; }
    public bool Repair { get; init; }
    public bool Sell { get; init; }
    public int MatchAiDifficulty { get; init; } = -1;
    public bool AutoSkirmish { get; init; }
    public int AutoSkirmishDifficulty { get; init; } = 2;
    public string AutoSkirmishMapLabel { get; init; } = "";
    public int Team1Count { get; init; }
    public int Team2Count { get; init; }
}
