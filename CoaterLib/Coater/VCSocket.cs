using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Net;
using System.Net.Sockets;

namespace CoaterLib
{
    /// <summary>
    /// Provides TCP/IP connections.
    /// </summary>
    /// <remarks>Has not been tested yet.</remarks>
    public class VCSocket
    {
        protected const int MAX_TRY_TIMES = 5;

        protected Socket Client;

        /// <summary>
        /// Initializes a new instance of the VCSocket class.
        /// </summary>
        public VCSocket()
        {
        }

        /// <summary>
        /// Whether the connection is established.
        /// </summary>
        /// <returns><b>true</b> if connected; otherwise, <b>false</b>.</returns>
        public bool IsConnected()
        {
            if (Client == null)
            {
                return false;
            }
            else
            {
                return Client.Connected;
            }
        }

        /// <summary>
        /// Connects to the client.
        /// </summary>
        /// <param name="client">The client name or IP address.</param>
        /// <param name="port">The port number.</param>
        public void Connect(string client, int port)
        {
            try
            {
                Disconnect();

                // Establish the remote endpoint for the socket.
                //IPHostEntry host = Dns.GetHostEntry(client);
                //IPAddress address = host.AddressList[0];
                IPAddress address = IPAddress.Parse(client);
                IPEndPoint endpoint = new IPEndPoint(address, port);

                // Create a TCP/IP socket.
                Client = new Socket(AddressFamily.InterNetwork,
                    SocketType.Stream, ProtocolType.Tcp);

                // Connect to the remote endpoint.
                Client.Connect(endpoint);
            }
            catch (Exception ex)
            {
                VCUtils.Log("VCSocket -> Connect(): " + ex.ToString(), DeviceType.VACCoater);
            }
        }

        /// <summary>
        /// Closes the connection.
        /// </summary>
        public void Disconnect()
        {
            if (!IsConnected())
            {
                return;
            }

            try
            {
                Client.Shutdown(SocketShutdown.Both);
                Client.Close();
                Client = null;
            }
            catch (Exception ex)
            {
                VCUtils.Log("VCSocket -> Disconnect(): " + ex.ToString(), DeviceType.VACCoater);
            }
        }

        /// <summary>
        /// Sends a message to the client.
        /// </summary>
        /// <param name="buffer">The buffer that contains the data to be sent.</param>
        /// <param name="offset">The offset position.</param>
        /// <param name="size">The number of bytes to send.</param>
        /// <returns>Total bytes sent to the client; -1 if not connected.</returns>
        public int Send(byte[] buffer, int offset, int size)
        {
            if (!IsConnected())
            {
                return -1;
            }

            int total = 0;
            try
            {
                int bytesSent = 0;
                int tryTimes = 0;
                while (total < size && tryTimes < MAX_TRY_TIMES)
                {
                    bytesSent = Client.Send(buffer, offset + total, size - total, SocketFlags.None);
                    total += bytesSent;
                    tryTimes++;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("VCSocket -> Send(): " + ex.ToString(), DeviceType.VACCoater);
            }

            return total;
        }

        /// <summary>
        /// Recieves data from the client.
        /// </summary>
        /// <param name="buffer">The buffer to store the received data.</param>
        /// <param name="offset">The offset position.</param>
        /// <param name="size">The number of bytes to receive.</param>
        /// <returns>Total bytes received from the client; -1 if not connected.</returns>
        public int Receive(byte[] buffer, int offset, int size)
        {
            if (!IsConnected())
            {
                return -1;
            }

            int total = 0;
            try
            {
                int bytesRead = 0;
                int tryTimes = 0;
                while (total < size && tryTimes < MAX_TRY_TIMES)
                {
                    bytesRead = Client.Receive(buffer, offset + total, size - total, SocketFlags.None);
                    total += bytesRead;
                    tryTimes++;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("VCSocket -> Receive(): " + ex.ToString(), DeviceType.VACCoater);
            }

            return total;
        }

        public int ReceiveByte()
        {
            if (!IsConnected())
            {
                return -1;
            }

            byte[] result = new byte[1];
            if (Receive(result, 0, result.Length) == 1)
            {
                return (int)result[0];
            }
            else
            {
                return -1;
            }
        }
    }
}
