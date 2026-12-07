using System.Diagnostics;
using System.Text.Json.Nodes;
using HmiStudio.Core;

var testRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), $"hmistudio-core-tests-{Guid.NewGuid():N}"));
Directory.CreateDirectory(testRoot);
var clock = Stopwatch.StartNew();
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
var tests = new (string Name, Func<Task> Run)[]
{
    ("demo validates and JSON round-trip preserves the document", RoundTrip),
    ("undo snapshots deeply isolate mutable project objects", CloneIsolation),
    ("unknown format version and JSON members fail closed", FutureVersion),
    ("duplicate screen/widget IDs and tag names are rejected", Duplicates),
    ("widget geometry, colors and finite tag values are validated", InvalidGeometry),
    ("widget bindings require the correct tag type", Bindings),
    ("simulation is isolated and resets to its own initial snapshot", SimulationIsolation),
    ("simulation rejects invalid writes and unknown tags", SimulationErrors),
    ("invalid and cancelled saves preserve existing bytes", FailedSave),
    ("failed replacement preserves target and removes owned temporary file", FailedReplacement),
    ("null or oversized documents fail closed", InvalidDocument),
    ("generative UI parses bounded statements and emits deterministic LVGL C", GenerativeUiGeneration),
    ("generative UI rejects unknown components and unsafe code", GenerativeUiRejections),
    ("generative UI cancellation prevents a partial snapshot", GenerativeUiCancellation),
    ("generative UI assigns components to explicit screens", GenerativeUiScreens),
    ("generative UI manifest hashes validated artifacts deterministically", GenerativeUiManifestContract),
    ("generative UI patches apply atomically within a bounded transaction", GenerativeUiPatchContract)
};
var failures = 0;
try
{
    foreach (var test in tests)
    {
        deadline.Token.ThrowIfCancellationRequested();
        try
        {
            await test.Run().WaitAsync(TimeSpan.FromSeconds(15), deadline.Token);
            Console.WriteLine($"PASS {test.Name}");
        }
        catch (Exception exception)
        {
            failures++;
            Console.Error.WriteLine($"FAIL {test.Name}: {exception}");
        }
    }
    Console.WriteLine($"{tests.Length - failures}/{tests.Length} contracts passed in {clock.Elapsed.TotalSeconds:F2}s.");
    if (failures == 0 && args is ["--write-demo", var demoPath])
    {
        await ProjectStore.SaveAsync(DemoProject.Create(), demoPath, deadline.Token);
        Console.WriteLine($"Independent demo written: {Path.GetFullPath(demoPath)}");
    }
    return failures == 0 ? 0 : 1;
}
finally
{
    var actual = Path.GetFullPath(testRoot);
    if (actual == testRoot && Path.GetFileName(actual).StartsWith("hmistudio-core-tests-", StringComparison.Ordinal))
        Directory.Delete(actual, recursive: true);
    Console.WriteLine($"Owned test directory removed: {!Directory.Exists(testRoot)}");
}

async Task RoundTrip()
{
    var original = DemoProject.Create();
    Check(ProjectValidator.Validate(original).Count == 0, "Demo is invalid.");
    var first = Path.Combine(testRoot, "roundtrip-1.hmistudio.json");
    var second = Path.Combine(testRoot, "roundtrip-2.hmistudio.json");
    await ProjectStore.SaveAsync(original, first, deadline.Token);
    var loaded = await ProjectStore.LoadAsync(first, deadline.Token);
    await ProjectStore.SaveAsync(loaded, second, deadline.Token);
    var firstBytes = await File.ReadAllBytesAsync(first, deadline.Token);
    var secondBytes = await File.ReadAllBytesAsync(second, deadline.Token);
    Check(firstBytes.SequenceEqual(secondBytes), "Round-trip changed the document.");
    Check(!ReferenceEquals(original.Screens[0], loaded.Screens[0]), "Load reused source instances.");
}

Task CloneIsolation()
{
    var original = DemoProject.Create();
    var snapshot = ProjectStore.Clone(original);
    original.Name = "Changed";
    original.Tags[0].InitialValue = 1;
    original.Screens[0].Widgets[0].X = 30;
    Check(snapshot.Name == "Offline pump station", "Clone shared project state.");
    Check(snapshot.Tags[0].InitialValue == 0, "Clone shared tag instances.");
    Check(snapshot.Screens[0].Widgets[0].X == 24, "Clone shared widget instances.");
    Check(snapshot.Screens[0].Id == original.Screens[0].Id, "Clone changed stable identifiers.");
    return Task.CompletedTask;
}

