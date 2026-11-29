using System.Globalization;
using Microsoft.Extensions.Localization;

namespace GymManagement.Localization;

/// <summary>
/// String localizer backed by <see cref="LocalizationCatalog"/>. Missing keys fall back
/// to the English source text instead of throwing.
/// </summary>
public sealed class JsonStringLocalizer : IStringLocalizer
{
    private readonly LocalizationCatalog _catalog;
    private readonly CultureInfo? _culture;

    public JsonStringLocalizer(LocalizationCatalog catalog, CultureInfo? culture = null)
    {
        _catalog = catalog;
        _culture = culture;
    }

    private CultureInfo CurrentCulture => _culture ?? CultureInfo.CurrentUICulture;

    public LocalizedString this[string name]
    {
        get
        {
            var value = _catalog.GetString(name, CurrentCulture);
            return new LocalizedString(name, value, !_catalog.HasTranslation(name, CurrentCulture));
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var format = this[name];
            var value = arguments.Length == 0 ? format.Value : string.Format(CurrentCulture, format.Value, arguments);
            return new LocalizedString(name, value, format.ResourceNotFound);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        _catalog.Keys.Select(key => this[key]);

    public IStringLocalizer WithCulture(IFormatProvider culture) =>
        new JsonStringLocalizer(_catalog, culture as CultureInfo ?? CultureInfo.GetCultureInfo(culture.ToString() ?? "en"));
}
