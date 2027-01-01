namespace Steward.Api.Authentication;

internal static class ProductionIssuerValidator
{
    public static Uri Validate(string? issuer)
    {
        if (!Uri.TryCreate(
                issuer,
                UriKind.Absolute,
                out var issuerUri) ||
            issuerUri.Scheme != Uri.UriSchemeHttps ||
            issuerUri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(issuerUri.UserInfo) ||
            !string.IsNullOrEmpty(issuerUri.Query) ||
            !string.IsNullOrEmpty(issuerUri.Fragment))
        {
            throw new InvalidOperationException(
                "A valid HTTPS authentication issuer is required.");
        }

        return issuerUri;
    }
}
