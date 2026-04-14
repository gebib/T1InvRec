using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;

namespace T1InvRec.UI.Core;

/// <summary>
///     Loads menu PNGs next to the exe (csproj glob), not MGCB. Swap the atlas files for production art.
/// </summary>
public sealed class UiContent : IDisposable {
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);

    public UiAtlas Buttons { get; private set; } = new();
    public UiAtlas Panels { get; private set; } = new();
    public Texture2D? WindowBackdrop { get; private set; }

    public void Load(GraphicsDevice device, string? contentRoot = null) {
        var root = string.IsNullOrWhiteSpace(contentRoot)
            ? ContentPaths.ResolveContentRoot()
            : contentRoot;
        var menus = Path.Combine(root, "UI", "Menus");
        Buttons = UiAtlas.Load(device, Path.Combine(menus, "atl_ui_buttons.json"));
        Panels = UiAtlas.Load(device, Path.Combine(menus, "atl_ui_panels.json"));

        TryLoad(device, menus, "MenuBackground");
        TryLoad(device, menus, "lockedLock");
        TryLoad(device, menus, "studioLogo");
        TryLoad(device, menus, "arrow");
        TryLoad(device, menus, "HazardMark");
        TryLoad(device, menus, "GenericMouse");
        TryLoad(device, menus, "NAAFemblem");
        TryLoad(device, menus, "ACFemblem_gray");
        TryLoad(device, menus, "KethraneEmblem");
        TryLoad(device, menus, "KethraneEmblem_gray");

        foreach (var faction in CampaignLocks.PlayableEmblems) {
            var stem = CampaignLocks.EmblemAssetStem(faction);
            TryLoad(device, menus, stem);
            TryLoad(device, menus, stem + "_Locked");
            TryLoad(device, menus, stem + "_Complete");
        }

        var ranks = Path.Combine(root, "UI", "Ranks");
        if (Directory.Exists(ranks)) {
            foreach (var file in Directory.EnumerateFiles(ranks, "*.png")) {
                TryLoad(device, ranks, Path.GetFileNameWithoutExtension(file));
            }
        }

        var superweapons = Path.Combine(root, "UI", "Superweapons");
        if (Directory.Exists(superweapons)) {
            foreach (var file in Directory.EnumerateFiles(superweapons, "*.png")) {
                TryLoad(device, superweapons, Path.GetFileNameWithoutExtension(file));
            }
        }

        var icons = Path.Combine(root, "UI", "Icons");
        if (Directory.Exists(icons)) {
            foreach (var file in Directory.EnumerateFiles(icons, "*.png")) {
                TryLoad(device, icons, Path.GetFileNameWithoutExtension(file));
            }
        }

        var steam = Path.Combine(root, "UI", "Steam");
        TryLoad(device, steam, "default_avatar");

        if (TryGet("MenuBackground", out var backdrop)) {
            WindowBackdrop = backdrop;
        }
    }

    public Texture2D? Emblem(FactionId faction, bool locked, bool complete) {
        if (complete && TryGet(CampaignLocks.EmblemAssetStem(faction) + "_Complete", out var done)) {
            return done;
        }

        if (locked) {
            if (faction == FactionId.NAAF && TryGet(CampaignLocks.EmblemAssetStem(faction) + "_Locked", out var naafLock)) {
                return naafLock;
            }

            if (faction == FactionId.ACF && TryGet("ACFemblem_gray", out var acfGray)) {
                return acfGray;
            }

            if (faction == FactionId.UFO_Kethrani && TryGet("KethraneEmblem_gray", out var kethGray)) {
                return kethGray;
            }

            if (TryGet(CampaignLocks.EmblemAssetStem(faction) + "_Locked", out var pad)) {
                return pad;
            }
        }

        if (faction == FactionId.NAAF && TryGet("NAAFemblem", out var naaf)) {
            return naaf;
        }

        if (faction == FactionId.UFO_Kethrani && TryGet("KethraneEmblem", out var keth)) {
            return keth;
        }

        TryGet(CampaignLocks.EmblemAssetStem(faction), out var open);
        return open;
    }

    public Texture2D? Rank(int level, string variant = "a") {
        TryGet(RankCatalog.Stem(level, variant), out var texture);
        return texture;
    }

    public Texture2D? Superweapon(string stem) {
        return string.IsNullOrWhiteSpace(stem) ? null : TryGet(stem, out var texture) ? texture : null;
    }

    public bool TryGet(string name, out Texture2D texture) {
        return _textures.TryGetValue(name, out texture!);
    }

    private void TryLoad(GraphicsDevice device, string folder, string stem) {
        var path = Path.Combine(folder, stem + ".png");
        if (!File.Exists(path) || _textures.ContainsKey(stem)) {
            return;
        }

        _textures[stem] = UiMippedTexture.FromFile(device, path);
    }

    public void Dispose() {
        Buttons.Dispose();
        Panels.Dispose();
        foreach (var texture in _textures.Values) {
            texture.Dispose();
        }

        _textures.Clear();
        WindowBackdrop = null;
        UiLocaleFlag.Dispose();
    }
}
