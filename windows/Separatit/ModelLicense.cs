using System.IO;
using System.Text;

namespace Separatit;

// The community model license is kept in one plain-text file per interface language.
// Chinese is the governing version; every other language is a courtesy translation.
internal static class ModelLicense
{
    internal const string Version = "1.0";
    internal const string GoverningLanguage = "zh-Hans";
    private static readonly Dictionary<string, string> cache = new(StringComparer.Ordinal);

    internal static string Text(string? language)
    {
        string code = string.IsNullOrEmpty(language) ? "en" : language;
        lock (cache)
        {
            if (cache.TryGetValue(code, out var cached)) return cached;
            var text = Load(code) ?? Load("en")
                ?? throw new InvalidOperationException("The embedded model license text is missing.");
            cache[code] = text;
            return text;
        }
    }

    private static string? Load(string code)
    {
        using var stream = typeof(ModelLicense).Assembly
            .GetManifestResourceStream("Separatit.Assets.License." + code + ".txt");
        if (stream is null) return null;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n").Replace('\r', '\n');
    }
}