async Task FutureVersion()
{
    var path = await SaveDemo("future");
    var node = JsonNode.Parse(await File.ReadAllTextAsync(path, deadline.Token))!;
    node["formatVersion"] = 2;
    await File.WriteAllTextAsync(path, node.ToJsonString(), deadline.Token);
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.LoadAsync(path, deadline.Token));
    node["formatVersion"] = 1;
    node["futureDeviceProtocol"] = "unknown";
    await File.WriteAllTextAsync(path, node.ToJsonString(), deadline.Token);
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.LoadAsync(path, deadline.Token));
}

Task Duplicates()
{
    var project = DemoProject.Create();
    project.Screens[0].Widgets[0].Id = project.Screens[0].Id;
    Check(HasError(project, "ID"), "Cross-kind duplicate IDs accepted.");
    project = DemoProject.Create();
    project.Screens.Add(project.Screens[0]);
    Check(HasError(project, "Duplicate screen name"), "Duplicate screen names accepted.");
    project = DemoProject.Create();
    project.Tags.Add(new() { Name = "pumprunning", Type = TagValueType.Boolean });
    Check(HasError(project, "Duplicate tag name"), "Case-variant duplicate tag accepted.");
    return Task.CompletedTask;
}

Task InvalidGeometry()
{
    var project = DemoProject.Create();
    project.Screens[0].Widgets[0].X = double.NaN;
    project.Screens[0].Widgets[1].Width = 5000;
    project.Screens[0].Widgets[2].Fill = "red";
    project.Tags[1].InitialValue = double.PositiveInfinity;
    Check(ProjectValidator.Validate(project).Count >= 4, "Invalid values were accepted.");
    project = DemoProject.Create();
    project.Screens[0].Widgets[0].Id = Guid.Empty;
    project.Screens[0].Widgets[0].Kind = (WidgetKind)999;
    project.Tags[0].InitialValue = 0.5;
    Check(ProjectValidator.Validate(project).Count >= 3, "Unknown kind/ID/Boolean accepted.");
    return Task.CompletedTask;
}

Task Bindings()
{
    var project = DemoProject.Create();
    var button = project.Screens[0].Widgets.Single(widget => widget.Kind == WidgetKind.Button);
    button.TagName = "TankLevel";
    Check(HasError(project, "requires a Boolean tag"), "Button accepted numeric binding.");
    button.TagName = "pumprunning";
    Check(HasError(project, "existing Boolean tag"), "Nonexistent case-variant binding accepted.");
    project = DemoProject.Create();
    project.Screens[0].Widgets[0].TagName = "PumpRunning";
    project.Screens[0].Widgets.Single(widget => widget.Kind == WidgetKind.NumericDisplay).TagName = "PumpRunning";
    Check(ProjectValidator.Validate(project).Count == 2, "Unsupported binding accepted.");
    return Task.CompletedTask;
}

Task SimulationIsolation()
{
    var project = DemoProject.Create();
    var first = new OfflineSimulator(project);
    var second = new OfflineSimulator(project);
    first.Toggle("PumpRunning");
    first.SetValue("TankLevel", 75);
    Check(first.GetValue("PumpRunning") == 1 && first.GetValue("TankLevel") == 75, "Runtime write failed.");
    Check(project.Tags[0].InitialValue == 0 && project.Tags[1].InitialValue == 64.5, "Runtime mutated project.");
    Check(second.GetValue("PumpRunning") == 0 && second.GetValue("TankLevel") == 64.5, "Runtime state leaked.");
    project.Tags[1].InitialValue = 23;
    first.Reset();
    Check(first.GetValue("PumpRunning") == 0 && first.GetValue("TankLevel") == 64.5, "Reset did not use captured initial values.");
    first.Toggle("PumpRunning");
    first.Toggle("PumpRunning");
    Check(first.GetValue("PumpRunning") == 0, "Boolean toggling failed.");
    return Task.CompletedTask;
}

Task SimulationErrors()
{
    var simulator = new OfflineSimulator(DemoProject.Create());
    Throws<InvalidOperationException>(() => simulator.Toggle("TankLevel"));
    Throws<ArgumentOutOfRangeException>(() => simulator.SetValue("PumpRunning", 2));
    Throws<ArgumentOutOfRangeException>(() => simulator.SetValue("TankLevel", double.NaN));
    Throws<KeyNotFoundException>(() => simulator.GetValue("Missing"));
    Check(simulator.GetValue("PumpRunning") == 0 && simulator.GetValue("TankLevel") == 64.5, "Failed operations changed values.");
    return Task.CompletedTask;
}

