namespace T1InvRec.Data.Debug;

/// <summary>
///     Whether this compile included the studio terminal and profiler <em>surfaces</em>
///     (overlay, <c>~</c>, <c>t1_profiler</c> window). Timing <see cref="RtsProfiler.Scope"/>
///     stays in every build; when tracking is off it is a bool check.
/// </summary>
/// <remarks>
///     MSBuild property <c>T1DevTools</c> (Debug default on, Release default off).
///     C# define <c>T1_DEVTOOLS</c>. Override: <c>-p:T1DevTools=true|false</c>.
/// </remarks>
public static class DevToolsBuild {
    public const bool Enabled =
#if T1_DEVTOOLS
        true;
#else
        false;
#endif
}
