using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Localization;

namespace GymManagement.Localization;

/// <summary>
/// Translates rendered HTML text for Arabic requests using the shared catalog.
/// Keeping the source English in the views means the existing English UI and test
/// suite stay untouched while Arabic requests get RTL, translated copy.
/// </summary>
public sealed class HtmlTranslationMiddleware
{
    private static readonly Regex AttributePattern = new(
        "(\\b(title|placeholder|alt|aria-label|content|value|data-val-[a-z]+)=\")([^\"]*)(\")",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly RequestDelegate _next;
    private readonly LocalizationCatalog _catalog;

    public HtmlTranslationMiddleware(RequestDelegate next, LocalizationCatalog catalog)
    {
        _next = next;
        _catalog = catalog;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var culture = context.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture;
        if (!_catalog.IsArabic(culture)
            || !HttpMethods.IsGet(context.Request.Method)
            || context.WebSockets.IsWebSocketRequest)
        {
            await _next(context);
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        buffer.Position = 0;

        var contentType = context.Response.ContentType;
        if (context.Response.StatusCode == StatusCodes.Status200OK
            && contentType is not null
            && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var html = await reader.ReadToEndAsync();
            var translated = Translate(html, culture!);
            var bytes = Encoding.UTF8.GetBytes(translated);
            context.Response.ContentLength = bytes.Length;
            await originalBody.WriteAsync(bytes);
            return;
        }

        await buffer.CopyToAsync(originalBody);
    }

    private string Translate(string html, CultureInfo culture)
    {
        var result = new StringBuilder(html.Length + 256);
        var index = 0;

        while (index < html.Length)
        {
            if (html[index] != '<')
            {
                var nextTag = html.IndexOf('<', index);
                if (nextTag < 0) nextTag = html.Length;
                result.Append(TranslateText(html[index..nextTag], culture));
                index = nextTag;
                continue;
            }

            if (html.AsSpan(index).StartsWith("<!--"))
            {
                var commentEnd = html.IndexOf("-->", index, StringComparison.Ordinal);
                if (commentEnd < 0)
                {
                    result.Append(html[index..]);
                    break;
                }

                result.Append(html[index..(commentEnd + 3)]);
                index = commentEnd + 3;
                continue;
            }

            var tagEnd = html.IndexOf('>', index);
            if (tagEnd < 0)
            {
                result.Append(html[index..]);
                break;
            }

            var tag = html[index..(tagEnd + 1)];
            if (tag.StartsWith("<script", StringComparison.OrdinalIgnoreCase)
                || tag.StartsWith("<style", StringComparison.OrdinalIgnoreCase))
            {
                var closing = tag.StartsWith("<script", StringComparison.OrdinalIgnoreCase)
                    ? "</script>"
                    : "</style>";
                var blockEnd = html.IndexOf(closing, tagEnd, StringComparison.OrdinalIgnoreCase);
                if (blockEnd < 0)
                {
                    result.Append(tag);
                    index = tagEnd + 1;
                    continue;
                }

                result.Append(html[index..(blockEnd + closing.Length)]);
                index = blockEnd + closing.Length;
                continue;
            }

            result.Append(TranslateTag(tag, culture));
            index = tagEnd + 1;
        }

        return result.ToString();
    }

    private string TranslateTag(string tag, CultureInfo culture) => AttributePattern.Replace(tag, match =>
    {
        var value = match.Groups[3].Value;
        var decoded = Normalize(WebUtility.HtmlDecode(value));
        var translated = _catalog.GetString(decoded, culture);
        if (string.Equals(translated, decoded, StringComparison.Ordinal)) return match.Value;

        return match.Groups[1].Value + WebUtility.HtmlEncode(translated) + match.Groups[4].Value;
    });

    private static string Normalize(string value) =>
        Regex.Replace(value, "\\s+", " ").Trim();

    private string TranslateText(string text, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;

        var core = text.Trim();
        if (core.Length == 0) return text;

        var start = text.IndexOf(core, StringComparison.Ordinal);
        var leading = text[..start];
        var trailing = text[(start + core.Length)..];

        var decoded = Normalize(WebUtility.HtmlDecode(core));
        var translated = _catalog.GetString(decoded, culture);
        if (string.Equals(translated, decoded, StringComparison.Ordinal)) return text;

        return leading + WebUtility.HtmlEncode(translated) + trailing;
    }
}
