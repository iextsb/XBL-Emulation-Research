using System;
using System.Runtime.InteropServices;
using System.Net;

namespace STF.common.utilities2
{

[ComVisible(false)]
public static class ByteOrder
{
    public static Int16 Revert(Int16 value)
    {
        return (Int16)Revert((UInt16)value);
    }

    public static UInt16 Revert(UInt16 value)
    {
        return (UInt16)(
            (0x00FF & (value >> 8)) |
            (0xFF00 & (value << 8))
            );
    }

    public static Int32 Revert(Int32 value)
    {
        return (Int32)Revert((UInt32)value);
    }

    public static UInt32 Revert(UInt32 value)
    {
        return (
            (0x000000FF & (value >> 24)) |
            (0x0000FF00 & (value >> 8)) |
            (0x00FF0000 & (value << 8)) |
            (0xFF000000 & (value << 24))
            );
    }

    public static Int64 Revert(Int64 value)
    {
        return (Int64)Revert((UInt64)value);
    }

    public static UInt64 Revert(UInt64 value)
    {
        return (
            (0x00000000000000FF & (value >> 56)) |
            (0x000000000000FF00 & (value >> 40)) |
            (0x0000000000FF0000 & (value >> 24)) |
            (0x00000000FF000000 & (value >> 8)) |
            (0x000000FF00000000 & (value << 8)) |
            (0x0000FF0000000000 & (value << 24)) |
            (0x00FF000000000000 & (value << 40)) |
            (0xFF00000000000000 & (value << 56))
            );
    }

    public static float Revert(float value)
    {
        byte[] bytes = BitConverter.GetBytes(value);

        Array.Reverse(bytes);

        return BitConverter.ToSingle(bytes, 0);
    }

    public static double Revert(double value)
    {
        byte[] bytes = BitConverter.GetBytes(value);

        Array.Reverse(bytes);

        return BitConverter.ToDouble(bytes, 0);
    }

    public static Guid Revert(Guid value)
    {
        return new Guid(RevertGuidBytesInline(value.ToByteArray()));
    }

    public static byte[] RevertGuidBytesInline(byte[] bytes)
    {
        if (bytes == null)
        {
            return null;
        }

        if (bytes.Length != 16)
        {
            throw new ArgumentException("Cannot revert Guid byte array, length '" + bytes.Length + "' invalid, must be 16");
        }

        Array.Reverse(bytes, 0, 4);
        Array.Reverse(bytes, 4, 2);
        Array.Reverse(bytes, 6, 2);

        return bytes;
    }

    public static UInt32 IpStringToUInt32(string ip)
    {
        return IpAddressToUInt32(IPAddress.Parse(ip));
    }

    public static UInt32 IpAddressToUInt32(IPAddress ip)
    {
        byte[] addr = ip.GetAddressBytes();
        return 
            ((UInt32)addr[0]) + 
            ((UInt32)addr[1] << 8) + 
            ((UInt32)addr[2] << 16) + 
            ((UInt32)addr[3] << 24);
    }
}

}


