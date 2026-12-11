using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace ServerTestFramework.LiveService
{

/// <summary>
/// Interface used by FDTransaction to send traffic to LIVE services.
/// </summary>
public interface ITcpClient
{
    /// <summary>Get the underlying socket for the client.</summary>
    ISocket Client { get; }

    /// <summary>Indicates exclusive address use.</summary>
    bool ExclusiveAddressUse { set; }

    /// <summary>The receive timeout of the client.</summary>
    int ReceiveTimeout { set; }

    /// <summary>The send timeout of the client.</summary>
    int SendTimeout { set; }

    /// <summary>Size of the receive buffer.</summary>
    int ReceiveBufferSize { get; }

    /// <summary>Connects to the given remote endpoint.</summary>
    void Connect (IPEndPoint endpoint);

    /// <summary>Gets the NetworkStream associated with the client.</summary>
    Stream GetStream ();

    /// <summary>Closes the client.</summary>
    void Close ();
}

/// <summary>
/// Interface used by FDTransaction to access the underlying socket for an ITcpClient.
/// </summary>
public interface ISocket
{
    /// <summary>The local endpoint of the socket.</summary>
    EndPoint LocalEndPoint { get; }

    /// <summary>Shuts down the socket with the given parameter.</summary>
    void Shutdown (SocketShutdown how);

    /// <summary>Receive from the socket.</summary>
    int Receive (byte[] buffer);

    /// <summary>Closes the socket.</summary>
    void Close ();
}

/// <summary>
/// Converts a Socket to an ISocket.
/// </summary>
public class SocketToISocket : ISocket
{
    protected Socket _socket;

    public SocketToISocket (Socket socket)
    {
        _socket = socket;
    }

    #region ISocket Members

    public EndPoint LocalEndPoint
    {
        get { return _socket.LocalEndPoint; }
    }

    public void Shutdown (SocketShutdown how)
    {
        _socket.Shutdown(how);
    }

    public int Receive (byte[] buffer)
    {
        return _socket.Receive(buffer);
    }

    public void Close ()
    {
        _socket.Close();
    }

    #endregion
}

}