async Task FailedSave()
{
    var path = await SaveDemo("preserved");
    var original = await File.ReadAllBytesAsync(path, deadline.Token);
    var project = DemoProject.Create();
    project.FormatVersion = 99;
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.SaveAsync(project, path, deadline.Token));
    using var cancelled = new CancellationTokenSource();
    cancelled.Cancel();
    await ThrowsAsync<OperationCanceledException>(() => ProjectStore.SaveAsync(DemoProject.Create(), path, cancelled.Token));
    var current = await File.ReadAllBytesAsync(path, deadline.Token);
    Check(original.SequenceEqual(current), "Failed save changed existing bytes.");
}

async Task FailedReplacement()
{
    var destination = Path.Combine(testRoot, "existing-directory.hmistudio.json");
    Directory.CreateDirectory(destination);
    var marker = Path.Combine(destination, "keep.txt");
    await File.WriteAllTextAsync(marker, "keep", deadline.Token);
    var replacementFailed = false;
    try
    {
        await ProjectStore.SaveAsync(DemoProject.Create(), destination, deadline.Token);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        replacementFailed = true;
    }
    Check(replacementFailed, "Replacing an existing directory unexpectedly succeeded.");
    Check(await File.ReadAllTextAsync(marker, deadline.Token) == "keep", "Failed replacement changed destination.");
    Check(!Directory.EnumerateFiles(testRoot, "*.tmp").Any(), "Failed save left a temporary file.");
}

async Task InvalidDocument()
{
    var path = Path.Combine(testRoot, "null.hmistudio.json");
    await File.WriteAllTextAsync(path, "null", deadline.Token);
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.LoadAsync(path, deadline.Token));
    await File.WriteAllTextAsync(path, "{\"formatVersion\":1,\"name\":\"Bad\",\"screens\":[null],\"tags\":null}", deadline.Token);
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.LoadAsync(path, deadline.Token));
    await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
        stream.SetLength(ProjectStore.MaximumDocumentBytes + 1L);
    await ThrowsAsync<InvalidDataException>(() => ProjectStore.LoadAsync(path, deadline.Token));
}

Task GenerativeUiGeneration()
{
    const string source = """
        Screen main width=480 height=320 bg=#101927
        Tag running type=bool value=0
        Tag level type=number value=64.5
        Panel controls x=24 y=24 w=432 h=272 fill=#1C2A3C
        Label title x=44 y=40 w=300 h=28 text="PUMP STATION"
        Button start x=44 y=90 w=160 h=44 text="START" bind=running action=toggle fill=#246FDC
        Bar tank x=44 y=160 w=300 h=20 bind=level fill=#38D9A9
        Switch enabled x=44 y=210 w=60 h=32 bind=running action=toggle
        Image logo x=360 y=44 w=64 h=64 resource=logo_icon
        """;
    var profile = new GenerativeUiProfile("hmi-lvgl-c/1", 480, 320);
    var first = GenerativeUi.Generate(source, profile);
    var second = GenerativeUi.Generate(source, profile);
    Check(first.Succeeded, string.Join(Environment.NewLine, first.Diagnostics.Select(d => d.Message)));
    Check(second.Succeeded, "Second generation failed.");
    Check(first.Files!.Header == second.Files!.Header && first.Files.Source == second.Files.Source, "Generation was not deterministic.");
    Check(first.Snapshot!.Project.Screens.Count == 1 && first.Snapshot.Project.Screens[0].Widgets.Count == 6, "Unexpected generated widget count.");
    Check(first.Snapshot.Project.Tags.Count == 2, "Unexpected generated tag count.");
    Check(first.Files.Source.Contains("lv_obj_add_event_cb", StringComparison.Ordinal), "Generated event callback is missing.");
    Check(first.Files.Source.Contains("lv_label_set_text(ui->ui_title", StringComparison.Ordinal), "Generated label is missing.");
    return Task.CompletedTask;
}

