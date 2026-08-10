using System.Text.Json.Serialization;

namespace RainShineStore.Ordering.Api.Infrastructure.Services
{
    /// <summary>
    /// Verifies Google reCAPTCHA v3 tokens server-side.
    /// Configure via "Captcha:SiteKey", "Captcha:SecretKey", "Captcha:MinScore", "Captcha:Enabled".
    /// </summary>
    public sealed class RecaptchaService(IHttpClientFactory factory, IConfiguration config, ILogger<RecaptchaService> logger)
    {
        private const string VerifyUrl = "https://www.google.com/recaptcha/api/siteverify";

        public bool IsEnabled => config.GetValue<bool>("Captcha:Enabled", true);

        public async Task<bool> VerifyAsync(string token, string expectedAction)
        {
            if (!IsEnabled) return true;

            if (string.IsNullOrWhiteSpace(token)) return false;

            var secret = config["Captcha:SecretKey"] ?? "";
            if (string.IsNullOrWhiteSpace(secret))
            {
                logger.LogWarning("Captcha:SecretKey is not configured; failing closed.");
                return false;
            }

            try
            {
                var client = factory.CreateClient("recaptcha");
                var resp = await client.PostAsync(VerifyUrl, new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("secret", secret),
                new KeyValuePair<string, string>("response", token)
                ]));

                if (!resp.IsSuccessStatusCode)
                {
                    logger.LogWarning("reCAPTCHA verify endpoint returned {StatusCode}", resp.StatusCode);
                    return false;
                }

                var result = await resp.Content.ReadFromJsonAsync<RecaptchaResponse>();
                if (result is null) return false;

                if (result.ErrorCodes?.Length > 0)
                    logger.LogWarning("reCAPTCHA error-codes: {Errors}", string.Join(", ", result.ErrorCodes));

                var minScore = config.GetValue<double>("Captcha:MinScore", 0.5);
                var passed = result.Success
                            && result.Score >= minScore
                            && string.Equals(result.Action, expectedAction, StringComparison.OrdinalIgnoreCase);

                logger.LogInformation(
                    "reCAPTCHA: action={Action} expected={Expected} score={Score:F2} passed={Passed}",
                    result.Action, expectedAction, result.Score, passed);

                return passed;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "reCAPTCHA verification threw; failing closed.");
                return false;
            }
        }

        private sealed record RecaptchaResponse(
            bool Success,
            double Score,
            string? Action,
            [property: JsonPropertyName("error-codes")] string[]? ErrorCodes);
    }
}
