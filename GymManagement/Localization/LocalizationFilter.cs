using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GymManagement.Localization;

/// <summary>
/// Translates controller-generated TempData notices and model-state errors at the
/// last safe point before a view renders. Business rules and TempData keys stay intact.
/// </summary>
public sealed class LocalizationFilter : IResultFilter
{
    private static readonly string[] NoticeKeys = ["SuccessMessage", "ErrorMessage"];
    private readonly LocalizationCatalog _catalog;

    public LocalizationFilter(LocalizationCatalog catalog)
    {
        _catalog = catalog;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var culture = CultureInfo.CurrentUICulture;
        if (!_catalog.IsArabic(culture)) return;

        var tempData = (context.Controller as Controller)?.TempData;
        if (tempData is not null)
        {
            foreach (var key in NoticeKeys)
            {
                if (tempData[key] is string message)
                {
                    tempData[key] = _catalog.GetString(message, culture);
                }
            }
        }

        // Model-state errors are translated when their rendered text is written,
        // because ModelError.ErrorMessage is read-only.
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