Task GenerativeUiRejections()
{
    var profile = new GenerativeUiProfile("demo", 480, 320);
    var unknown = GenerativeUi.Parse("Screen main\nChart chart x=0 y=0 w=100 h=40", profile);
    Check(unknown.Diagnostics.Any(d => d.Code == "schema.component"), "Unknown component was accepted.");
    var unsafeCode = GenerativeUi.Parse("Screen main\nLabel title text=ok code=lv_obj_del(x)", profile);
    Check(unsafeCode.Diagnostics.Any(d => d.Code == "schema.property"), "Arbitrary code property was accepted.");
    var badBinding = GenerativeUi.Generate("Screen main\nTag count type=number value=4\nButton bad bind=count", profile);
    Check(!badBinding.Succeeded && badBinding.Diagnostics.Any(d => d.Code == "schema.binding"), "Invalid binding was accepted.");
    var fractionalGeometry = GenerativeUi.Generate("Screen main\nPanel panel x=1.5 y=0 w=100 h=40", profile);
    Check(!fractionalGeometry.Succeeded && fractionalGeometry.Diagnostics.Any(d => d.Code == "profile.geometry-integer"), "Fractional geometry was accepted for C output.");
    var invalidAction = GenerativeUi.Generate("Screen main\nButton title text=ok action=toggle", profile);
    Check(!invalidAction.Succeeded && invalidAction.Diagnostics.Any(d => d.Code == "schema.action"), "Action was accepted on a non-actionable component.");
    var childBeforeParent = GenerativeUi.Generate("Screen main\nLabel title parent=panel text=ok\nPanel panel", profile);
    Check(!childBeforeParent.Succeeded && childBeforeParent.Diagnostics.Any(d => d.Code == "schema.parent-order"), "Child-before-parent output was accepted.");
    var oversized = GenerativeUi.Parse(new string('x', GenerativeUi.MaximumSourceBytes + 1), profile);
    Check(oversized.Diagnostics.Any(d => d.Code == "budget.source-bytes"), "Oversized source was accepted.");
    var missingProfile = GenerativeUi.Parse("Screen main", null);
    Check(missingProfile.Diagnostics.Any(d => d.Code == "profile.required"), "Missing profile was accepted.");
    return Task.CompletedTask;
}

Task GenerativeUiCancellation()
{
    using var cancelled = new CancellationTokenSource();
    cancelled.Cancel();
    Throws<OperationCanceledException>(() => GenerativeUi.Parse("Screen main", new GenerativeUiProfile("demo", 480, 320), cancelled.Token));
    return Task.CompletedTask;
}

Task GenerativeUiScreens()
{
    const string source = """
        Screen main width=480 height=320
        Screen settings width=480 height=320
        Label title screen=main x=10 y=10 text="Main"
        Tag enabled type=bool value=0
        Button save screen=settings x=10 y=10 text="Save" bind=enabled
        """;
    var multiProfile = new GenerativeUiProfile("multi", 480, 320, MaximumScreens: 2);
    var result = GenerativeUi.BuildSnapshot(GenerativeUi.Parse(source, multiProfile), multiProfile);
    Check(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics.Select(d => d.Message)));
    Check(result.Snapshot!.Project.Screens.Count == 2, "Expected two generated screens.");
    Check(result.Snapshot.Project.Screens[0].Widgets.Count == 1 && result.Snapshot.Project.Screens[1].Widgets.Count == 1, "Components were assigned to the wrong screens.");
    Check(result.Snapshot.Project.Screens[0].Widgets[0].Text == "Main" && result.Snapshot.Project.Screens[1].Widgets[0].Text == "Save", "Screen component assignment changed the component content.");
    var multiScreenGeneration = GenerativeUi.Generate(source, new GenerativeUiProfile("multi", 480, 320, MaximumScreens: 2));
    Check(!multiScreenGeneration.Succeeded && multiScreenGeneration.Diagnostics.Any(d => d.Code == "generation.single-screen"), "Initial C generator accepted multiple screens.");

    var missingTarget = GenerativeUi.Generate("Screen main\nScreen settings\nLabel title text=Missing", new GenerativeUiProfile("multi", 480, 320, MaximumScreens: 2));
    Check(!missingTarget.Succeeded && missingTarget.Diagnostics.Any(d => d.Code == "schema.screen-required"), "Missing screen assignment was accepted.");
    var unknownTarget = GenerativeUi.Generate("Screen main\nLabel title screen=missing", new GenerativeUiProfile("single", 480, 320));
    Check(!unknownTarget.Succeeded && unknownTarget.Diagnostics.Any(d => d.Code == "schema.screen"), "Unknown screen assignment was accepted.");
    return Task.CompletedTask;
}

