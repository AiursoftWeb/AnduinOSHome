using System.Globalization;

namespace Aiursoft.AnduinOSHome.Configuration;

public class ProPreviewOptions
{
    public const string SectionName = "ProPreview";

    public bool Enabled { get; set; }

    public string ActivationCode { get; set; } = "11111-11111-11111-11111";

    public int DurationDays { get; set; } = 30;

    public string? EndsOn { get; set; }

    public string FeedbackUrl { get; set; } = "https://github.com/Anduin2017/AnduinOS/discussions";

    public string BuyUrl { get; set; } = "https://licenses.anduinos.com/Buy";

    public DateOnly? ParsedEndsOn =>
        !string.IsNullOrWhiteSpace(EndsOn) &&
        DateOnly.TryParseExact(EndsOn.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    public static string? FormatEndsOn(DateOnly? endsOn, CultureInfo? culture = null)
    {
        if (endsOn is not { } date)
        {
            return null;
        }

        var ui = culture ?? CultureInfo.CurrentUICulture;
        var lang = ui.TwoLetterISOLanguageName.ToLowerInvariant();
        return lang switch
        {
            "zh" or "ja" => date.ToString("yyyy年M月d日", ui),
            "ko" => date.ToString("yyyy년 M월 d일", ui),
            "en" => date.ToString("MMM d, yyyy", ui),
            "pt" or "es" => date.ToString("d 'de' MMM 'de' yyyy", ui),
            _ => date.ToString("d MMM yyyy", ui)
        };
    }

    public bool IsValid()
    {
        var buyUrlValid = Uri.TryCreate(BuyUrl, UriKind.Absolute, out var buyUri)
                          && (buyUri.Scheme == Uri.UriSchemeHttps || buyUri.Scheme == Uri.UriSchemeHttp);
        if (!buyUrlValid)
        {
            return false;
        }

        if (!Enabled)
        {
            return true;
        }

        var endsOnValid = string.IsNullOrWhiteSpace(EndsOn) || ParsedEndsOn.HasValue;
        return endsOnValid
               && !string.IsNullOrWhiteSpace(ActivationCode)
               && DurationDays is > 0 and <= 365
               && Uri.TryCreate(FeedbackUrl, UriKind.Absolute, out var feedbackUri)
               && (feedbackUri.Scheme == Uri.UriSchemeHttps || feedbackUri.Scheme == Uri.UriSchemeHttp);
    }
}
