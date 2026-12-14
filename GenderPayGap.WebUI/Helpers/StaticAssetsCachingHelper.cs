using System.Text.RegularExpressions;
using Microsoft.AspNetCore.StaticAssets;

namespace GenderPayGap.WebUI.Helpers
{
    public static class StaticAssetsCachingHelper
    {
        // The GOV.UK Frontend fonts, e.g. assets/fonts/bold-b542beb274-v2.woff2
        // GOV.UK Frontend puts a hash of the file's contents in the filename (e.g. "b542beb274"),
        // so if the font ever changes, it will have a different URL
        private static readonly Regex GovUkFrontendFontWithContentHashInFilename =
            new(@"^/?assets/fonts/[a-z]+-[0-9a-f]{10}-v[0-9]+\.woff2?$", RegexOptions.IgnoreCase);

        private const string CacheForOneYear = "public, max-age=31536000, immutable";

        // MapStaticAssets only gives long cache times to fingerprinted URLs (e.g. /assets/fonts/bold-b542beb274-v2.abc123xyz.woff2).
        // The fonts are referenced from our CSS by their plain URL (e.g. /assets/fonts/bold-b542beb274-v2.woff2),
        // so MapStaticAssets would send "Cache-Control: no-cache" for them.
        // Because the font filenames already contain a hash of their contents, it's safe to cache them for a year.
        public static void CacheGovUkFrontendFontsForOneYear(StaticAssetsEndpointConventionBuilder staticAssets)
        {
            staticAssets.Add(endpointBuilder =>
            {
                string route = (endpointBuilder as RouteEndpointBuilder)?.RoutePattern.RawText;
                if (route == null || !GovUkFrontendFontWithContentHashInFilename.IsMatch(route))
                {
                    return;
                }

                RequestDelegate serveStaticAsset = endpointBuilder.RequestDelegate;
                endpointBuilder.RequestDelegate = httpContext =>
                {
                    httpContext.Response.OnStarting(() =>
                    {
                        httpContext.Response.Headers.CacheControl = CacheForOneYear;
                        return Task.CompletedTask;
                    });
                    return serveStaticAsset(httpContext);
                };
            });
        }
    }
}
