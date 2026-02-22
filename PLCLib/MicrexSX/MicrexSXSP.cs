using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;

using CoaterLib;

namespace PLCLib
{
    /// <summary>
    /// Represents a VCSerialPort connected to a MicrexSX device.
    /// </summary>
    public class MicrexSXSP : CoaterLib.VCSerialPort
    {
        private const int PLCSP_TIMER_INTERVAL = 500;

        private System.Diagnostics.Stopwatch PLCSPStopwatch;
        //private System.Timers.Timer PLCSPTimer;
        //private int SyncPoint;
        private Random Rand;
        private int timestamp;
        private UInt16 CurrentVacuumBase = 100;
        private Int16 CurrentVacuumIndex = -5;
        private int GasFlowTarget;
        private int CurrentGasFlow;

        private byte[] Header = { 0x5A, 0x00, 0x00 };
        private byte[] CommandHeader
            = { 0xFF, 0x7A, 0x00, 0x00, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x01, 0x00, 0x00 };

        private const int MEM_SIZE = 1000;
        private int[] Mem;

        /// <summary>
        /// Initializes a new instance of the MicrexSXSP class.
        /// </summary>
        public MicrexSXSP()
            : this(CoaterLib.ConnectionMode.Simulation)
        {
        }

        public MicrexSXSP(string mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Mem = new int[MEM_SIZE];
                for (int i = 0; i < Mem.Length; i++)
                {
                    Mem[i] = 0;
                }

                Rand = new Random(DateTime.Now.Millisecond);
                PLCSPStopwatch = new System.Diagnostics.Stopwatch();
                PLCSPStopwatch.Start();
                //PLCSPTimer = new System.Timers.Timer(PLCSP_TIMER_INTERVAL);
                //PLCSPTimer.Elapsed += PLCSPTimerHandler;
                //PLCSPTimer.Start();
                SPTimerID = TimerManager.AddTimer("MicrexSXSP", PLCSP_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(SPTimerID);
            }
        }

        /// <summary>
        /// Initializes a new instance of the MicrexSXSP class.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public MicrexSXSP(CoaterLib.ConnectionMode mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Mem = new int[MEM_SIZE];
                for (int i = 0; i < Mem.Length; i++)
                {
                    Mem[i] = 0;
                }

