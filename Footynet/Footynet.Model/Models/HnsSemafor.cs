namespace Footynet.Models;

public static class HnsSemafor
{
    public const string Host = "semafor.hns.family";
    public const string HomeUrl = "https://semafor.hns.family/";
    public const int MaxUrlLength = 300;

    // A link to a page on the Croatian Football Federation's "Semafor" site (https only)
    public static bool IsProfileUrl(string? url) =>
        url is { Length: > 0 and <= MaxUrlLength }
        && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.IsNullOrEmpty(uri.UserInfo)
        && (uri.Host.Equals(Host, StringComparison.OrdinalIgnoreCase) || uri.Host.Equals("www." + Host, StringComparison.OrdinalIgnoreCase))
        && uri.AbsolutePath.Length > 1;
}
