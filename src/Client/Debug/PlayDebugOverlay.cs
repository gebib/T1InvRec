using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Client.Gameplay;
using T1InvRec.Data.Menus;
using T1InvRec.Data.World;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Top-left live gameplay overlay. Lines are color-coded by topic
///     (render, CPU/sim, memory, economy, player, world).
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

    public void Draw(SpriteBatch batch, Texture2D pixel, CodeFont font, MatchPlay match, Rectangle viewport) {
        _rows.Clear();
        BuildRows(match.CaptureDebug());

        var pad = 8;
        var x = viewport.X + pad;
        var y = viewport.Y + pad;
        var lineH = (int)CodeFont.LineHeight;
        var maxW = 0f;
        foreach (var row in _rows) {
            maxW = MathF.Max(maxW, font.Measure(row.Text).X);
        }

        var panel = new Rectangle(x - 4, y - 4, (int)MathF.Ceiling(maxW) + 12, _rows.Count * lineH + 8);
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UiBatch.Sampler);
        batch.Draw(pixel, panel, Panel);
        for (var i = 0; i < _rows.Count; i++) {
            var row = _rows[i];
            var top = y + i * lineH;
            font.Draw(batch, row.Text, new Vector2(x + 1, top + 1), Shadow);
            font.Draw(batch, row.Text, new Vector2(x, top), row.Color);
        }

        batch.End();
    }

    private void BuildRows(MatchDebugInfo info) {
        Add("DEBUG", Header);
        Add($"FPS   {_fps,5:0.0}  average: {_avgFps.Value:0.0}    {_frameMs,5:0.0} ms/f  average: {_avgFrameMs.Value:0.0}", Render);
        Add($"DRAW  {_drawMs,5:0.0} ms  average: {_avgDrawMs.Value:0.0}", Render);
        Add($"GPU   {_drawCount} draws  average: {_avgDraws.Value:0}    {_spriteCount} sprites  average: {_avgSprites.Value:0}", Render);
        Add($"CAM   z {info.Zoom:0.00}  look {info.LookX},{info.LookY}  hover {info.HoverX},{info.HoverY}", Render);
        Add($"VIEW  {info.ViewportW}x{info.ViewportH}  world {info.WorldViewW}x{info.ViewportH}  ui {info.UiScale:0.00}", Render);

        _avgSimSteps.Push(info.SimSteps);
        Add($"UPD   {_updateMs,5:0.0} ms  average: {_avgUpdateMs.Value:0.0}", Cpu);
        Add($"SIM   t {info.Tick}  +{info.SimSteps}/{info.TickRateHz}Hz  average: {_avgSimSteps.Value:0.0}  x{info.GameSpeed:0.00}", Cpu);

        Add($"GC    {_mem / (1024f * 1024f):0.0} MB   gen0 {_gc0}", Memory);

        if (info.Winner >= 0) {
            Add(info.LocalWon ? "OUTCOME  WIN" : "OUTCOME  LOSS  P" + info.Winner, Outcome);
        }

        var spare = info.PowerIn - info.PowerOut;
        Add(info.LowPower
            ? $"PWR   LOW  {info.PowerIn}/{info.PowerOut}"
            : $"PWR   {info.PowerIn}/{info.PowerOut}  +{spare}", Economy);
        Add($"CASH  ${info.Credits}   ore {info.Ore}", Economy);

        Add($"YOU   P{info.LocalPlayer} {info.Faction}  u {info.UnitsMine}/{info.UnitsAll}  b {info.BuildingsMine}/{info.BuildingsAll}  sel {info.Selection}", Player);
        if (info.HoveredId >= 0) {
            Add($"HOVER id {info.HoveredId}", Player);
        }

        if (info.QueueCount > 0) {
            var job = info.FrontJob ?? "?";
            var state = info.FrontReady ? "READY" : info.FrontStandby ? "STANDBY" : "run";
            Add($"PROD  {info.QueueCount}  {job}  {state}", Player);
        } else {
            Add("PROD  idle", Player);
        }

        if (info.PlaceMode is { } place) {
            Add("MODE  PLACE " + place, Player);
        } else if (info.Repair) {
            Add("MODE  REPAIR", Player);
        } else if (info.Sell) {
            Add("MODE  SELL", Player);
        }

        var fog = info.Fog ? "FOG ON" : "fog off";
        var freeze = info.DayFrozen ? " day-freeze" : "";
        var sim = info.GameFrozen ? " sim-freeze" : "";
        Add($"MAP   {info.MapId}  {info.MapW}x{info.MapH} tiles  {info.MapW * WorldMetrics.MetersPerTile}×{info.MapH * WorldMetrics.MetersPerTile} m  {fog}  {info.Clock}{freeze}{sim}", World);

        var matchAi = info.MatchAiDifficulty >= 0
            ? AiDifficultyCatalog.DebugLabel(info.MatchAiDifficulty)
            : "none";
        Add($"AI    match {matchAi}", Player);
        Add($"AUTO  skirmis {(info.AutoSkirmish ? "on" : "off")}  {AiDifficultyCatalog.DebugLabel(info.AutoSkirmishDifficulty)}  {info.AutoSkirmishMapLabel}", Player);
    }

    private void Add(string text, Color color) {
        _rows.Add(new Row(text, color));
    }

    private readonly record struct Row(string Text, Color Color);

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
    public bool DayFrozen { get; init; }
    public bool GameFrozen { get; init; }
    public int Winner { get; init; } = -1;
    public bool LocalWon { get; init; }
    public string? PlaceMode { get; init; }
    public bool Repair { get; init; }
    public bool Sell { get; init; }
    public int MatchAiDifficulty { get; init; } = -1;
    public bool AutoSkirmish { get; init; }
    public int AutoSkirmishDifficulty { get; init; } = 2;
    public string AutoSkirmishMapLabel { get; init; } = "";
}
