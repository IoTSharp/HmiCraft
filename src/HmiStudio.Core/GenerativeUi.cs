using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace HmiStudio.Core;

/// <summary>
/// Host-side, OpenUI-inspired input for a deterministic LVGL project.
/// The grammar is deliberately small. It is a transport for a constrained UI
/// tree, rather than a place to execute model-generated code.
/// </summary>
public static class GenerativeUi
{
    public const int MaximumSourceBytes = 64 * 1024;
    public const int MaximumSourceLines = 128;
    private const int MaximumTokensPerLine = 32;
    private const int MaximumPropertiesPerStatement = 16;
    private const int MaximumIdentifierLength = 64;
    private const int MaximumTextLength = 512;

    private static readonly Dictionary<string, GenerativeUiElementKind> ElementKinds = new(StringComparer.Ordinal)
    {
        ["Screen"] = GenerativeUiElementKind.Screen,
        ["Panel"] = GenerativeUiElementKind.Panel,
        ["Label"] = GenerativeUiElementKind.Label,
        ["Button"] = GenerativeUiElementKind.Button,
        ["Bar"] = GenerativeUiElementKind.Bar,
        ["Switch"] = GenerativeUiElementKind.Switch,
        ["Image"] = GenerativeUiElementKind.Image,
        ["Tag"] = GenerativeUiElementKind.Tag,
    };

    private static readonly Dictionary<GenerativeUiElementKind, HashSet<string>> AllowedProperties = new()
    {
        [GenerativeUiElementKind.Screen] = Set("width", "height", "bg"),
        [GenerativeUiElementKind.Tag] = Set("type", "value"),
        [GenerativeUiElementKind.Panel] = CommonProperties(),
        [GenerativeUiElementKind.Label] = CommonProperties("text"),
        [GenerativeUiElementKind.Button] = CommonProperties("text", "bind", "action"),
        [GenerativeUiElementKind.Bar] = CommonProperties("bind", "min", "max", "value"),
        [GenerativeUiElementKind.Switch] = CommonProperties("bind", "action"),
        [GenerativeUiElementKind.Image] = CommonProperties("resource"),
    };

