namespace T1InvRec.App;

/*
 * File: src/App/VersionInfo.cs
 *
 * Static product and semantic-version metadata for the game build.
 * - Exposes SemanticVersion, ProductName, and StudioName constants.
 * - Referenced by UI, packaging, and multiplayer handshake (future).
 */

/// <summary>
///     Semantic version and build metadata for T1InvRec.
/// </summary>
public static class VersionInfo {
    public const string SemanticVersion = "0.0.0";
    public const string ProductName = "T1InvRec";
    public const string StudioName = "Studio";
}
