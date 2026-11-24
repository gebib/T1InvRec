using Microsoft.Xna.Framework;
using T1InvRec.Data.Hardware;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.UI.Menus;

/// <summary>Top-left system readout on the first multiplayer screen.</summary>
public static class SystemHardwarePanel {
    public static void Draw(UiContext context, MenuHost host, int x, int y) {
        var rank = host.SystemRank;
        var hardware = host.Hardware;
        var tag = host.SystemRankTag();
        var color = host.SystemRankColor();
        var title = string.IsNullOrWhiteSpace(tag) ? host.T("ui.mp.system_pending") : "SYSTEM " + tag;
        UiDraw.Text(context, title, new Vector2(x, y), UiTheme.CyanSoft, UiType.Caption);
        var row = y + 28;
        DrawRow(context, host.T("ui.mp.system_cpu"), hardware?.CpuName ?? "—", rank?.CpuRank ?? 0, x, row, color);
        DrawRow(context, host.T("ui.mp.system_gpu"), hardware?.GpuName ?? "—", rank?.GpuRank ?? 0, x, row + 22, color);
        var ram = hardware is null || hardware.RamGigabytes <= 0 ? "—" : hardware.RamGigabytes + " GB";
        DrawRow(context, host.T("ui.mp.system_ram"), ram, rank?.RamRank ?? 0, x, row + 44, color);
        DrawRow(context, host.T("ui.mp.system_display"), DisplayLine(hardware), rank?.DisplayRank ?? 0, x, row + 66, color);
        var level = string.IsNullOrWhiteSpace(tag)
            ? host.T("ui.mp.system_pending")
            : SystemRankCatalog.Title(tag) + "  [" + tag + "]";
        UiDraw.Text(context, host.T("ui.mp.system_rank_level"), new Vector2(x, row + 92), UiTheme.CyanSoft, UiType.Caption);
        UiDraw.Text(context, level, new Vector2(x + 140, row + 92), color, UiType.Caption);
    }

    private static void DrawRow(
        UiContext context,
        string label,
        string value,
        int score,
        int x,
        int y,
        Color accent) {
        UiDraw.Text(context, label, new Vector2(x, y), UiTheme.CyanSoft, UiType.Caption);
        var clipped = value.Length > 28 ? value[..27] + "…" : value;
        UiDraw.Text(context, clipped, new Vector2(x + 92, y), UiTheme.Text, UiType.Caption);
        if (score >= SystemRankCatalog.MinScore) {
            UiDraw.TextRight(context, SystemRankCatalog.Ordinal(score), new Vector2(x + 520, y), accent, UiType.Caption);
        }
    }

    private static string DisplayLine(HardwareProfile? hardware) {
        if (hardware is null || hardware.Displays.Count == 0) {
            return "—";
        }

        var primary = hardware.PrimaryDisplay;
        var id = primary is null ? "" : primary.Id;
        return hardware.Displays.Count + "/" + hardware.Displays.Count + " Primary " + id;
    }
}