    /// <summary>Parses bounded statements and returns all located diagnostics.</summary>
    public static GenerativeUiParseResult Parse(
        string? source,
        GenerativeUiProfile? profile,
        CancellationToken cancellationToken = default)
    {
        var diagnostics = new List<GenerativeUiDiagnostic>();
        var statements = new List<GenerativeUiStatement>();
        ValidateProfile(profile, diagnostics);
        if (source is null)
        {
            diagnostics.Add(new(0, "schema.required", "Source is required."));
            return new(statements, diagnostics);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (Encoding.UTF8.GetByteCount(source) > MaximumSourceBytes)
        {
            diagnostics.Add(new(0, "budget.source-bytes", $"Source exceeds {MaximumSourceBytes} UTF-8 bytes."));
            return new(statements, diagnostics);
        }

        var lines = source.Split('\n');
        if (lines.Length > MaximumSourceLines)
            diagnostics.Add(new(0, "budget.source-lines", $"Source exceeds {MaximumSourceLines} lines."));

        var lineLimit = Math.Min(lines.Length, MaximumSourceLines);
        for (var index = 0; index < lineLimit; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lineNumber = index + 1;
            var line = lines[index].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (!TryTokenize(line, lineNumber, diagnostics, out var tokens))
                continue;
            if (tokens.Count < 2)
            {
                diagnostics.Add(new(lineNumber, "schema.statement", "Each statement requires a kind and an ID."));
                continue;
            }
            if (!ElementKinds.TryGetValue(tokens[0], out var kind))
            {
                diagnostics.Add(new(lineNumber, "schema.component", $"Unknown component kind '{tokens[0]}'."));
                continue;
            }
            if (!IsIdentifier(tokens[1]))
            {
                diagnostics.Add(new(lineNumber, "schema.id", $"ID '{tokens[1]}' is not a C-safe stable identifier."));
                continue;
            }
            if (tokens.Count - 2 > MaximumPropertiesPerStatement)
            {
                diagnostics.Add(new(lineNumber, "budget.properties", $"A statement may contain at most {MaximumPropertiesPerStatement} properties."));
                continue;
            }

            var properties = new Dictionary<string, string>(StringComparer.Ordinal);
            var validProperties = true;
            for (var tokenIndex = 2; tokenIndex < tokens.Count; tokenIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var token = tokens[tokenIndex];
                var separator = token.IndexOf('=');
                if (separator <= 0 || separator == token.Length - 1)
                {
                    diagnostics.Add(new(lineNumber, "schema.property", $"Property '{token}' must use key=value syntax."));
                    validProperties = false;
                    continue;
                }
                var key = token[..separator];
                var value = token[(separator + 1)..];
                if (!AllowedProperties[kind].Contains(key))
                {
                    diagnostics.Add(new(lineNumber, "schema.property", $"Property '{key}' is not allowed for {tokens[0]}."));
                    validProperties = false;
                    continue;
                }
                if (!properties.TryAdd(key, value))
                {
                    diagnostics.Add(new(lineNumber, "schema.property-duplicate", $"Property '{key}' appears more than once."));
                    validProperties = false;
                }
            }
            if (validProperties)
                statements.Add(new(lineNumber, kind, tokens[1], properties));
        }

        if (profile is not null)
            ValidateStatementShape(statements, diagnostics, profile, cancellationToken);
        return new(statements, diagnostics);
    }

    /// <summary>Builds a detached project snapshot only when the complete input is valid.</summary>
    public static GenerativeUiBuildResult BuildSnapshot(
        GenerativeUiParseResult parsed,
        GenerativeUiProfile? profile,
        CancellationToken cancellationToken = default)
    {
        var diagnostics = new List<GenerativeUiDiagnostic>(parsed.Diagnostics);
        ValidateProfile(profile, diagnostics);
        if (profile is null)
            return new(null, diagnostics);
        if (diagnostics.Count != 0)
            return new(null, diagnostics);

        cancellationToken.ThrowIfCancellationRequested();
        var screens = parsed.Statements.Where(statement => statement.Kind == GenerativeUiElementKind.Screen).ToArray();
        var tags = parsed.Statements.Where(statement => statement.Kind == GenerativeUiElementKind.Tag).ToArray();
        if (screens.Length == 0)
            diagnostics.Add(new(0, "schema.screen-required", "At least one Screen statement is required."));
        if (screens.Length > profile.MaximumScreens)
            diagnostics.Add(new(0, "budget.screens", $"Profile allows at most {profile.MaximumScreens} screens."));
        if (tags.Length > profile.MaximumTags)
            diagnostics.Add(new(0, "budget.tags", $"Profile allows at most {profile.MaximumTags} tags."));
        if (diagnostics.Count != 0)
            return new(null, diagnostics);

        var screenIds = new HashSet<string>(StringComparer.Ordinal);
        var tagNames = new HashSet<string>(StringComparer.Ordinal);
        var screenMap = new Dictionary<string, HmiScreen>(StringComparer.Ordinal);
        var tagMap = new Dictionary<string, HmiTag>(StringComparer.Ordinal);
        var nodes = new List<GenerativeUiNode>();

        foreach (var statement in screens)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!screenIds.Add(statement.Id))
            {
                diagnostics.Add(new(statement.Line, "schema.duplicate-id", $"Duplicate Screen ID '{statement.Id}'."));
                continue;
            }
            var width = ReadInteger(statement, "width", profile.Width, diagnostics, minimum: 1, maximum: profile.Width);
            var height = ReadInteger(statement, "height", profile.Height, diagnostics, minimum: 1, maximum: profile.Height);
            var background = ReadColor(statement, "bg", profile.Background, diagnostics);
            if (width != profile.Width || height != profile.Height)
                diagnostics.Add(new(statement.Line, "profile.display", $"Screen '{statement.Id}' must match profile display {profile.Width}x{profile.Height}."));
            screenMap[statement.Id] = new HmiScreen
            {
                Id = StableGuid("screen:" + statement.Id),
                Name = statement.Id,
                Width = width,
                Height = height,
                Background = background,
            };
        }

