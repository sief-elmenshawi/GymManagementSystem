using System.Globalization;
using System.Text.Json;

namespace GymManagement.Localization;

/// <summary>
/// Single source of truth for Arabic UI copy. English source text is the key,
/// so every untranslated string still renders correctly.
/// </summary>
public sealed class LocalizationCatalog
{
    private const string ResourceName = "GymManagement.Localization.ar.json";

    private readonly IReadOnlyDictionary<string, string> _translations;

    public LocalizationCatalog()
    {
        using var stream = typeof(LocalizationCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Missing embedded localization resource '{ResourceName}'.");
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        _translations = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? throw new InvalidOperationException($"Could not parse '{ResourceName}'.");
    }

    public int Count => _translations.Count;

    public IEnumerable<string> Keys => _translations.Keys;

    public bool IsArabic(CultureInfo? culture) =>
        culture is not null && culture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);

    public string GetString(string? name, CultureInfo? culture)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;
        if (IsArabic(culture) && _translations.TryGetValue(name, out var arabic) && !string.IsNullOrWhiteSpace(arabic))
        {
            return arabic;
        }

        return name;
    }

    public bool HasTranslation(string? name, CultureInfo? culture) =>
        !string.IsNullOrEmpty(name)
        && IsArabic(culture)
        && _translations.TryGetValue(name, out var value)
        && !string.IsNullOrWhiteSpace(value);
}
