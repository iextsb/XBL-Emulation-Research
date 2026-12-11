using System;

namespace AATest
{

public partial class Reflector
{
    private static readonly byte[] Preamble = new byte[] { 0, 1, 2, 3 };

    public enum RequestParameters : byte
    {
        /// <summary>Reads the next byte b, sleeps for b * 100ms.</summary>
        ResponseWait = 0,
        ThrowUnhandledException,
        Exit,
        NoAAInfoLookup,
        ReturnError,
        NoResponse,
        ReflectHeaders,
        /// <summary>Reads the next ushort u, returns a body of size u * 1024.</summary>
        OutputBody,
        /// <summary>Reads the next byte b, sleeps for b * 1s.</summary>
        ResponseWaitLong,
        /// <summary>A quick response that has less information.</summary>
        Stress,
        ResponseXMLContentType,
        /// <summary>Reads the next byte b, sleeps for b * 1ms.</summary>
        ResponseWaitShort,
    }

    /// <summary>
    /// Creates a byte array that can be sent to the reflector.
    /// </summary>
    /// <param name="command">The reflector command.</param>
    /// <returns>A request body suitable for making the reflector execute the command.</returns>
    public static byte[] CreateReflectorRequestBody (RequestParameters command)
    {
        return CreateReflectorRequestBody(command, new byte[0]);
    }

    /// <summary>
    /// Creates a byte array that can be sent to the reflector.
    /// </summary>
    /// <param name="command">The reflector command.</param>
    /// <param name="param">The single byte parameter to the command.</param>
    /// <returns>A request body suitable for making the reflector execute the command.</returns>
    public static byte[] CreateReflectorRequestBody (RequestParameters command, byte param)
    {
        return CreateReflectorRequestBody(command, new byte[] { param });
    }

    /// <summary>
    /// Creates a byte array that can be sent to the reflector.
    /// </summary>
    /// <param name="command">The reflector command.</param>
    /// <param name="param">The two byte parameter to the command.</param>
    /// <returns>A request body suitable for making the reflector execute the command.</returns>
    public static byte[] CreateReflectorRequestBody (RequestParameters command, ushort param)
    {
        return CreateReflectorRequestBody(command, new byte[] { (byte) (param >> 8), (byte) (param & 0xFF) });
    }

    /// <summary>
    /// Creates a byte array that can be sent to the reflector.
    /// </summary>
    /// <param name="command">The reflector command.</param>
    /// <param name="extra">Bytes to write after the command.</param>
    /// <returns>A request body suitable for making the reflector execute the command.</returns>
    public static byte[] CreateReflectorRequestBody (RequestParameters command, byte[] extra)
    {
        byte[] ans = new byte[Preamble.Length + 1 + extra.Length];

        Buffer.BlockCopy(Preamble, 0, ans, 0, Preamble.Length);
        ans[Preamble.Length] = (byte) command;
        Buffer.BlockCopy(extra, 0, ans, Preamble.Length+1, extra.Length);

        return ans;
    }
}

}