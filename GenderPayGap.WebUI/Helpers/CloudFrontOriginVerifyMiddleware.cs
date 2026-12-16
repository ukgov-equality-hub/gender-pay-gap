using System.Security.Cryptography;
using System.Text;
using GenderPayGap.Core;

namespace GenderPayGap.WebUI.Helpers
{
    // CloudFront adds a secret "X-Origin-Verify" header to every request it sends to our Load Balancer (see terraform/cloudfront.tf)
    // This middleware rejects requests that don't have the header, so people can't bypass CloudFront
    // (e.g. by setting up their own CloudFront distribution that points at our Load Balancer)
    public class CloudFrontOriginVerifyMiddleware
    {
        public const string HeaderName = "X-Origin-Verify";

        private readonly RequestDelegate _next;
        private readonly byte[] _expectedSecretBytes;

        public CloudFrontOriginVerifyMiddleware(RequestDelegate next, string expectedSecret)
        {
            _next = next;
            _expectedSecretBytes = Encoding.UTF8.GetBytes(expectedSecret);
        }

        public async Task Invoke(HttpContext httpContext)
        {
            // The Load Balancer's health checks go straight to the EC2 instances (not via CloudFront), so they don't have the header
            if (httpContext.Request.Path.StartsWithSegments("/health-check"))
            {
                await _next.Invoke(httpContext);
                return;
            }

            if (!RequestHasCorrectSecret(httpContext))
            {
                httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await _next.Invoke(httpContext);
        }

        private bool RequestHasCorrectSecret(HttpContext httpContext)
        {
            if (!httpContext.Request.Headers.TryGetValue(HeaderName, out var headerValues) || headerValues.Count != 1)
            {
                return false;
            }

            // We use a constant-time comparison (rather than a normal string comparison) to prevent timing attacks
            // A normal string comparison stops at the first character that differs, so a guess with the first few characters right
            //   takes slightly longer to reject than one with none right. An attacker who can measure this could find the secret one
            //   character at a time, instead of having to guess the whole thing.
            // CryptographicOperations.FixedTimeEquals always checks every byte. It only accepts bytes, which is why we convert to UTF-8.
            // (It does return early if the lengths differ, but that's fine: the length of the secret isn't secret)
            byte[] actualSecretBytes = Encoding.UTF8.GetBytes(headerValues[0] ?? "");
            return CryptographicOperations.FixedTimeEquals(actualSecretBytes, _expectedSecretBytes);
        }

        public static bool IsEnabled()
        {
            // The secret is only set on the AWS environments (by Terraform), not when running locally
            return !string.IsNullOrWhiteSpace(Global.CloudFrontOriginVerifySecret);
        }
    }
}
