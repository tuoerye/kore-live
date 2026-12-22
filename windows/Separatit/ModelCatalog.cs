using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Separatit;

// One selectable separation model. The engine reports up to eight stem planes (16 channels) and
// the model's Tracks say how many it fills: seven is the multi-instrument model, two means
// instrument plus residual backing (dry minus the instrument); unused faders are hidden.
internal sealed record SeparationModel(string File, string Name, string[] Tracks, bool Residual, bool GpuOnly, string? Label = null, string? CpuFile = null)
{
    // Optional CPU companion weights (e.g. the 7-stem SCNet trained for the CPU engine).
    // Kept out of the model picker; the same 7stems entry uses it only when the CPU engine runs.
    internal bool HasCpuModel => !string.IsNullOrEmpty(CpuFile) && System.IO.File.Exists(Path.Combine(ModelCatalog.Folder, CpuFile!));

    // The first fader of a single-instrument model carries the instrument's own name; every other
    // fader names a localized layout slot.
    internal string TrackLabel(int index) =>
        index == 0 && Residual && !string.IsNullOrEmpty(Label) ? Label! : Tracks[index];
}

// The models this install can run. A small catalog next to the weights keeps the list editable:
// anything dropped in without an entry is picked up as a single-instrument model, so adding an
// instrument is one file copy.
internal static class ModelCatalog
{
    private sealed class Entry
    {
        public string File { get; set; } = "";
        public string Name { get; set; } = "";
        public string[] Tracks { get; set; } = [];
        public bool Residual { get; set; }
        public bool GpuOnly { get; set; }
        public string? Label { get; set; }
        public string? CpuFile { get; set; }
    }

    private sealed class Catalog
    {
        public string? Note { get; set; }
        public List<Entry> Models { get; set; } = [];
    }

    private const string Note =
        "Separation models this install can run. Tracks lists the faders the model fills " +
        "(vocals, bass, drums, other, electric_guitar, acoustic_guitar, piano for a seven-stem model; " +
        "instrument, backing for one instrument). " +
        "Residual means the last fader is the dry signal minus the instrument. " +
        "A .gguf file dropped in without an entry is added here as a single-instrument model.";

    private static readonly Dictionary<string, string> InstrumentNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["erhu"] = "二胡 Erhu", ["pipa"] = "琵琶 Pipa", ["guzheng"] = "古筝 Guzheng", ["guqin"] = "古琴 Guqin",
        ["dizi"] = "笛子 Dizi", ["xiao"] = "箫 Xiao", ["suona"] = "唢呐 Suona", ["hulusi"] = "葫芦丝 Hulusi",
        ["yangqin"] = "扬琴 Yangqin", ["shakuhachi"] = "尺八 Shakuhachi", ["matouqin"] = "马头琴 Morin Khuur",
        ["harp"] = "竖琴 Harp", ["piano"] = "钢琴 Piano", ["guitar"] = "吉他 Guitar", ["bass"] = "贝斯 Bass", ["drums"] = "鼓 Drums"
    };

    private static readonly SeparationModel Fallback = new("sprime7_350000_f16.gguf", "7stems",
        ["vocals", "bass", "drums", "other", "electric_guitar", "acoustic_guitar", "piano"], false, true);

    private static List<SeparationModel> models = [Fallback];
    private static SeparationModel? current;
    private static string saved = "";

    internal static string Folder => Path.Combine(AppContext.BaseDirectory, "models");
    private static string CatalogPath => Path.Combine(Folder, "models.json");

    internal static IReadOnlyList<SeparationModel> All => models;

    internal static SeparationModel Current
    {
        get => current ??= models.Count > 0 ? models[0] : Fallback;
        private set => current = value;
    }

    internal static void Select(string? file)
    {
        if (string.IsNullOrWhiteSpace(file)) return;
        if (models.FirstOrDefault(model => string.Equals(model.File, file, StringComparison.OrdinalIgnoreCase)) is { } found)
            Current = found;
    }

    // Read the catalog, keep only files that exist, and add every other weight file as an
    // instrument model. Written back so the names and layouts stay editable.
    internal static void Load()
    {
        var entries = new Dictionary<string, SeparationModel>(StringComparer.OrdinalIgnoreCase);
        var renamed = false;
        try
        {
            if (File.Exists(CatalogPath) &&
                JsonSerializer.Deserialize<Catalog>(File.ReadAllText(CatalogPath), Options) is { } catalog)
                foreach (var entry in catalog.Models)
                {
                    if (string.IsNullOrWhiteSpace(entry.File) || entry.Tracks is not { Length: > 0 and <= 8 }) { renamed = true; continue; }
                    if (!File.Exists(Path.Combine(Folder, entry.File))) continue;
                    string name = string.IsNullOrWhiteSpace(entry.Name) ? entry.File : entry.Name;
                    entries[entry.File] = new SeparationModel(entry.File, name, entry.Tracks, entry.Residual, entry.GpuOnly, entry.Label, entry.CpuFile);
                }
        }
        catch (IOException) { }
        catch (JsonException) { }

        try
        {
            // Companion CPU weights belong to another model entry; never list them as instruments.
            var companions = new HashSet<string>(
                entries.Values.Where(model => !string.IsNullOrEmpty(model.CpuFile)).Select(model => model.CpuFile!),
                StringComparer.OrdinalIgnoreCase);
            if (System.IO.Directory.Exists(Folder))
                foreach (var path in System.IO.Directory.EnumerateFiles(Folder, "*.gguf").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    string file = Path.GetFileName(path);
                    if (entries.ContainsKey(file) || companions.Contains(file)) continue;
                    entries[file] = Discover(file);
                    renamed = true;
                }
        }
        catch (IOException) { }

        models = [.. entries.Values.OrderBy(model => model.Name, StringComparer.OrdinalIgnoreCase)];
        if (models.Count == 0) models = [Fallback];
        if (current is null || !models.Contains(current)) current = models[0];
        Save();
    }

    private static SeparationModel Discover(string file)
    {
        string id = System.IO.Path.GetFileNameWithoutExtension(file).Split('_', '-', '.')[0];
        string name = InstrumentNames.TryGetValue(id, out var known) ? known : id;
        return new SeparationModel(file, name, ["instrument", "backing"], true, true, known);
    }

    private static void Save()
    {
        try
        {
            var catalog = new Catalog
            {
                Note = Note,
                Models = [.. models.Select(model => new Entry
                {
                    File = model.File, Name = model.Name, Tracks = model.Tracks,
                    Residual = model.Residual, GpuOnly = model.GpuOnly, Label = model.Label, CpuFile = model.CpuFile
                })]
            };
            string json = JsonSerializer.Serialize(catalog, Options);
            if (json == saved) return;
            System.IO.Directory.CreateDirectory(Folder);
            File.WriteAllText(CatalogPath, json);
            saved = json;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };
}
