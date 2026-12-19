using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace FrameHANS;

sealed record PingReading(string Value, string Status);

static class GooglePing
{

    public static async Task<PingReading> MeasureAsync(string address)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(address, 1500).ConfigureAwait(false);
            return reply.Status switch
            {
                IPStatus.Success => new(reply.RoundtripTime + " ms", "Merespons"),
                IPStatus.TimedOut => new("—", "Timeout"),
                _ => new("—", "Tidak ada balasan")
            };
        }
        catch (PingException)
        {
            return new("—", "Ping gagal");
        }
    }
}
