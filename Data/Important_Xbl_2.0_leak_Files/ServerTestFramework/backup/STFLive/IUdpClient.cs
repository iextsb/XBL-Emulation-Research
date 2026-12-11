using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace ServerTestFramework.LiveService
{

/// <summary>
/// Interface used by FDTransaction to send traffic to LIVE services.
/// </summary>
public interface IUdpClient
{
    /// <summary>
    /// Set the remote host that the client will communicate with.
    /// </summary>
    /// <param name="endpoint">The remote host that the client will communicate with.</param>
    void Connect (IPEndPoint endpoint);

    /// <summary>
    /// Sends data to the remote host.
    /// </summary>
    /// <param name="buffer">The data to send.</param>
    /// <param name="length">The length of the data to send.</param>
    /// <returns>The number of bytes sent to the remote host.</returns>
    int Send (byte[] buffer, int length);

    /// <summary>
    /// Receives a single datagram from the remote host.
    /// </summary>
    /// <param name="remote">The remote host that sent the datagram.</param>
    /// <returns>The bytes of the datagram.</returns>
    byte[] Receive (ref IPEndPoint remote);

    /// <summary>Closes the client.</summary>
    void Close ();

    /// <summary>The receive timeout of the client.</summary>
    int ReceiveTimeout { set; }

    /// <summary>The send timeout of the client.</summary>
    int SendTimeout { set; }

    /// <summary>The local IP endpoint of the client.</summary>
    IPEndPoint LocalIPEndPoint { get; }
}

}
