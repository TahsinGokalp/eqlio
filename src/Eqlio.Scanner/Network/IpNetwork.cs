using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Eqlio.Scanner.Network;

/// <summary>An address range in CIDR notation; a bare address is a range of one.</summary>
public readonly record struct IpNetwork(IPAddress Prefix, int Length)
{
    public static IpNetwork Parse(string value) =>
        TryParse(value, out var network) ? network : throw new FormatException($"'{value}' is not a network.");

    public static bool TryParse(string value, [NotNullWhen(true)] out IpNetwork network)
    {
        network = default;

        var slash = value.IndexOf('/');
        var addressPart = slash < 0 ? value : value[..slash];
        if (!IPAddress.TryParse(addressPart, out var address) || addressPart.Contains('%'))
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        var bits = address.GetAddressBytes().Length * 8;
        var length = bits;
        if (slash >= 0 && (!int.TryParse(value[(slash + 1)..], out length) || length < 0 || length > bits))
        {
            return false;
        }

        network = new IpNetwork(address, length);
        return true;
    }

    public bool Contains(IPAddress address)
    {
        if (address.AddressFamily != Prefix.AddressFamily)
        {
            return false;
        }

        var candidate = address.GetAddressBytes();
        var prefix = Prefix.GetAddressBytes();

        var whole = Length / 8;
        for (var i = 0; i < whole; i++)
        {
            if (candidate[i] != prefix[i])
            {
                return false;
            }
        }

        var rest = Length % 8;
        if (rest == 0)
        {
            return true;
        }

        var mask = (byte)(0xFF << (8 - rest));
        return (candidate[whole] & mask) == (prefix[whole] & mask);
    }

    public override string ToString() => $"{Prefix}/{Length}";
}
