using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;

using CoaterLib;

namespace XtalLib
{
    /// <summary>
    /// Represents a VCSerialPort connected to a XTC3 device.
    /// </summary>
    public class XTC3SSP : CoaterLib.VCSerialPort
    {
        private static readonly int XTALSP_TIMER_INTERVAL = 250;

        private long lTimeStamp;
        private long lLastTimeStamp;
        
        private float fDepositRate;
        private float fFinalThickness;
        private float fCurrentRate;
        private float fCurrentThickness;
        private float fFrequency = 1704223006;
        
        private Random Rand;

        /// <summary>
        /// Initializes a new instance of the XTC3SSP class.
        /// </summary>
        public XTC3SSP()
            : this(CoaterLib.ConnectionMode.Simulation)
        {
        }

        /// <summary>
        /// Initializes a new instance of the XTC3SSP class.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public XTC3SSP(string mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Rand = new Random(DateTime.Now.Millisecond);
                SPStopwatch = new System.Diagnostics.Stopwatch();
                SPStopwatch.Start();
                SPTimerID = TimerManager.AddTimer("XTC3SSP", XTALSP_TIMER_INTERVAL, DoProcess);
            }
        }

        /// <summary>
        /// Initializes a new instance of the XTC3SSP class.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public XTC3SSP(CoaterLib.ConnectionMode mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Rand = new Random(DateTime.Now.Millisecond);
                SPStopwatch = new System.Diagnostics.Stopwatch();
                SPTimerID = TimerManager.AddTimer("XTC3SSP", XTALSP_TIMER_INTERVAL, DoProcess);
            }
        }

        private void DoProcess()
        {
            lLastTimeStamp = lTimeStamp;
            lTimeStamp = SPStopwatch.ElapsedMilliseconds;
            if (fDepositRate > 0)
            {
                if (fCurrentRate < fDepositRate)
                {
                    fCurrentRate += (0.05f * (float)Rand.NextDouble());
                }
                else
                {
                    fCurrentRate -= (0.05f * (float)Rand.NextDouble());
                }
            }
            else
            {
                if (fCurrentRate < 5)
                {
                    fCurrentRate += (0.05f * (float)Rand.NextDouble());
                }
                else
                {
                    fCurrentRate -= (0.05f * (float)Rand.NextDouble());
                }
            }
            fCurrentThickness += (0.001f * (lTimeStamp - lLastTimeStamp)) * (0.001f * fCurrentRate);
            fFrequency -= (lTimeStamp - lLastTimeStamp);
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
            int index = 2;
            byte[] command = ReadCommand();
            string commandStr = Encoding.ASCII.GetString(command, index, 1);
            if (commandStr == "U")
            {
                commandStr += Encoding.ASCII.GetString(command, ++index, 1);
            }
            commandStr += ("" + command[++index]);

            byte[] response = null;
            byte[] message = null;
            switch (commandStr)
            {
                case "S1":
                    message = BitConverter.GetBytes(fCurrentRate);
                    break;
                case "S3":
                    message = BitConverter.GetBytes(fCurrentThickness);
                    break;
                case "S9":
                    message = new byte[1] { 0x01 };
                    break;
                case "S13":
                    message = BitConverter.GetBytes(fFrequency);
                    break;
                case "R0":
                    fCurrentRate = 0.0f;
                    fCurrentThickness = 0.0f;
                    SPStopwatch.Start();
                    TimerManager.StartTimer(SPTimerID);
                    break;
                case "R1":
                    SPStopwatch.Stop();
                    TimerManager.StopTimer(SPTimerID);
                    break;
                case "R2":
                    SPStopwatch.Reset();
                    fCurrentRate = 0.0f;
                    fCurrentThickness = 0.0f;
                    break;
                case "R12":
                    fCurrentThickness = 0.0f;
                    break;
                case "R21":
                    break;
                case "UF8":
                    fDepositRate = BitConverter.ToSingle(command, 6);
                    break;
                case "UF9":
                    fFinalThickness = BitConverter.ToSingle(command, 6);
                    break;
                case "UF16":
                    break;
                case "UF28":
                    break;
                case "UF29":
                    break;
                default:
                    commandStr = "S0";
                    break;
            }

            if (commandStr == "S0")
            {
                response = new byte[30];
                response[0] = 0x1B;
                response[1] = 0x00;
                response[2] = 0x00;
                response[3] = (byte)(lTimeStamp % 256);
                response[4] = 0x06;
                byte[] rateBytes = BitConverter.GetBytes(fCurrentRate);
                byte[] thicknessBytes = BitConverter.GetBytes(fCurrentThickness);
                byte[] frequencyBytes = BitConverter.GetBytes(fFrequency);
                Buffer.BlockCopy(rateBytes, 0, response, 9, rateBytes.Length);
                Buffer.BlockCopy(thicknessBytes, 0, response, 13, thicknessBytes.Length);
                Buffer.BlockCopy(frequencyBytes, 0, response, 25, frequencyBytes.Length);
            }
            else
            {
                if (message != null)
                {
                    response = new byte[6 + message.Length];
                    response[0] = (byte)(message.Length + 3);
                    response[1] = 0x00;
                }
                else
                {
                    response = new byte[6];
                    response[0] = 0x03;
                    response[1] = 0x00;
                }

                response[2] = 0x00;
                response[3] = (byte)(lTimeStamp % 256);
                response[4] = 0x06;
                if (message != null)
                {
                    Buffer.BlockCopy(message, 0, response, 5, message.Length);
                }
            }
            response[response.Length - 1] = Checksum(response, 2, response.Length - 3);

            if (response == null)
            {
                return;
            }
            WriteResponse(response);
        }

        private byte Checksum(byte[] data, int offset, int count)
        {
            int checksum = 0;
            for (int i = offset; i < offset + count; i++)
            {
                checksum += data[i];
            }
            checksum %= 256;

            return (byte)checksum;
        }
    }
}
