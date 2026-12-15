namespace Aiursoft.AnduinOSHome.Configuration;

public class ProPreviewOptions
{
    public const string SectionName = "ProPreview";

    public bool Enabled { get; set; }

    public string ActivationCode { get; set; } = "11111-11111-11111-11111";

    public int DurationDays { get; set; } = 30;

    public string FeedbackUrl { get; set; } = "https://github.com/Anduin2017/AnduinOS/discussions";

    public bool IsValid()
    {
        if (!Enabled)
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(ActivationCode)
               && DurationDays is > 0 and <= 365
               && Uri.TryCreate(FeedbackUrl, UriKind.Absolute, out var feedbackUri)
               && (feedbackUri.Scheme == Uri.UriSchemeHttps || feedbackUri.Scheme == Uri.UriSchemeHttp);
    }
}
