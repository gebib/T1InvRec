namespace T1InvRec.Data.Debug;

public enum DebugLogKind {
    Input,
    Output,
    Error
}

public readonly record struct DebugLogLine(string Text, DebugLogKind Kind);
