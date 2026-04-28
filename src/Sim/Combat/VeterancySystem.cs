namespace T1InvRec.Sim.Combat;

/*
 * File: src/Sim/Combat/VeterancySystem.cs
 *
 * Unit veterancy ranks from GDD a0 §12.2.
 */

/// <summary>Unit veterancy ranks (a0 §12.2).</summary>
public static class VeterancySystem {
    public const int VeteranXp = 100;
    public const int EliteXp = 250;
    public const int HeroicXp = 500;
    public const int KillXp = 50;
    public const int StructureXp = 25;

    /// <summary>0 regular, 1 veteran, 2 elite, 3 heroic.</summary>
    public static int Rank(int xp) {
        if (xp >= HeroicXp) {
            return 3;
        }

        if (xp >= EliteXp) {
            return 2;
        }

        if (xp >= VeteranXp) {
            return 1;
        }

        return 0;
    }
}
