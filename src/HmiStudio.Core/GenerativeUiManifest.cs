using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HmiStudio.Core;

/// <summary>
/// Creates the bounded manifest for one validated host-side generation.
/// The manifest describes generated artifacts and provenance. It is not a
/// device package verifier and does not imply LVGL or board compatibility.
/// </summary>
public static class GenerativeUiManifest
{
    public const string Schema = "hmicraft.genui/1";
    public const string Generator = "hmicraft-host-genui/1";
    private const int MaximumProvenanceText = 256;

    public static GenerativeUiManifestDocument Create(
        GenerativeUiGenerationResult generation,
        string requestHash,
        string model,
        string provider)
    {
        ArgumentNullException.ThrowIfNull(generation);
        if (!generation.Succeeded || generation.Snapshot is null || generation.Files is null)
            throw new InvalidOperationException("A successful generation is required to create a manifest.");

        ValidateHash(requestHash, nameof(requestHash));
        ValidateText(model, nameof(model));
        ValidateText(provider, nameof(provider));

        var snapshot = generation.Snapshot;
        var files = generation.Files;
        var headerBytes = Encoding.UTF8.GetBytes(files.Header);
        var sourceBytes = Encoding.UTF8.GetBytes(files.Source);
        var combined = new byte[headerBytes.Length + 1 + sourceBytes.Length];
        headerBytes.CopyTo(combined, 0);
        combined[headerBytes.Length] = (byte)'\n';
        sourceBytes.CopyTo(combined, headerBytes.Length + 1);

        return new(
            Schema,
            Generator,
            snapshot.Profile.Id,
            new GenerativeUiDisplay(snapshot.Profile.Width, snapshot.Profile.Height, "RGB565"),
            requestHash,
            model,
            provider,
            Hash(snapshot),
            Hash(headerBytes),
            Hash(sourceBytes),
            Hash(combined));
    }

    public static string Serialize(GenerativeUiManifestDocument manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ValidateManifest(manifest);
        return JsonSerializer.Serialize(manifest, JsonOptions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static void ValidateManifest(GenerativeUiManifestDocument manifest)
    {
        if (manifest.Schema != Schema)
            throw new InvalidDataException($"Unsupported manifest schema '{manifest.Schema}'.");
        if (manifest.Generator != Generator)
            throw new InvalidDataException($"Unsupported manifest generator '{manifest.Generator}'.");
        if (!IsProfileId(manifest.ProfileId) || manifest.Display.Width is < 1 or > 16_384 || manifest.Display.Height is < 1 or > 16_384)
            throw new InvalidDataException("Manifest profile or display is invalid.");
        if (manifest.Display.ColorFormat != "RGB565")
            throw new InvalidDataException($"Unsupported manifest color format '{manifest.Display.ColorFormat}'.");
        try
        {
            ValidateHash(manifest.RequestHash, nameof(manifest.RequestHash));
            ValidateText(manifest.Model, nameof(manifest.Model));
            ValidateText(manifest.Provider, nameof(manifest.Provider));
            ValidateHash(manifest.SnapshotHash, nameof(manifest.SnapshotHash));
            ValidateHash(manifest.HeaderHash, nameof(manifest.HeaderHash));
            ValidateHash(manifest.SourceHash, nameof(manifest.SourceHash));
            ValidateHash(manifest.ArtifactHash, nameof(manifest.ArtifactHash));
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("Manifest provenance or artifact hash is invalid.", exception);
        }
    }

    private static void ValidateHash(string value, string name)
    {
        if (value is null || value.Length != 71 || !value.StartsWith("sha256:", StringComparison.Ordinal) ||
            value[7..].Any(character => !Uri.IsHexDigit(character)))
            throw new ArgumentException($"{name} must be a sha256: hash.", name);
    }

    private static void ValidateText(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumProvenanceText || value.Any(char.IsControl))
            throw new ArgumentException($"{name} must contain 1 to {MaximumProvenanceText} printable characters.", name);
    }

    private static bool IsProfileId(string? value) => value is { Length: > 0 and <= 64 } &&
        value.All(character => char.IsLetterOrDigit(character) || character is '_' or '-' or '/' or '.');

    private static string Hash(GenerativeUiSnapshot snapshot)
    {
        var project = JsonSerializer.SerializeToUtf8Bytes(snapshot.Project, ProjectJsonContext.Default.HmiProject);
        var nodes = JsonSerializer.SerializeToUtf8Bytes(snapshot.Nodes, JsonOptions);
        var combined = new byte[project.Length + 1 + nodes.Length];
        project.CopyTo(combined, 0);
        combined[project.Length] = (byte)'\n';
        nodes.CopyTo(combined, project.Length + 1);
        return Hash(combined);
    }

    private static string Hash(ReadOnlySpan<byte> bytes) => "sha256:" + Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

public sealed record GenerativeUiDisplay(int Width, int Height, string ColorFormat);

public sealed record GenerativeUiManifestDocument(
    string Schema,
    string Generator,
    string ProfileId,
    GenerativeUiDisplay Display,
    string RequestHash,
    string Model,
    string Provider,
    string SnapshotHash,
    string HeaderHash,
    string SourceHash,
    string ArtifactHash);
