using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PLCLib
{
    /// <summary>
    /// Represents a VCSerialPort connected to a MicrexF device.
    /// </summary>
    public class MicrexFSP : CoaterLib.VCSerialPort
    {
        private byte[] Header = { 0x5A, 0x00, 0x00 };
        private byte[] CommandHeader
            = { 0xFF, 0x7A, 0x00, 0x00, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x01, 0x00, 0x00 };

        private const int MEM_SIZE = 1000;
        private int[] Mem;

        /// <summary>
        /// Initializes a new instance of the MicrexFSP class.
        /// </summary>
        public MicrexFSP()
            : this(CoaterLib.ConnectionMode.Simulation)
        {
        }

        public MicrexFSP(string mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Mem = new int[MEM_SIZE];
                for (int i = 0; i < Mem.Length; i++)
                {
                    Mem[i] = 0;
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of the MicrexFSP class.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public MicrexFSP(CoaterLib.ConnectionMode mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Mem = new int[MEM_SIZE];
                for (int i = 0; i < Mem.Length; i++)
                {
                    Mem[i] = 0;
                }
            }
        }

        /// <summary>
        /// Writes a specified number of bytes to the serial port using data from a buffer.
        /// </summary>
        /// <param name="buffer">The byte array that contains the data to write to the port.</param>
        /// <param name="offset">The offset in the <paramref name="buffer"/> at which to begin copying bytes
        /// to the port.</param>
        /// <param name="count">The number of bytes to write.</param>
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (SPMode == CoaterLib.ConnectionMode.SerialPort)
            {
                ComPort.Write(buffer, offset, count);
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

            DoCommand();
        }

        private void DoCommand()
        {
        }

        private byte Checksum(byte[] data, int offset, int count)
        {
            int checksum = 0;
            for (int i = offset; i < offset + count; i++)
            {
                checksum += data[i];
            }

            return (byte)(0x00 - checksum);
        }
    }
}