        foreach (var statement in tags)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!tagNames.Add(statement.Id))
            {
                diagnostics.Add(new(statement.Line, "schema.duplicate-tag", $"Duplicate Tag ID '{statement.Id}'."));
                continue;
            }
            if (!statement.Properties.TryGetValue("type", out var typeText) || !TryReadTagType(typeText, out var type))
            {
                diagnostics.Add(new(statement.Line, "schema.tag-type", $"Tag '{statement.Id}' requires type=bool or type=number."));
                continue;
            }
            var value = ReadDouble(statement, "value", 0, diagnostics);
            if (type == TagValueType.Boolean && value is not (0 or 1))
                diagnostics.Add(new(statement.Line, "schema.tag-value", $"Boolean tag '{statement.Id}' must have value 0 or 1."));
            tagMap[statement.Id] = new HmiTag { Name = statement.Id, Type = type, InitialValue = value };
        }

        var screenNames = screenMap.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var screen in screenMap.Values)
            nodes.AddRange(BuildScreenNodes(parsed.Statements, screen, screenNames, tagMap, profile, diagnostics, cancellationToken));

        if (nodes.Count > profile.MaximumComponents)
            diagnostics.Add(new(0, "budget.components", $"Profile allows at most {profile.MaximumComponents} components."));
        if (diagnostics.Count != 0)
            return new(null, diagnostics);

        var project = new HmiProject
        {
            Name = "Generated UI",
            Screens = screenMap.Values.ToList(),
            Tags = tagMap.Values.ToList(),
        };
        var projectErrors = ProjectValidator.Validate(project);
        foreach (var error in projectErrors)
            diagnostics.Add(new(0, "profile.project", error));
        if (diagnostics.Count != 0)
            return new(null, diagnostics);

        var detached = ProjectStore.Clone(project);
        return new(new GenerativeUiSnapshot(profile, detached, nodes.ToArray()), diagnostics);
    }

    /// <summary>Generates deterministic LVGL C text from a validated snapshot.</summary>
    public static GenerativeUiGenerationResult Generate(
        GenerativeUiSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostics = new List<GenerativeUiDiagnostic>();
        ValidateProfile(snapshot.Profile, diagnostics);
        var profile = snapshot.Profile;
        if (profile is null || snapshot.Project is null || snapshot.Nodes is null)
            diagnostics.Add(new(0, "schema.snapshot", "Snapshot project and nodes are required."));
        else if (snapshot.Project.Screens.Count != 1)
            diagnostics.Add(new(0, "generation.single-screen", "The initial C generator accepts exactly one screen."));
        else if (snapshot.Nodes.Count > profile.MaximumComponents)
            diagnostics.Add(new(0, "budget.components", $"Snapshot contains more than {profile.MaximumComponents} components."));
        if (diagnostics.Count != 0)
            return new(snapshot, null, diagnostics);

        var header = new StringBuilder();
        var source = new StringBuilder();
        AppendHeader(header, snapshot, cancellationToken);
        AppendSource(source, snapshot, cancellationToken);
        if (Encoding.UTF8.GetByteCount(header.ToString()) + Encoding.UTF8.GetByteCount(source.ToString()) > profile!.MaximumOutputBytes)
            diagnostics.Add(new(0, "budget.output-bytes", $"Generated output exceeds {profile.MaximumOutputBytes} UTF-8 bytes."));
        if (diagnostics.Count != 0)
            return new(snapshot, null, diagnostics);
        return new(snapshot, new GeneratedUiFiles(header.ToString(), source.ToString()), diagnostics);
    }

    /// <summary>Runs parse, atomic snapshot conversion and source generation.</summary>
    public static GenerativeUiGenerationResult Generate(
        string? source,
        GenerativeUiProfile? profile,
        CancellationToken cancellationToken = default)
    {
        var parsed = Parse(source, profile, cancellationToken);
        var built = BuildSnapshot(parsed, profile, cancellationToken);
        if (!built.Succeeded)
            return new(null, null, built.Diagnostics);
        return Generate(built.Snapshot!, cancellationToken);
    }

    private static List<GenerativeUiNode> BuildScreenNodes(
        IReadOnlyList<GenerativeUiStatement> statements,
        HmiScreen screen,
        IReadOnlySet<string> screenNames,
        IReadOnlyDictionary<string, HmiTag> tags,
        GenerativeUiProfile profile,
        List<GenerativeUiDiagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var result = new List<GenerativeUiNode>();
        var sourceScreen = statements.First(statement => statement.Kind == GenerativeUiElementKind.Screen && statement.Id == screen.Name);
        var componentStatements = statements.Where(statement => statement.Kind is not GenerativeUiElementKind.Screen and not GenerativeUiElementKind.Tag).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var statement in componentStatements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetScreen = statement.Properties.GetValueOrDefault("screen");
            if (targetScreen is null && screenNames.Count > 1)
            {
                diagnostics.Add(new(statement.Line, "schema.screen-required", $"Component '{statement.Id}' must specify screen=<ScreenId> in a multi-screen project."));
                continue;
            }
            if (targetScreen is not null && !screenNames.Contains(targetScreen))
            {
                diagnostics.Add(new(statement.Line, "schema.screen", $"Component '{statement.Id}' references unknown screen '{targetScreen}'."));
                continue;
            }
            if (targetScreen is not null && !StringComparer.Ordinal.Equals(targetScreen, screen.Name))
                continue;
            if (!ids.Add(statement.Id))
            {
                diagnostics.Add(new(statement.Line, "schema.duplicate-id", $"Duplicate component ID '{statement.Id}'."));
                continue;
            }
            var bounds = ReadBounds(statement, profile, diagnostics);
            var text = ReadText(statement, diagnostics);
            var fill = ReadColor(statement, "fill", DefaultFill(statement.Kind), diagnostics);
            var foreground = ReadColor(statement, "fg", "#F0F4FA", diagnostics);
            var binding = statement.Properties.GetValueOrDefault("bind");
            if (binding is not null && (!tags.TryGetValue(binding, out var tag) || !BindingMatches(statement.Kind, tag.Type)))
                diagnostics.Add(new(statement.Line, "schema.binding", $"Binding '{binding}' is not valid for {statement.Kind}."));
            if (statement.Kind == GenerativeUiElementKind.Bar)
            {
                var minimum = ReadDouble(statement, "min", 0, diagnostics);
                var maximum = ReadDouble(statement, "max", 100, diagnostics);
                var value = ReadDouble(statement, "value", minimum, diagnostics);
                if (maximum <= minimum || value < minimum || value > maximum)
                    diagnostics.Add(new(statement.Line, "schema.range", $"Bar '{statement.Id}' requires min <= value <= max with min < max."));
            }
            var action = statement.Properties.GetValueOrDefault("action");
            if (action is not null && !IsSupportedAction(action, statement.Kind, binding, tags))
                diagnostics.Add(new(statement.Line, "schema.action", $"Action '{action}' is not allowed for {statement.Kind}."));
            if (statement.Kind == GenerativeUiElementKind.Image && !IsIdentifier(statement.Properties.GetValueOrDefault("resource") ?? string.Empty))
                diagnostics.Add(new(statement.Line, "schema.resource", "Image requires a C-safe resource identifier."));

            var parent = statement.Properties.GetValueOrDefault("parent");
            if (parent is not null && !IsIdentifier(parent))
                diagnostics.Add(new(statement.Line, "schema.parent", $"Parent '{parent}' is not a stable identifier."));
            result.Add(new(
                StableGuid($"widget:{screen.Name}:{statement.Id}"),
                screen.Name,
                statement.Id,
                statement.Kind,
                bounds.X,
                bounds.Y,
                bounds.Width,
                bounds.Height,
                text,
                fill,
                foreground,
                binding,
                action,
                statement.Properties.GetValueOrDefault("resource"),
                parent,
                sourceScreen.Line,
                statement.Line));
        }

        var nodeIds = result.Select(node => node.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var node in result)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (node.ParentName is not null && (!nodeIds.Contains(node.ParentName) || result.First(candidate => candidate.Name == node.ParentName).Kind != GenerativeUiElementKind.Panel))
                diagnostics.Add(new(node.SourceLine, "schema.parent", $"Parent '{node.ParentName}' must reference a Panel on the same screen."));
            if (node.ParentName is not null && nodeIds.Contains(node.ParentName))
            {
                var parent = result.First(candidate => candidate.Name == node.ParentName);
                if (parent.SourceLine > node.SourceLine)
                    diagnostics.Add(new(node.SourceLine, "schema.parent-order", $"Parent '{node.ParentName}' must be declared before '{node.Name}'."));
            }
            if (node.ParentName is not null && node.ParentName == node.Name)
                diagnostics.Add(new(node.SourceLine, "schema.parent", "A component cannot be its own parent."));
        }
        DetectCycles(result, diagnostics, cancellationToken);

        foreach (var node in result)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var widget = new HmiWidget
            {
                Id = node.Id,
                Kind = ToWidgetKind(node.Kind),
                X = node.X,
                Y = node.Y,
                Width = node.Width,
                Height = node.Height,
                Text = node.Text,
                Fill = node.Fill,
                Foreground = node.Foreground,
                TagName = node.Binding,
            };
            screen.Widgets.Add(widget);
        }
        return result;
    }

    private static void ValidateStatementShape(
        IReadOnlyList<GenerativeUiStatement> statements,
        List<GenerativeUiDiagnostic> diagnostics,
        GenerativeUiProfile profile,
        CancellationToken cancellationToken)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var hasScreen = false;
        foreach (var statement in statements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!ids.Add($"{statement.Kind}:{statement.Id}"))
                diagnostics.Add(new(statement.Line, "schema.duplicate-statement", $"Duplicate {statement.Kind} ID '{statement.Id}'."));
            if (statement.Kind == GenerativeUiElementKind.Screen)
                hasScreen = true;
        }
        if (!hasScreen)
            diagnostics.Add(new(0, "schema.screen-required", "At least one Screen statement is required."));
        if (statements.Count(statement => statement.Kind is not GenerativeUiElementKind.Screen and not GenerativeUiElementKind.Tag) > profile.MaximumComponents)
            diagnostics.Add(new(0, "budget.components", $"Profile allows at most {profile.MaximumComponents} components."));
    }

    private static void DetectCycles(IReadOnlyList<GenerativeUiNode> nodes, List<GenerativeUiDiagnostic> diagnostics, CancellationToken cancellationToken)
    {
        var parents = nodes.ToDictionary(node => node.Name, node => node.ParentName, StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var current = node.Name;
            for (var depth = 0; depth <= nodes.Count && current is not null; depth++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!seen.Add(current))
                {
                    diagnostics.Add(new(node.SourceLine, "schema.parent-cycle", $"Parent cycle includes '{current}'."));
                    break;
                }
                current = parents.GetValueOrDefault(current);
            }
        }
    }

    private static void AppendHeader(StringBuilder output, GenerativeUiSnapshot snapshot, CancellationToken cancellationToken)
    {
        output.AppendLine("#ifndef HMICRAFT_UI_GENERATED_H");
        output.AppendLine("#define HMICRAFT_UI_GENERATED_H");
        output.AppendLine();
        output.AppendLine("#include <lvgl.h>");
        output.AppendLine();
        output.AppendLine("typedef struct hmicraft_ui {");
        output.AppendLine("    lv_obj_t *screen;");
        foreach (var node in snapshot.Nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            output.Append("    lv_obj_t *").Append(CIdentifier(node.Name)).AppendLine(";");
        }
        output.AppendLine("} hmicraft_ui_t;");
        output.AppendLine();
        output.AppendLine("void hmicraft_ui_init(hmicraft_ui_t *ui);");
        output.AppendLine();
        output.AppendLine("#endif");
    }

    private static void AppendSource(StringBuilder output, GenerativeUiSnapshot snapshot, CancellationToken cancellationToken)
    {
        var screen = snapshot.Project.Screens.Single();
        output.AppendLine("#include \"ui_generated.h\"");
        output.AppendLine();
        foreach (var node in snapshot.Nodes.Where(node => node.Action is not null))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (node.Action == "toggle")
            {
                output.Append("static void ui_action_toggle_").Append(CIdentifier(node.Name)).AppendLine("(lv_event_t *event)");
                output.AppendLine("{");
                output.AppendLine("    lv_obj_t *target = lv_event_get_target(event);");
                output.AppendLine("    if (lv_obj_has_state(target, LV_STATE_CHECKED))");
                output.AppendLine("        lv_obj_clear_state(target, LV_STATE_CHECKED);");
                output.AppendLine("    else");
                output.AppendLine("        lv_obj_add_state(target, LV_STATE_CHECKED);");
                output.AppendLine("}");
                output.AppendLine();
            }
        }
        output.AppendLine("void hmicraft_ui_init(hmicraft_ui_t *ui)");
        output.AppendLine("{");
        output.AppendLine("    ui->screen = lv_obj_create(NULL);");
        output.AppendLine("    lv_obj_set_size(ui->screen, ");
        output.Append(snapshot.Profile.Width.ToString(CultureInfo.InvariantCulture)).Append(", ").Append(snapshot.Profile.Height.ToString(CultureInfo.InvariantCulture)).AppendLine(");");
        output.Append("    lv_obj_set_style_bg_color(ui->screen, lv_color_hex(").Append(ColorHex(screen.Background)).AppendLine("), LV_PART_MAIN);");
        foreach (var node in snapshot.Nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parent = node.ParentName is null ? "ui->screen" : "ui->" + CIdentifier(node.ParentName);
            var variable = "ui->" + CIdentifier(node.Name);
            var createCall = node.Kind switch
            {
                GenerativeUiElementKind.Panel => "lv_obj_create",
                GenerativeUiElementKind.Label => "lv_label_create",
                GenerativeUiElementKind.Button => "lv_button_create",
                GenerativeUiElementKind.Bar => "lv_bar_create",
                GenerativeUiElementKind.Switch => "lv_switch_create",
                GenerativeUiElementKind.Image => "lv_image_create",
                _ => "lv_obj_create",
            };
            output.Append("    ").Append(variable).Append(" = ").Append(createCall).Append('(').Append(parent).AppendLine(");");
            output.Append("    lv_obj_set_pos(").Append(variable).Append(", ").Append(FormatNumber(node.X)).Append(", ").Append(FormatNumber(node.Y)).AppendLine(");");
            output.Append("    lv_obj_set_size(").Append(variable).Append(", ").Append(FormatNumber(node.Width)).Append(", ").Append(FormatNumber(node.Height)).AppendLine(");");
            output.Append("    lv_obj_set_style_bg_color(").Append(variable).Append(", lv_color_hex(").Append(ColorHex(node.Fill)).AppendLine("), LV_PART_MAIN);");
            if (node.Kind == GenerativeUiElementKind.Label || node.Kind == GenerativeUiElementKind.Button)
            {
                output.Append("    lv_label_set_text(").Append(variable).Append(", \"").Append(CString(node.Text)).AppendLine("\");");
            }
            if (node.Kind == GenerativeUiElementKind.Image && node.Resource is not null)
                output.Append("    lv_image_set_src(").Append(variable).Append(", &").Append(CIdentifier(node.Resource)).AppendLine(");");
            if (node.Action == "toggle")
            {
                output.Append("    lv_obj_add_event_cb(").Append(variable).Append(", ui_action_toggle_").Append(CIdentifier(node.Name)).AppendLine(", LV_EVENT_CLICKED, NULL);");
            }
        }
        output.AppendLine("}");
    }

    private static (double X, double Y, double Width, double Height) ReadBounds(
        GenerativeUiStatement statement,
        GenerativeUiProfile profile,
        List<GenerativeUiDiagnostic> diagnostics)
    {
        var defaults = statement.Kind switch
        {
            GenerativeUiElementKind.Panel => (0d, 0d, 200d, 120d),
            GenerativeUiElementKind.Label => (0d, 0d, 120d, 28d),
            GenerativeUiElementKind.Button => (0d, 0d, 120d, 44d),
            GenerativeUiElementKind.Bar => (0d, 0d, 180d, 20d),
            GenerativeUiElementKind.Switch => (0d, 0d, 60d, 32d),
            GenerativeUiElementKind.Image => (0d, 0d, 64d, 64d),
            _ => (0d, 0d, 100d, 40d),
        };
        var x = ReadDouble(statement, "x", defaults.Item1, diagnostics);
        var y = ReadDouble(statement, "y", defaults.Item2, diagnostics);
        var width = ReadDouble(statement, "w", defaults.Item3, diagnostics);
        var height = ReadDouble(statement, "h", defaults.Item4, diagnostics);
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(width) || !double.IsFinite(height) || x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > profile.Width || y + height > profile.Height)
            diagnostics.Add(new(statement.Line, "profile.geometry", $"{statement.Kind} '{statement.Id}' must fit inside {profile.Width}x{profile.Height}."));
        if (x != Math.Truncate(x) || y != Math.Truncate(y) || width != Math.Truncate(width) || height != Math.Truncate(height))
            diagnostics.Add(new(statement.Line, "profile.geometry-integer", $"{statement.Kind} '{statement.Id}' geometry must use integer pixels."));
        return (x, y, width, height);
    }

    private static string ReadText(GenerativeUiStatement statement, List<GenerativeUiDiagnostic> diagnostics)
    {
        if (!statement.Properties.TryGetValue("text", out var text))
            return statement.Kind switch
            {
                GenerativeUiElementKind.Button => statement.Id,
                GenerativeUiElementKind.Label => statement.Id,
                _ => string.Empty,
            };
        if (text.Length > MaximumTextLength || text.Any(char.IsControl))
            diagnostics.Add(new(statement.Line, "budget.text", $"Text for '{statement.Id}' exceeds {MaximumTextLength} characters or contains controls."));
        return text;
    }

    private static int ReadInteger(GenerativeUiStatement statement, string key, int fallback, List<GenerativeUiDiagnostic> diagnostics, int minimum, int maximum)
    {
        if (!statement.Properties.TryGetValue(key, out var text))
            return fallback;
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < minimum || value > maximum)
        {
            diagnostics.Add(new(statement.Line, "schema.integer", $"Property '{key}' must be an integer between {minimum} and {maximum}."));
            return fallback;
        }
        return value;
    }

    private static double ReadDouble(GenerativeUiStatement statement, string key, double fallback, List<GenerativeUiDiagnostic> diagnostics)
    {
        if (!statement.Properties.TryGetValue(key, out var text))
            return fallback;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
        {
            diagnostics.Add(new(statement.Line, "schema.number", $"Property '{key}' must be a finite invariant-culture number."));
            return fallback;
        }
        return value;
    }

    private static string ReadColor(GenerativeUiStatement statement, string key, string fallback, List<GenerativeUiDiagnostic> diagnostics)
    {
        if (!statement.Properties.TryGetValue(key, out var value))
            return fallback;
        if (!IsColor(value))
        {
            diagnostics.Add(new(statement.Line, "schema.color", $"Property '{key}' must be #RRGGBB or #AARRGGBB."));
            return fallback;
        }
        return value;
    }

    private static bool TryReadTagType(string text, out TagValueType type)
    {
        if (text is "bool" or "boolean")
        {
            type = TagValueType.Boolean;
            return true;
        }
        if (text is "number" or "float")
        {
            type = TagValueType.Number;
            return true;
        }
        type = default;
        return false;
    }

    private static bool BindingMatches(GenerativeUiElementKind kind, TagValueType type) => kind switch
    {
        GenerativeUiElementKind.Button or GenerativeUiElementKind.Switch => type == TagValueType.Boolean,
        GenerativeUiElementKind.Bar => type == TagValueType.Number,
        _ => false,
    };

    private static bool IsSupportedAction(string action, GenerativeUiElementKind kind, string? binding, IReadOnlyDictionary<string, HmiTag> tags) =>
        action == "toggle" && (kind is GenerativeUiElementKind.Button or GenerativeUiElementKind.Switch) && binding is not null && tags.TryGetValue(binding, out var tag) && tag.Type == TagValueType.Boolean;

    private static WidgetKind ToWidgetKind(GenerativeUiElementKind kind) => kind switch
    {
        GenerativeUiElementKind.Panel => WidgetKind.Rectangle,
        GenerativeUiElementKind.Label => WidgetKind.Text,
        GenerativeUiElementKind.Button => WidgetKind.Button,
        GenerativeUiElementKind.Bar => WidgetKind.NumericDisplay,
        GenerativeUiElementKind.Switch => WidgetKind.Indicator,
        GenerativeUiElementKind.Image => WidgetKind.Rectangle,
        _ => WidgetKind.Rectangle,
    };

    private static string DefaultFill(GenerativeUiElementKind kind) => kind switch
    {
        GenerativeUiElementKind.Button => "#246FDC",
        GenerativeUiElementKind.Bar => "#38D9A9",
        GenerativeUiElementKind.Switch => "#25354A",
        GenerativeUiElementKind.Image => "#25354A",
        _ => "#25354A",
    };

    private static void ValidateProfile(GenerativeUiProfile? profile, List<GenerativeUiDiagnostic> diagnostics)
    {
        if (profile is null)
        {
            diagnostics.Add(new(0, "profile.required", "Profile is required."));
            return;
        }
        if (!IsProfileId(profile.Id) || profile.Width is < 1 or > 16_384 || profile.Height is < 1 or > 16_384 || !IsColor(profile.Background))
            diagnostics.Add(new(0, "profile.invalid", "Profile ID, display dimensions or background is invalid."));
        if (profile.MaximumScreens is < 1 or > 64 || profile.MaximumTags is < 0 or > 1024 || profile.MaximumComponents is < 1 or > 4096 || profile.MaximumOutputBytes < 1 || profile.MaximumPatchOperations is < 1 or > 4096)
            diagnostics.Add(new(0, "profile.budget", "Profile budgets are outside supported bounds."));
    }

    private static bool TryTokenize(string line, int lineNumber, List<GenerativeUiDiagnostic> diagnostics, out List<string> tokens)
    {
        tokens = [];
        var builder = new StringBuilder();
        var quoted = false;
        var escaping = false;
        var tokenStarted = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (escaping)
            {
                builder.Append(character switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '"' => '"',
                    '\\' => '\\',
                    _ => '\0',
                });
                if (character is not ('n' or 'r' or 't' or '"' or '\\'))
                {
                    diagnostics.Add(new(lineNumber, "schema.escape", "Only JSON-style string escapes are accepted."));
                    return false;
                }
                escaping = false;
                tokenStarted = true;
                continue;
            }
            if (character == '\\' && quoted)
            {
                escaping = true;
                continue;
            }
            if (character == '"')
            {
                quoted = !quoted;
                tokenStarted = true;
                continue;
            }
            if (char.IsWhiteSpace(character) && !quoted)
            {
                if (tokenStarted)
                {
                    tokens.Add(builder.ToString());
                    builder.Clear();
                    tokenStarted = false;
                    if (tokens.Count >= MaximumTokensPerLine)
                    {
                        diagnostics.Add(new(lineNumber, "budget.tokens", $"A line may contain at most {MaximumTokensPerLine} tokens."));
                        return false;
                    }
                }
                continue;
            }
            if (char.IsControl(character))
            {
                diagnostics.Add(new(lineNumber, "schema.control", "Control characters are not accepted in statements."));
                return false;
            }
            builder.Append(character);
            tokenStarted = true;
        }
        if (escaping || quoted)
        {
            diagnostics.Add(new(lineNumber, "schema.quote", "Quoted properties must be terminated."));
            return false;
        }
        if (tokenStarted)
            tokens.Add(builder.ToString());
        return tokens.Count > 0;
    }

    private static bool IsIdentifier(string? value) => value is { Length: > 0 and <= MaximumIdentifierLength } &&
        (char.IsLetter(value[0]) || value[0] == '_') && value.All(character => char.IsLetterOrDigit(character) || character == '_');

    private static bool IsProfileId(string? value) => value is { Length: > 0 and <= MaximumIdentifierLength } &&
        value.All(character => char.IsLetterOrDigit(character) || character is '_' or '-' or '/' or '.');

    private static bool IsColor(string? value) => value is { Length: 7 or 9 } && value[0] == '#' && value[1..].All(Uri.IsHexDigit);

    private static string ColorHex(string value) => value.Length == 9 ? value[3..] : value[1..];

    private static string CIdentifier(string value) => "ui_" + value;

    private static string CString(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    private static string FormatNumber(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static Guid StableGuid(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        Span<byte> bytes = stackalloc byte[16];
        hash.AsSpan(0, 16).CopyTo(bytes);
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes);
    }

    private static HashSet<string> CommonProperties(params string[] additional) => Set(["x", "y", "w", "h", "fill", "fg", "parent", "screen", "action", .. additional]);

    private static HashSet<string> Set(params string[] values) => new(values, StringComparer.Ordinal);
}

