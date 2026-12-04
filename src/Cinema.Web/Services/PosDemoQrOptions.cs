using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Cinema.Web.Services;

public sealed record PosDemoQrOptions(bool Enabled, int? LanPort, Uri? PublicUrl)
{
    public string? GetCheckoutOrigin()
    {
        if (PublicUrl is { IsLoopback: false } url && url.Host is not ("0.0.0.0" or "[::]"))
            return url.GetLeftPart(UriPartial.Authority);

        return LanPort is int port && FindLanAddress() is { } ip ? $"http://{ip}:{port}" : null;
    }

    private static string? FindLanAddress() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
            adapter.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet)
        .OrderByDescending(adapter => adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
        .Select(adapter => adapter.GetIPProperties())
        .Where(properties => properties.GatewayAddresses.Any(gateway =>
            gateway.Address.AddressFamily == AddressFamily.InterNetwork))
        .SelectMany(properties => properties.UnicastAddresses)
        .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
}
