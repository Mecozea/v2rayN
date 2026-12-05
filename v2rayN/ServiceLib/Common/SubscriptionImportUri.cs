namespace ServiceLib.Common;

public sealed record SubscriptionImportUri(string Url, string Name)
{
    public const int MaxLength = 16 * 1024;

    public static bool TryParse(string? value, out SubscriptionImportUri? request)
    {
        request = null;
        if (value is null || value.Length > MaxLength
            || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || !uri.Scheme.Equals("v2rayn", StringComparison.OrdinalIgnoreCase)
            || !uri.Host.Equals("install-sub", StringComparison.OrdinalIgnoreCase)
            || (uri.AbsolutePath != string.Empty && uri.AbsolutePath != "/")
            || uri.UserInfo.Length > 0 || uri.Port != -1 || uri.Fragment.Length > 0)
        {
            return false;
        }

        var query = Utils.ParseQueryString(uri.Query);
        var url = query["url"]?.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var subscription)
            || (subscription.Scheme != Uri.UriSchemeHttps && subscription.Scheme != Uri.UriSchemeHttp)
            || subscription.Host.Length == 0 || subscription.UserInfo.Length > 0
            || url!.Any(char.IsControl))
        {
            return false;
        }

        var name = query["name"]?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            name = subscription.Host;
        }
        if (name.Length > 128 || name.Any(char.IsControl))
        {
            return false;
        }

        request = new SubscriptionImportUri(url!, name);
        return true;
    }
}
