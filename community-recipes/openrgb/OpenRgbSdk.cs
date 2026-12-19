using System.Net.Sockets;
using System.Text;

namespace RgbPanel;

internal sealed record Device(int Index, string Name, string Location, string Serial, ushort LedCount, string[] Modes);

// OpenRGB SDK protocol v1. A local connection is used only while reading or sending frames.
internal sealed class OpenRgbSdk : IDisposable
{
    private readonly TcpClient client = new();
    private readonly NetworkStream stream;

    public OpenRgbSdk(int port)
    {
        client.Connect("127.0.0.1", port);
        stream = client.GetStream();
        stream.ReadTimeout = stream.WriteTimeout = 4000;
        Send(0, 40, BitConverter.GetBytes(1));
        if (BitConverter.ToInt32(Receive(40)) < 1) throw new InvalidDataException("OpenRGB protocol unsupported.");
        Send(0, 50, Encoding.UTF8.GetBytes("RGB panel recipe\0"));
    }

    public Device[] List()
    {
        Send(0, 0, []);
        int count = BitConverter.ToInt32(Receive(0));
        if (count is < 0 or > 256) throw new InvalidDataException("Invalid device count.");
        var devices = new List<Device>();
        for (int index = 0; index < count; index++)
        {
            Send(index, 1, BitConverter.GetBytes(1));
            using var reader = new BinaryReader(new MemoryStream(Receive(1)));
            reader.ReadUInt32();
            reader.ReadInt32();
            string name = ReadText(reader);
            ReadText(reader); // vendor
            ReadText(reader); // description
            ReadText(reader); // version
            string serial = ReadText(reader);
            string location = ReadText(reader);
            ushort modeCount = reader.ReadUInt16();
            reader.ReadInt32();
            var modes = new string[modeCount];
            for (int mode = 0; mode < modeCount; mode++)
            {
                modes[mode] = ReadText(reader);
                reader.BaseStream.Position += 36;
                ushort colors = reader.ReadUInt16();
                reader.BaseStream.Position += 4 * colors;
            }
            ushort zones = reader.ReadUInt16();
            for (int zone = 0; zone < zones; zone++)
            {
                ReadText(reader);
                reader.BaseStream.Position += 16;
                ushort matrixBytes = reader.ReadUInt16();
                reader.BaseStream.Position += matrixBytes;
            }
            ushort leds = reader.ReadUInt16();
            devices.Add(new Device(index, name, location, serial, leds, modes));
        }
        return [.. devices];
    }

    public void Rainbow(Device device, double phase)
    {
        if (stream.DataAvailable) throw new IOException("OpenRGB device list changed; effect stopped. Toggle off and on to resolve again.");
        Send(device.Index, 1050, RainbowFrame(device.LedCount, phase));
    }

    internal static byte[] RainbowFrame(ushort count, double phase)
    {
        var buffer = new byte[6 + 4 * count];
        BitConverter.GetBytes(buffer.Length).CopyTo(buffer, 0);
        BitConverter.GetBytes(count).CopyTo(buffer, 4);
        for (int led = 0; led < count; led++)
        {
            double hue = (phase + (double)led / count) % 1 * 6;
            int offset = 6 + led * 4;
            for (int channel = 0; channel < 3; channel++)
            {
                double position = (hue + 6 - channel * 2) % 6;
                buffer[offset + channel] = (byte)(255 * Math.Clamp(Math.Abs(position - 3) - 1, 0, 1));
            }
        }
        return buffer;
    }

    private static string ReadText(BinaryReader reader) => Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadUInt16())).TrimEnd('\0');

    private void Send(int index, int id, byte[] payload)
    {
        var header = new byte[16];
        Encoding.ASCII.GetBytes("ORGB").CopyTo(header, 0);
        BitConverter.GetBytes(index).CopyTo(header, 4);
        BitConverter.GetBytes(id).CopyTo(header, 8);
        BitConverter.GetBytes(payload.Length).CopyTo(header, 12);
        stream.Write(header);
        stream.Write(payload);
    }

    private byte[] Receive(int expected)
    {
        var header = new byte[16];
        stream.ReadExactly(header);
        if (Encoding.ASCII.GetString(header, 0, 4) != "ORGB" || BitConverter.ToInt32(header, 8) != expected)
            throw new InvalidDataException("Unexpected OpenRGB packet.");
        int length = BitConverter.ToInt32(header, 12);
        if (length is < 0 or > 2097152) throw new InvalidDataException("Invalid OpenRGB packet size.");
        var payload = new byte[length];
        stream.ReadExactly(payload);
        return payload;
    }

    public void Dispose() => client.Dispose();
}

