namespace T1InvRec.Data.Debug;

public enum DebugLogKind {
    Input,
    Output,
    Error,
    Banner,
    Group,
    Command
}

public readonly record struct DebugLogLine(string Text, DebugLogKind Kind);
