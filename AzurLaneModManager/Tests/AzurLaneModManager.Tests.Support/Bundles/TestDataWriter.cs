using System.Text;

namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// Writes little-endian values, as a Unity file stores its metadata and objects.
/// </summary>
internal sealed class TestDataWriter
{
    private readonly MemoryStream _stream = new MemoryStream();

    internal int Length => (int)_stream.Length;

    internal byte[] ToArray() =>
        _stream.ToArray();

    internal void Byte(byte value) =>
        _stream.WriteByte(value);

    internal void Bytes(byte[] value) =>
        _stream.Write(value);

    internal void Int16(short value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void UInt16(ushort value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void Int32(int value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void UInt32(uint value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void Int64(long value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void Float(float value) =>
        Bytes(BitConverter.GetBytes(value));

    internal void CString(string value)
    {
        Bytes(Encoding.UTF8.GetBytes(value));
        Byte(0);
    }

    // A Unity string: its length, its bytes, aligned to 4.
    internal void UnityString(string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        Int32(bytes.Length);
        Bytes(bytes);
        Align(4);
    }

    internal void Align(int size)
    {
        while (_stream.Length % size != 0)
            Byte(0);
    }
}
