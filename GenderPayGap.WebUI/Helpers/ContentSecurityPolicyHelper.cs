using System.Security.Cryptography;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace GenderPayGap.WebUI.Helpers
{
    public static class ContentSecurityPolicyHelper
    {
        private const string NonceHttpContextItemKey = "ContentSecurityPolicyNonce";

        // The hosts Google Analytics needs (see https://developers.google.com/tag-platform/security/guides/csp)
        private const string GoogleAnalyticsScriptHosts = "https://*.googletagmanager.com";
        private const string GoogleAnalyticsImageHosts = "https://*.google-analytics.com https://*.googletagmanager.com";
        private const string GoogleAnalyticsConnectHosts = "https://*.google-analytics.com https://*.analytics.google.com https://*.googletagmanager.com";

        // A random value, created once per request
        // Every <script> tag in our pages has this as its "nonce" attribute (see ScriptNonceTagHelper)
        // and the browser only runs scripts with the correct nonce
        public static string GetNonce(HttpContext httpContext)
        {
            if (httpContext.Items.TryGetValue(NonceHttpContextItemKey, out object existingNonce))
            {
                return (string) existingNonce;
            }

            string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            httpContext.Items[NonceHttpContextItemKey] = nonce;
            return nonce;
        }

        public static string GetContentSecurityPolicy(HttpContext httpContext)
        {
            string nonce = GetNonce(httpContext);

            List<string> directives =
            [
                "default-src 'self'",
                $"script-src 'self' 'nonce-{nonce}' {GoogleAnalyticsScriptHosts}",
                // Lots of our views (and GOV.UK Frontend) use inline style="..." attributes, so we have to allow inline styles
                "style-src 'self' 'unsafe-inline'",
                $"img-src 'self' data: {GoogleAnalyticsImageHosts}",
                $"connect-src 'self' {GoogleAnalyticsConnectHosts}",
                "font-src 'self'",
                "object-src 'none'",
                "base-uri 'self'",
                "form-action 'self'",
                "frame-ancestors 'none'",
            ];

            return string.Join("; ", directives);
        }
    }

    // Adds the Content Security Policy nonce to every <script> tag in our Razor views
    [HtmlTargetElement("script")]
    public class ScriptNonceTagHelper : TagHelper
    {
        private readonly IHttpContextAccessor httpContextAccessor;

        public ScriptNonceTagHelper(IHttpContextAccessor httpContextAccessor)
        {
            this.httpContextAccessor = httpContextAccessor;
        }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            HttpContext httpContext = httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                output.Attributes.SetAttribute("nonce", ContentSecurityPolicyHelper.GetNonce(httpContext));
            }
        }
    }
}
