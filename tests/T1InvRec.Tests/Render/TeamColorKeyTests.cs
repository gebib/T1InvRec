using Microsoft.Xna.Framework;
using T1InvRec.Render.Shaders;

namespace T1InvRec.Tests.Render;

public sealed class TeamColorKeyTests {
    [Fact]
    public void MagentaPatch_IsKey() {
        Assert.True(TeamColorKey.IsKey(255, 0, 255));
        Assert.True(TeamColorKey.IsKey(180, 0, 180));
        Assert.True(TeamColorKey.IsKey(90, 12, 88));
    }

    [Fact]
    public void AuthoredAlbedo_IsNotKey() {
        Assert.False(TeamColorKey.IsKey(62, 92, 58));
        Assert.False(TeamColorKey.IsKey(48, 58, 44));
        Assert.False(TeamColorKey.IsKey(48, 50, 54));
        Assert.False(TeamColorKey.IsKey(58, 60, 56));
        Assert.False(TeamColorKey.IsKey(198, 164, 118));
        Assert.False(TeamColorKey.IsKey(0, 0, 0));
        Assert.False(TeamColorKey.IsKey(255, 255, 255));
    }

    [Fact]
    public void Remap_KeepsShadeAndAppliesTeam() {
        var team = new Color(25, 130, 255);
        var mapped = TeamColorKey.Remap(new Color(128, 0, 128, 255), team);
        Assert.Equal(12, mapped.R);
        Assert.Equal(65, mapped.G);
        Assert.Equal(128, mapped.B);
        Assert.Equal(255, mapped.A);
    }

    [Fact]
    public void Remap_LeavesOliveUnchanged() {
        var olive = new Color(62, 92, 58, 255);
        var mapped = TeamColorKey.Remap(olive, new Color(255, 40, 40));
        Assert.Equal(olive, mapped);
    }

    [Fact]
    public void RemapPixels_OnlyTouchesKeyTexels() {
        var team = new Color(25, 130, 255);
        var pixels = new[] {
            new Color(255, 0, 255, 255),
            new Color(62, 92, 58, 255)
        };
        TeamColorKey.RemapPixels(pixels, team);
        Assert.Equal(team, pixels[0]);
        Assert.Equal(new Color(62, 92, 58, 255), pixels[1]);
    }

    [Fact]
    public void SpriteProjection_MapsScreenCenterToClipOrigin() {
        var clip = Vector4.Transform(new Vector4(640, 360, 0, 1), TeamColorPass.SpriteProjection(1280, 720));
        Assert.InRange(clip.X / clip.W, -0.02f, 0.02f);
        Assert.InRange(clip.Y / clip.W, -0.02f, 0.02f);
    }
}
