using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO.Ports;

namespace CoaterLib
{
    /// <summary>
    /// Specifies how to connect to a remote device.
    /// </summary>
    public enum ConnectionMode
    {
        Simulation, SerialPort
    }

    /// <summary>
    /// A wrapper class for System.IO.Ports.SerialPort.
    /// </summary>
    /// <remarks>
    /// This class uses input and output buffers to simulate a serial port, but
    /// does not check for buffer overflow. Users of this class should take care of
    /// this problem.
    /// </remarks>
    public class VCSerialPort
    {
        /// <summary>
        /// Indicates the connection mode.
        /// </summary>
        protected ConnectionMode SPMode;

        /// <summary>
        /// The serial port.
        /// </summary>
        protected SerialPort ComPort;

        protected System.Diagnostics.Stopwatch SPStopwatch;
        //protected System.Timers.Timer SPTimer;
        //protected int iSyncPoint;
        protected long SPTimerID;

        private bool IsPortOpen;
        private string portName;
        private int baudRate;
        private Handshake handshake;
        private Parity parity;
        private int dataBits;
        private StopBits stopBits;
        private int readTimeout;
        private int writeTimeout;
        //protected SerialDataReceivedEventHandler dataReceived;

        private int readBufferSize = 4096;
        private int writeBufferSize = 2048;

        private int BSReadTimeout;
        private int BSWriteTimeout;
        
        /// <summary>
        /// The internal input buffer.
        /// </summary>
        protected byte[] InBuffer;

        /// <summary>
        /// The internal output buffer.
        /// </summary>
        protected byte[] OutBuffer;

        /// <summary>
        /// The start position of InBuffer.
        /// </summary>
        protected int InStart;

        /// <summary>
        /// The start position of OutBuffer.
        /// </summary>
        protected int OutStart;

        /// <summary>
        /// The cursor position of InBuffer.
        /// </summary>
        protected int InCurrent;

        /// <summary>
        /// The cursor position of OutBuffer.
        /// </summary>
        protected int OutCurrent;

        /// <summary>
        /// The number of bytes of data in InBuffer.
        /// </summary>
        protected int InCount;

        /// <summary>
        /// The number of bytes of data in OutBuffer.
        /// </summary>
        protected int OutCount;
        
        /// <summary>
        /// Initializes a new instance of the VCSerialPort class.
        /// </summary>
        public VCSerialPort()
            : this(ConnectionMode.Simulation)
        {
        }

        /// <summary>
        /// Initializes a new instance of the VCSerialPort class with the specified
        /// connection mode.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public VCSerialPort(string mode)
        {
            SPMode = GetConnectionMode(mode);
            if (SPMode == ConnectionMode.Simulation)
            {
                ComPort = null;
                IsPortOpen = false;
            }
            else
            {
                ComPort = new SerialPort();
            }
        }
        
        /// <summary>
        /// Initializes a new instance of the VCSerialPort class with the specified
        /// connection mode.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public VCSerialPort(ConnectionMode mode)
        {
            SPMode = mode;
            if (SPMode == ConnectionMode.Simulation)
            {
                ComPort = null;
                IsPortOpen = false;
            }
            else
            {
                ComPort = new SerialPort();
            }
        }

        private ConnectionMode GetConnectionMode(string mode)
        {
            switch (mode)
            {
                case "Simulation":
                    return ConnectionMode.Simulation;
                case "SerialPort":
                    return ConnectionMode.SerialPort;
                default:
                    return ConnectionMode.Simulation;
            }
        }

