using System.Text;

namespace HmiStudio.Core;

/// <summary>
/// Applies a bounded set of host-side UI edits as one transaction.
/// A failed transaction returns the original source and no generation result.
/// </summary>
public static class GenerativeUiPatches
{
    private const int MaximumPropertiesPerPatch = 16;

    public static GenerativeUiPatchResult Apply(
        string source,
        IReadOnlyList<GenerativeUiPatch> patches,
        GenerativeUiProfile? profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(patches);

        var diagnostics = new List<GenerativeUiDiagnostic>();
        if (profile is null)
        {
            diagnostics.Add(new(0, "profile.required", "Profile is required."));
            return new(source, null, diagnostics);
        }
        if (patches.Count > profile.MaximumPatchOperations)
        {
            diagnostics.Add(new(0, "budget.patch-operations", $"A patch transaction may contain at most {profile.MaximumPatchOperations} operations."));
            return new(source, null, diagnostics);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var parsed = GenerativeUi.Parse(source, profile, cancellationToken);
        if (!parsed.Succeeded)
            return new(source, null, parsed.Diagnostics);

        var statements = parsed.Statements
            .Select(statement => new MutableStatement(statement.Kind, statement.Id, new Dictionary<string, string>(statement.Properties, StringComparer.Ordinal)))
            .ToList();
        for (var index = 0; index < patches.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ApplyOne(statements, patches[index], diagnostics);
            if (diagnostics.Count != 0)
                return new(source, null, diagnostics);
        }

        var candidateSource = Serialize(statements);
        var generation = GenerativeUi.Generate(candidateSource, profile, cancellationToken);
        if (!generation.Succeeded)
            return new(source, null, generation.Diagnostics);
        return new(candidateSource, generation, diagnostics);
    }

    private static void ApplyOne(
        List<MutableStatement> statements,
        GenerativeUiPatch patch,
        List<GenerativeUiDiagnostic> diagnostics)
    {
        if (!Enum.IsDefined(patch.Operation))
        {
            diagnostics.Add(new(0, "patch.operation", "Patch operation is unknown."));
            return;
        }
        if (!Enum.IsDefined(patch.Kind) || !IsIdentifier(patch.Id))
        {
            diagnostics.Add(new(0, "patch.target", "Patch kind and ID must identify a supported stable statement."));
            return;
        }

        var targetIndex = statements.FindIndex(statement => statement.Kind == patch.Kind && statement.Id == patch.Id);
        switch (patch.Operation)
        {
            case GenerativeUiPatchOperation.Create:
                if (targetIndex >= 0)
                {
                    diagnostics.Add(new(0, "patch.duplicate", $"Statement {patch.Kind} '{patch.Id}' already exists."));
                    return;
                }
                if (patch.Properties is null || patch.Properties.Count > MaximumPropertiesPerPatch)
                {
                    diagnostics.Add(new(0, "budget.patch-properties", $"A create patch may contain at most {MaximumPropertiesPerPatch} properties."));
                    return;
                }
                foreach (var property in patch.Properties)
                {
                    if (!IsIdentifier(property.Key) || string.IsNullOrEmpty(property.Value))
                    {
                        diagnostics.Add(new(0, "patch.shape", "Create patch properties require identifier keys and nonempty values."));
                        return;
                    }
                }
                if (patch.Property is not null || patch.Value is not null)
                {
                    diagnostics.Add(new(0, "patch.shape", "Create patches use properties and cannot use property/value."));
                    return;
                }
                statements.Add(new MutableStatement(patch.Kind, patch.Id, new Dictionary<string, string>(patch.Properties, StringComparer.Ordinal)));
                return;

            case GenerativeUiPatchOperation.Set:
                if (targetIndex < 0)
                {
                    diagnostics.Add(new(0, "patch.target", $"Statement {patch.Kind} '{patch.Id}' does not exist."));
                    return;
                }
                if (!IsIdentifier(patch.Property) || patch.Value is null || patch.Value.Length == 0)
                {
                    diagnostics.Add(new(0, "patch.shape", "Set patches require a property identifier and nonempty value."));
                    return;
                }
                if (patch.Properties is not null)
                {
                    diagnostics.Add(new(0, "patch.shape", "Set patches cannot use properties."));
                    return;
                }
                statements[targetIndex].Properties[patch.Property!] = patch.Value;
                return;

            case GenerativeUiPatchOperation.Remove:
                if (targetIndex < 0)
                {
                    diagnostics.Add(new(0, "patch.target", $"Statement {patch.Kind} '{patch.Id}' does not exist."));
                    return;
                }
                if (patch.Property is not null || patch.Value is not null || patch.Properties is not null)
                {
                    diagnostics.Add(new(0, "patch.shape", "Remove patches cannot use properties or values."));
                    return;
                }
                statements.RemoveAt(targetIndex);
                return;
        }
    }

    private static string Serialize(IReadOnlyList<MutableStatement> statements)
    {
        var output = new StringBuilder();
        foreach (var statement in statements)
        {
            output.Append(statement.Kind).Append(' ').Append(statement.Id);
            foreach (var property in statement.Properties.OrderBy(item => item.Key, StringComparer.Ordinal))
                output.Append(' ').Append(property.Key).Append('=').Append(SerializeValue(property.Value));
            output.AppendLine();
        }
        return output.ToString();
    }

    private static string SerializeValue(string value)
    {
        if (value.Length != 0 && value.All(character => char.IsLetterOrDigit(character) || character is '_' or '-' or '+' or '.' or '#' or '/' or '%'))
            return value;
        return "\"" + value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal) + "\"";
    }

    private static bool IsIdentifier(string? value) => value is { Length: > 0 and <= 64 } &&
        (char.IsLetter(value[0]) || value[0] == '_') && value.All(character => char.IsLetterOrDigit(character) || character == '_');

    private sealed class MutableStatement
    {
        public MutableStatement(GenerativeUiElementKind kind, string id, Dictionary<string, string> properties)
        {
            Kind = kind;
            Id = id;
            Properties = properties;
        }

        public GenerativeUiElementKind Kind { get; }
        public string Id { get; }
        public Dictionary<string, string> Properties { get; }
    }
}

public enum GenerativeUiPatchOperation
{
    Create,
    Set,
    Remove,
}

public sealed record GenerativeUiPatch(
    GenerativeUiPatchOperation Operation,
    GenerativeUiElementKind Kind,
    string Id,
    string? Property = null,
    string? Value = null,
    IReadOnlyDictionary<string, string>? Properties = null);

public sealed record GenerativeUiPatchResult(
    string Source,
    GenerativeUiGenerationResult? Generation,
    IReadOnlyList<GenerativeUiDiagnostic> Diagnostics)
{
    public bool Succeeded => Generation?.Succeeded == true && Diagnostics.Count == 0;
}
