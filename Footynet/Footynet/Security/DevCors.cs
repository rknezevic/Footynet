using System.Net;

namespace Footynet.Security;

// Development only: the Next.js dev server is also reachable by this computer's network address
// (e.g. http://192.168.1.20:3000, to try the site on a phone). Those origins are allowed besides the
// configured ones, so the browser doesn't block the API's answers there. Production keeps the exact list.
public static class DevCors
{
    public static bool IsLocalNetworkOrigin(string origin)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return false;
        if (uri.IsLoopback)
            return true;
        if (!IPAddress.TryParse(uri.Host, out var ip) || ip.GetAddressBytes() is not { Length: 4 } b)
            return false;

        // Private IPv4 ranges: 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16
        return b[0] == 10
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168);
    }
}
