using Microsoft.Xna.Framework;

namespace T1InvRec.Audio;

/// <summary>A unit (or other world object) that should speak from the map, not the HUD.</summary>
public readonly record struct WorldSoundSpot(string DefId, int WorldX, int WorldY, Vector2 Screen);
