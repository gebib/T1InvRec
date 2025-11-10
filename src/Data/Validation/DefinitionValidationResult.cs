using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Validation;

/// <summary>
///     Schema and reference integrity errors for a data pack.
/// </summary>
public sealed class DefinitionValidationResult {
    public List<string> Errors { get; } = [];

    public bool IsValid => Errors.Count == 0;

    public void Add(string error) {
        Errors.Add(error);
    }

    public void ThrowIfInvalid() {
        if (IsValid) {
            return;
        }

        throw new InvalidDataException("Data pack failed validation:" + Environment.NewLine + string.Join(Environment.NewLine, Errors));
    }
}