        /// <summary>
        /// Gets or Sets the port name.
        /// </summary>
        public string PortName
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return portName;
                }
                else
                {
                    return ComPort.PortName;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    portName = value;
                }
                else
                {
                    ComPort.PortName = value;
                }
            }
        }

        /// <summary>
        /// Gets or Sets the serial baud rate.
        /// </summary>
        public int BaudRate
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return baudRate;
                }
                else
                {
                    return ComPort.BaudRate;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    baudRate = value;
                }
                else
                {
                    ComPort.BaudRate = value;
                }
            }
        }

        /// <summary>
        /// Gets or Sets the handshaking protocol.
        /// </summary>
        public Handshake Handshake
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return handshake;
                }
                else
                {
                    return ComPort.Handshake;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    handshake = value;
                }
                else
                {
                    ComPort.Handshake = value;
                }
            }
        }

        /// <summary>
        /// Gets or Sets the parity-checking protocol.
        /// </summary>
        public Parity Parity
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return parity;
                }
                else
                {
                    return ComPort.Parity;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    parity = value;
                }
                else
                {
                    ComPort.Parity = value;
                }
            }
        }

        /// <summary>
        /// Gets or Sets the standard length of data bits per byte.
        /// </summary>
        public int DataBits
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return dataBits;
                }
                else
                {
                    return ComPort.DataBits;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    dataBits = value;
                }
                else
                {
                    ComPort.DataBits = value;
                }
            }
        }

        /// <summary>
        /// Gets or Sets the standard number of stopbits per byte.
        /// </summary>
        public StopBits StopBits
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return stopBits;
                }
                else
                {
                    return ComPort.StopBits;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    stopBits = value;
                }
                else
                {
                    ComPort.StopBits = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets the number of milliseconds before a time-out occurs when a
        /// read operation does not finish.
        /// </summary>
        public int ReadTimeout
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return readTimeout;
                }
                else
                {
                    //return ComPort.ReadTimeout;
                    return BSReadTimeout;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    readTimeout = value;
                }
                else
                {
                    //ComPort.ReadTimeout = value;
                    BSReadTimeout = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets the number of milliseconds before a time-out occurs when a
        /// write operation does not finish.
        /// </summary>
        public int WriteTimeout
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return writeTimeout;
                }
                else
                {
                    //return ComPort.WriteTimeout;
                    return BSWriteTimeout;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    writeTimeout = value;
                }
                else
                {
                    //ComPort.WriteTimeout = value;
                    BSWriteTimeout = value;
                }
            }
        }

        /// <summary>
        /// Gets the number of bytes of data in the receive buffer.
        /// </summary>
        public int BytesToRead
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return IsOpen ? InCount : 0;
                }
                else
                {
                    return ComPort.BytesToRead;
                }
            }
        }

        /// <summary>
        /// Gets the number of bytes of data in the send buffer.
        /// </summary>
        public int BytesToWrite
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return IsOpen ? OutCount : 0;
                }
                else
                {
                    return ComPort.BytesToWrite;
                }
            }
        }

        /// <summary>
        /// Gets or sets the size of the input buffer.
        /// </summary>
        public int ReadBufferSize
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return readBufferSize;
                }
                else
                {
                    return ComPort.ReadBufferSize;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    if (!IsPortOpen)
                    {
                        readBufferSize = value;
                    }
                }
                else
                {
                    ComPort.ReadBufferSize = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets the size of the output buffer.
        /// </summary>
        public int WriteBufferSize
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return writeBufferSize;
                }
                else
                {
                    return ComPort.WriteBufferSize;
                }
            }
            set
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    if (!IsPortOpen)
                    {
                        writeBufferSize = value;
                    }
                }
                else
                {
                    ComPort.WriteBufferSize = value;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating the open or closed status of the <b>SerialPort</b> object.
        /// </summary>
        public bool IsOpen
        {
            get
            {
                if (SPMode == ConnectionMode.Simulation)
                {
                    return IsPortOpen;
                }
                else
                {
                    return ComPort.IsOpen;
                }
            }
        }

        /// <summary>
        /// Opens a new serial port connection.
        /// </summary>
        public void Open()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                ComPort.Open();
                ComPort.BaseStream.ReadTimeout = BSReadTimeout;
                ComPort.BaseStream.WriteTimeout = BSWriteTimeout;
                return;
            }

            // Initialize InBuffer and OutBuffer.
            InBuffer = new byte[readBufferSize];
            OutBuffer = new byte[writeBufferSize];
            InStart = OutStart = 0;
            InCurrent = OutCurrent = 0;
            InCount = OutCount = 0;
            IsPortOpen = true;
        }

        /// <summary>
        /// Closes the port connection, sets the <see cref="IsOpen"/> property to <b>false</b>,
        /// and disposes of the internal resources.
        /// </summary>
        public void Close()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                ComPort.Close();
                return;
            }

            // Release InBuffer and OutBuffer.
            InBuffer = null;
            OutBuffer = null;
            InStart = OutStart = 0;
            InCurrent = OutCurrent = 0;
            InCount = OutCount = 0;
            IsPortOpen = false;

            TimerManager.RemoveTimer(SPTimerID);
        }

        /// <summary>
        /// Discards data from the receive buffer.
        /// </summary>
        public void DiscardInBuffer()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                //ComPort.DiscardInBuffer();
                Flush();
                return;
            }

            // Reset InBuffer.
            InStart = InCurrent = InCount = 0;
        }

        /// <summary>
        /// Discards data from the transmit buffer.
        /// </summary>
        public void DiscardOutBuffer()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                //ComPort.DiscardOutBuffer();
                Flush();
                return;
            }

            // Reset OutBuffer.
            OutStart = OutCurrent = OutCount = 0;
        }

        /// <summary>
        /// Clears all buffers for this stream and causes any buffered data to be written
        /// to the underlying device.
        /// </summary>
        public void Flush()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                ComPort.BaseStream.Flush();
                //ComPort.DiscardInBuffer();
                //ComPort.DiscardOutBuffer();
                return;
            }
            
            // Reset InBuffer and OutBuffer.
            InStart = InCurrent = InCount = 0;
            OutStart = OutCurrent = OutCount = 0;
        }

        /// <summary>
        /// Reads a number of bytes from the input buffer and writes those bytes
        /// into a byte array at the specified offset.
        /// </summary>
        /// <param name="buffer">The byte array to write the input to.</param>
        /// <param name="offset">The offset in the <paramref name="buffer"/> to begin writing.</param>
        /// <param name="count">The number of bytes to read.</param>
        /// <returns>The number of bytes read.</returns>
        public int Read(byte[] buffer, int offset, int count)
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                //return ComPort.Read(buffer, offset, count);
                return ComPort.BaseStream.Read(buffer, offset, count);
            }

            int total = 0;   // total bytes read
            // Read until InBuffer is empty or count bytes have been read.
            while (InCount > 0 && total < count)
            {
                // Reset InStart if hit end of InBuffer.
                if (InStart == InBuffer.Length)
                {
                    InStart = 0;
                }
                buffer[offset + total++] = InBuffer[InStart++];

                InCount--;
            }

            return total;
        }

        /// <summary>
        /// Reads one byte from the input buffer.
        /// </summary>
        /// <returns>The byte, cast to an Int32, or <b>-1</b> if the end of the
        /// stream has been read.</returns>
        public int ReadByte()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                //return ComPort.ReadByte();
                return ComPort.BaseStream.ReadByte();
            }

            int retval = 0;
            if (InCount > 0)
            {
                // Reset InStart if hit end of InBuffer.
                if (InStart == InBuffer.Length)
                {
                    InStart = 0;
                }
                retval = InBuffer[InStart++];

                InCount--;
            }
            else
            {
                retval = -1;
            }

            return retval;
        }

        /// <summary>
        /// Reads all immediately available bytes.
        /// </summary>
        /// <returns>The contents of the stream and input buffer.</returns>
        public string ReadExisting()
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                return ComPort.ReadExisting();
            }

            StringBuilder contents = new StringBuilder();
            // Read until InBuffer is empty.
            while (InCount > 0)
            {
                // Reset InStart if hit end of InBuffer.
                if (InStart == InBuffer.Length)
                {
                    InStart = 0;
                }
                contents.Append(Encoding.ASCII.GetString(InBuffer, InStart++, 1));

                InCount--;
            }

            return contents.ToString();
        }

        /// <summary>
        /// Writes a specified number of bytes to the serial port using data from a buffer.
        /// </summary>
        /// <param name="buffer">The byte array that contains the data to write to the port.</param>
        /// <param name="offset">The offset in the <paramref name="buffer"/> at which to begin copying bytes
        /// to the port.</param>
        /// <param name="count">The number of bytes to write.</param>
        public virtual void Write(byte[] buffer, int offset, int count)
        {
            if (SPMode == ConnectionMode.SerialPort)
            {
                //ComPort.Write(buffer, offset, count);
                ComPort.BaseStream.Write(buffer, offset, count);
                return;
            }

            int total = 0;   // total bytes written
            // Write until OutBuffer is full or count bytes have been written.
            while (OutCount < OutBuffer.Length && total < count)
            {
                // Reset OutCurrent if hit end of OutBuffer.
                if (OutCurrent == OutBuffer.Length)
                {
                    OutCurrent = 0;
                }
                OutBuffer[OutCurrent++] = buffer[offset + total++];

                OutCount++;
            }
        }
        
        /// <summary>
        /// Reads the command from the output buffer.
        /// </summary>
        /// <returns>The byte array that contains the command.</returns>
        protected byte[] ReadCommand()
        {
            byte[] command = new byte[OutCount];
            for (int i = 0; i < command.Length; i++)
            {
                // Reset OutStart if hit end of OutBuffer.
                if (OutStart == OutBuffer.Length)
                {
                    OutStart = 0;
                }
                command[i] = OutBuffer[OutStart++];

                OutCount--;
            }

            return command;
        }

        /// <summary>
        /// Writes the response to the input buffer.
        /// </summary>
        /// <param name="response">The byte array that contains the response to write
        /// to the input buffer.</param>
        protected void WriteResponse(byte[] response)
        {
            for (int i = 0; i < response.Length && InCount < InBuffer.Length; i++)
            {
                // Reset InCurrent if hit end of InBuffer.
                if (InCurrent == InBuffer.Length)
                {
                    InCurrent = 0;
                }
                InBuffer[InCurrent++] = response[i];

                InCount++;
            }
        }
    }
}
