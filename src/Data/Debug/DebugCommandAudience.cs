namespace T1InvRec.Data.Debug;

/// <summary>
///     Who a terminal command is for. Help lists these as two top-level lanes.
///     Ask before putting a new command in <see cref="Player"/> if it is not obvious.
/// </summary>
public enum DebugCommandAudience {
    /// <summary>Testing, cheats, and developer tools. Players do not use these.</summary>
    Developer = 0,
    /// <summary>Ships with the game. Players can use these.</summary>
    Player = 1
}

public static class DebugCommandLanes {
    public const string Player = "PLAYER";
    public const string Developer = "DEVELOPER";
    public const string PlayerBlurb = "Ships with the game. Players can use these.";
    public const string DeveloperBlurb = "Testing and developer only. Players do not use these.";
}
