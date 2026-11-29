using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Controllers;

public sealed class LanguageController : Controller
{
    private static readonly string[] SupportedCultures = ["ar", "en"];

    [HttpGet]
    public IActionResult Set(string culture, string? returnUrl = null)
    {
        var selected = culture.Trim().ToLowerInvariant();
        if (!SupportedCultures.Contains(selected)) selected = "ar";

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(selected)),
            new CookieOptions
            {
                Path = "/",
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
            });

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
