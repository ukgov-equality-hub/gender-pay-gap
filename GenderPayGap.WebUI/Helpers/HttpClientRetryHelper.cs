using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace GenderPayGap.WebUI.Helpers
{
    public static class HttpClientRetryHelper
    {

        /// <summary>
        ///     Retries transient HTTP errors (network failures, timeouts, 408, 429 and 5xx responses)
        ///     with an exponential backoff of 2, 4, 8, 16... seconds, plus up to 1 second of random jitter
        /// </summary>
        public static void AddRetryWithExponentialBackoff(ResiliencePipelineBuilder<HttpResponseMessage> builder, int maxRetryAttempts)
        {
            builder.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = maxRetryAttempts,
                DelayGenerator = args =>
                {
                    // args.AttemptNumber is 0 for the first retry
                    TimeSpan backoff = TimeSpan.FromSeconds(Math.Pow(2, args.AttemptNumber + 1));
                    TimeSpan jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(1, 1000));
                    return ValueTask.FromResult<TimeSpan?>(backoff + jitter);
                }
            });
        }

    }
}