                Rand = new Random(DateTime.Now.Millisecond);
                PLCSPStopwatch = new System.Diagnostics.Stopwatch();
                PLCSPStopwatch.Start();
                //PLCSPTimer = new System.Timers.Timer(PLCSP_TIMER_INTERVAL);
                //PLCSPTimer.Elapsed += PLCSPTimerHandler;
                //PLCSPTimer.Start();
                SPTimerID = TimerManager.AddTimer("MicrexSXSP", PLCSP_TIMER_INTERVAL, DoProcess);
            }
        }

        //private void PLCSPTimerHandler(object sender, EventArgs e)
        //{
        //    if (Interlocked.CompareExchange(ref SyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    timestamp++;
        //    if (GasFlowTarget > 0)
        //    {
        //        if (CurrentGasFlow < GasFlowTarget)
        //        {
        //            CurrentGasFlow += 5;
        //        }
        //        else
        //        {
        //            CurrentGasFlow -= 5;
        //        }
        //    }
        //    else
        //    {
        //        CurrentGasFlow = 0;
        //    }
        //    CurrentVacuumBase = (UInt16)(100 - (timestamp / (1000 / PLCSP_TIMER_INTERVAL) / 5));
            
        //    SyncPoint = 0;
        //}

        private void DoProcess()
        {
            timestamp++;
            if (GasFlowTarget > 0)
            {
                if (CurrentGasFlow < GasFlowTarget)
                {
                    CurrentGasFlow += 5;
                }
                else
                {
                    CurrentGasFlow -= 5;
                }
            }
            else
            {
                CurrentGasFlow = 0;
            }
            CurrentVacuumBase = (UInt16)(100 - (timestamp / (1000 / PLCSP_TIMER_INTERVAL) / 5));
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
            byte[] command = ReadCommand();
            int type = command[19];
            int address = command[20] + (256 * command[21]) + (256 * 256 * command[22]);
            byte[] data = null;
            // Read command.
            if (command[13] == 0 && command[14] == 0)
            {
                int length = command[23] + 256 * command[24];
                data = new byte[6 + length * 2];

                if (type == 2 && address == 216 && length == 2)
                {
                    byte[] vacuum = BitConverter.GetBytes(CurrentVacuumBase);
                    byte[] index = BitConverter.GetBytes(CurrentVacuumIndex);
                    data[6] = vacuum[0];
                    data[7] = vacuum[1];
                    data[8] = index[0];
                    data[9] = index[1];
                }
                else if(type == 2 && address == 225 && length == 1)
                {
                    byte[] flow = BitConverter.GetBytes(CurrentGasFlow);
                    data[6] = flow[0];
                    data[7] = flow[1];
                }
                else if (type == 2 && address == 200 && length == 34)
                {
                    byte[] vacuum = BitConverter.GetBytes(CurrentVacuumBase);
                    byte[] index = BitConverter.GetBytes(CurrentVacuumIndex);
                    byte[] flow = BitConverter.GetBytes(CurrentGasFlow);

                    data[6] = 0x00;
                    data[7] = 0x00;
                    data[8] = 0x00;
                    data[9] = 0x00;
                    data[10] = 0x00;
                    data[11] = 0x00;
                    data[12] = 0x00;
                    data[13] = 0x00;
                    data[14] = 0x00;
                    data[15] = 0x00;
                    data[16] = 0x00;
                    data[17] = 0x00;
                    data[18] = 0x00;
                    data[19] = 0x00;
                    data[20] = 0x00;
                    data[21] = 0x00;
                    data[22] = 0x00;
                    data[23] = 0x00;
                    data[24] = 0x00;
                    data[25] = 0x00;
                    data[26] = 0x00;
                    data[27] = 0x00;
                    data[28] = 0x00;
                    data[29] = 0x00;
                    data[30] = 0x00;
                    data[31] = 0x00;
                    data[32] = 0x00;
                    data[33] = 0x00;
                    data[34] = 0x00;
                    data[35] = 0x00;
                    data[36] = 0x00;
                    data[37] = 0x00;
                    data[38] = vacuum[0];
                    data[39] = vacuum[1];
                    data[40] = index[0];
                    data[41] = index[1];
                    data[42] = 0x00;
                    data[43] = 0x00;
                    data[44] = 0x00;
                    data[45] = 0x00;
                    data[46] = 0x00;
                    data[47] = 0x00;
                    data[48] = 0x00;
                    data[49] = 0x00;
                    data[50] = 0x00;
                    data[51] = 0x00;
                    data[52] = 0x00;
                    data[53] = 0x00;
                    data[54] = 0x00;
                    data[55] = 0x00;
                    data[56] = flow[0];
                    data[57] = flow[1];
                    data[58] = 0x00;
                    data[59] = 0x00;
                    data[60] = 0x00;
                    data[61] = 0x00;
                    data[62] = 0x00;
                    data[63] = 0x00;
                    data[64] = 0x00;
                    data[65] = 0x00;
                    data[66] = 0x00;
                    data[67] = 0x00;
                    data[68] = 0x00;
                }
                else
                {
                    for (int i = 0; i < length; i++)
                    {
                        data[6 + i * 2] = (byte)(Mem[address + i] % 256);
                        data[6 + i * 2 + 1] = (byte)((Mem[address + i] / 256) % 256);
                    }
                }

                Header[1] = (byte)(0x17 + length * 2);
                Header[2] = 0x00;
                CommandHeader[0] = 0x00;
                CommandHeader[10] = 0x00;
                CommandHeader[11] = 0x00;
                CommandHeader[14] = (byte)(6 + length * 2);
                CommandHeader[15] = 0x00;
            }
            // Write command.
            else if (command[13] == 1 && command[14] == 0)
            {
                int length = command[23] + 256 * command[24];
                data = new byte[6];

                if (type == 2 && address == 300 && length == 1)
                {
                    GasFlowTarget = command[25] + 256 * command[26];
                }
                else
                {
                    for (int i = 0; i < length; i++)
                    {
                        Mem[address + i] = command[25 + i * 2] + 256 * command[25 + i * 2 + 1];
                    }
                }

                Header[1] = 0x17;
                Header[2] = 0x00;
                CommandHeader[0] = 0x00;
                CommandHeader[10] = 0x01;
                CommandHeader[11] = 0x00;
                CommandHeader[14] = 0x06;
                CommandHeader[15] = 0x00;
            }
            data[0] = command[19];
            data[1] = command[20];
            data[2] = command[21];
            data[3] = command[22];
            data[4] = command[23];
            data[5] = command[24];

            byte[] packet = new byte[Header.Length + CommandHeader.Length + data.Length + 1];
            Buffer.BlockCopy(Header, 0, packet, 0, Header.Length);
            Buffer.BlockCopy(CommandHeader, 0, packet, Header.Length, CommandHeader.Length);
            Buffer.BlockCopy(data, 0, packet, Header.Length + CommandHeader.Length, data.Length);
            packet[packet.Length - 1] = Checksum(packet, 1, packet.Length - 2);
            //System.Threading.Thread.Sleep(50);
            WriteResponse(packet);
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