public enum GenerativeUiElementKind { Screen, Panel, Label, Button, Bar, Switch, Image, Tag }

public sealed record GenerativeUiProfile(
    string Id,
    int Width,
    int Height,
    string Background = "#101927",
    int MaximumScreens = 8,
    int MaximumTags = 64,
    int MaximumComponents = 128,
    int MaximumOutputBytes = 128 * 1024,
    int MaximumPatchOperations = 64);

public sealed record GenerativeUiStatement(
    int Line,
    GenerativeUiElementKind Kind,
    string Id,
    IReadOnlyDictionary<string, string> Properties);

public sealed record GenerativeUiDiagnostic(int Line, string Code, string Message);

public sealed record GenerativeUiParseResult(
    IReadOnlyList<GenerativeUiStatement> Statements,
    IReadOnlyList<GenerativeUiDiagnostic> Diagnostics)
{
    public bool Succeeded => Diagnostics.Count == 0;
}

public sealed record GenerativeUiBuildResult(
    GenerativeUiSnapshot? Snapshot,
    IReadOnlyList<GenerativeUiDiagnostic> Diagnostics)
{
    public bool Succeeded => Snapshot is not null && Diagnostics.Count == 0;
}

public sealed record GenerativeUiGenerationResult(
    GenerativeUiSnapshot? Snapshot,
    GeneratedUiFiles? Files,
    IReadOnlyList<GenerativeUiDiagnostic> Diagnostics)
{
    public bool Succeeded => Snapshot is not null && Files is not null && Diagnostics.Count == 0;
}

public sealed record GeneratedUiFiles(string Header, string Source);

public sealed record GenerativeUiSnapshot(
    GenerativeUiProfile Profile,
    HmiProject Project,
    IReadOnlyList<GenerativeUiNode> Nodes);

public sealed record GenerativeUiNode(
    Guid Id,
    string ScreenName,
    string Name,
    GenerativeUiElementKind Kind,
    double X,
    double Y,
    double Width,
    double Height,
    string Text,
    string Fill,
    string Foreground,
    string? Binding,
    string? Action,
    string? Resource,
    string? ParentName,
    int ScreenLine,
    int SourceLine);
