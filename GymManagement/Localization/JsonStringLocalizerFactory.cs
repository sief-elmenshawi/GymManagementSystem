using Microsoft.Extensions.Localization;

namespace GymManagement.Localization;

public sealed class JsonStringLocalizerFactory : IStringLocalizerFactory
{
    private readonly LocalizationCatalog _catalog;

    public JsonStringLocalizerFactory(LocalizationCatalog catalog)
    {
        _catalog = catalog;
    }

    public IStringLocalizer Create(Type resourceSource) => new JsonStringLocalizer(_catalog);

    public IStringLocalizer Create(string baseName, string location) => new JsonStringLocalizer(_catalog);
}

/// <summary>Marker type used by views and controllers.</summary>
public sealed class SharedResource;