Task GenerativeUiManifestContract()
{
    const string source = "Screen main width=480 height=320\nLabel title text=Hello";
    var generation = GenerativeUi.Generate(source, new GenerativeUiProfile("hmi-lvgl-c/1", 480, 320));
    Check(generation.Succeeded, "Manifest fixture generation failed.");
    const string requestHash = "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    var first = GenerativeUiManifest.Create(generation, requestHash, "test-model", "local");
    var second = GenerativeUiManifest.Create(generation, requestHash, "test-model", "local");
    Check(first.Schema == "hmicraft.genui/1", "Manifest schema is incorrect.");
    Check(first.HeaderHash.Length == 71 && first.SourceHash.Length == 71 && first.ArtifactHash.Length == 71, "Manifest hashes are malformed.");
    Check(GenerativeUiManifest.Serialize(first) == GenerativeUiManifest.Serialize(second), "Manifest serialization is not deterministic.");
    var tampered = first with { Schema = "hmicraft.genui/2" };
    Throws<InvalidDataException>(() => GenerativeUiManifest.Serialize(tampered));
    Throws<InvalidDataException>(() => GenerativeUiManifest.Serialize(first with { Generator = "other/1" }));
    Throws<InvalidDataException>(() => GenerativeUiManifest.Serialize(first with { Display = new GenerativeUiDisplay(480, 320, "ARGB8888") }));
    Throws<InvalidDataException>(() => GenerativeUiManifest.Serialize(first with { ArtifactHash = "bad" }));
    Throws<ArgumentException>(() => GenerativeUiManifest.Create(generation, "bad", "test-model", "local"));
    return Task.CompletedTask;
}

Task GenerativeUiPatchContract()
{
    const string source = "Screen main width=480 height=320\nTag running type=bool value=0\nLabel title text=Hello\n";
    var profile = new GenerativeUiProfile("hmi-lvgl-c/1", 480, 320);
    var patches = new GenerativeUiPatch[]
    {
        new(GenerativeUiPatchOperation.Set, GenerativeUiElementKind.Label, "title", "text", "Updated screen"),
        new(GenerativeUiPatchOperation.Create, GenerativeUiElementKind.Button, "start", Properties: new Dictionary<string, string>
        {
            ["x"] = "20", ["y"] = "40", ["w"] = "120", ["h"] = "44", ["text"] = "START", ["bind"] = "running", ["action"] = "toggle"
        }),
    };
    var applied = GenerativeUiPatches.Apply(source, patches, profile);
    Check(applied.Succeeded, string.Join(Environment.NewLine, applied.Diagnostics.Select(d => d.Message)));
    Check(applied.Source.Contains("text=\"Updated screen\"", StringComparison.Ordinal), "Set patch was not serialized.");
    Check(applied.Source.Contains("Button start", StringComparison.Ordinal), "Create patch was not serialized.");
    Check(applied.Generation?.Snapshot?.Project.Screens[0].Widgets.Count == 2, "Patched generation did not contain both controls.");

    var rejected = GenerativeUiPatches.Apply(source, [new(GenerativeUiPatchOperation.Set, GenerativeUiElementKind.Label, "title", "code", "lv_obj_del(x)")], profile);
    Check(!rejected.Succeeded && rejected.Source == source && rejected.Generation is null, "Invalid patch changed the source atomically.");
    Check(rejected.Diagnostics.Any(d => d.Code == "schema.property"), "Invalid patch did not retain schema diagnostics.");

    var limited = new GenerativeUiProfile("hmi-lvgl-c/1", 480, 320, MaximumPatchOperations: 1);
    var overBudget = GenerativeUiPatches.Apply(source, patches, limited);
    Check(!overBudget.Succeeded && overBudget.Source == source && overBudget.Diagnostics.Any(d => d.Code == "budget.patch-operations"), "Patch operation budget was not enforced.");
    var invalidProfile = GenerativeUiPatches.Apply(source, [], new GenerativeUiProfile("hmi-lvgl-c/1", 480, 320, MaximumPatchOperations: 0));
    Check(!invalidProfile.Succeeded && invalidProfile.Diagnostics.Any(d => d.Code == "profile.budget"), "Invalid patch profile budget was accepted.");
    return Task.CompletedTask;
}

async Task<string> SaveDemo(string name)
{
    var path = Path.Combine(testRoot, $"{name}.hmistudio.json");
    await ProjectStore.SaveAsync(DemoProject.Create(), path, deadline.Token);
    return path;
}

static bool HasError(HmiProject project, string text) => ProjectValidator.Validate(project)
    .Any(error => error.Contains(text, StringComparison.Ordinal));

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}.");
}

static async Task ThrowsAsync<T>(Func<Task> action) where T : Exception
{
    try { await action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}.");
}
