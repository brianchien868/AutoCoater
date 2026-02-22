using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;

using CoaterLib;

namespace IonSrcLib
{
    /// <summary>
    /// Represents a VCSerialPort connected to a MarkII device.
    /// </summary>
    public class MarkIISP : CoaterLib.VCSerialPort
    {
        private static readonly int IONSRCSP_TIMER_INTERVAL = 250;

        private long lTimeStamp;
        private long lLastTimeStamp;

        private int iBeamOnOff = 2;
        private int iAnodeVoltage;
        private int iAnodeVoltageTarget;
        private double dAnodeCurrent;
        private double dAnodeCurrentTarget;
        private double dCathodeCurrent;
        private double dCathodeCurrentLimit;
        private double dEmissionCurrent;
        private double dEmissionCurrentTarget;
        private int iNeutralizerCurrent;
        private int iNeutralizerCurrentTarget;
        private int iGas1Flow;
        private int iGas1StartFlow;
        private int iGas2Flow;
        private int iGas2StartFlow;

        private Random Rand;

        /// <summary>
        /// Initializes a new instance of the MarkIISP class.
        /// </summary>
        public MarkIISP()
            : this(CoaterLib.ConnectionMode.Simulation)
        {
        }

        public MarkIISP(string mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Rand = new Random(DateTime.Now.Millisecond);
                SPStopwatch = new System.Diagnostics.Stopwatch();
                SPStopwatch.Start();
                //SPTimer = new System.Timers.Timer(IONSRCSP_TIMER_INTERVAL);
                //SPTimer.Elapsed += SPTimerHandler;
                SPTimerID = TimerManager.AddTimer("MarkIISP", IONSRCSP_TIMER_INTERVAL, DoProcess);
            }
        }

        /// <summary>
        /// Initializes a new instance of the MarkIISP class.
        /// </summary>
        /// <param name="mode">The connection mode.</param>
        public MarkIISP(CoaterLib.ConnectionMode mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
                Rand = new Random(DateTime.Now.Millisecond);
                SPStopwatch = new System.Diagnostics.Stopwatch();
                //SPTimer = new System.Timers.Timer(IONSRCSP_TIMER_INTERVAL);
                //SPTimer.Elapsed += SPTimerHandler;
                SPTimerID = TimerManager.AddTimer("MarkIISP", IONSRCSP_TIMER_INTERVAL, DoProcess);
            }
        }

        //private void SPTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        //{
        //    if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    lLastTimeStamp = lTimeStamp;
        //    lTimeStamp = SPStopwatch.ElapsedMilliseconds;

        //    iAnodeVoltage = iAnodeVoltageTarget;
        //    dAnodeCurrent = dAnodeCurrentTarget;
        //    dCathodeCurrent = dCathodeCurrentLimit;
        //    dEmissionCurrent = dEmissionCurrentTarget;
        //    iNeutralizerCurrent = iNeutralizerCurrentTarget;
        //    if (iGas1StartFlow > 0)
        //    {
        //        if (iGas1Flow < iGas1StartFlow)
        //        {
        //            iGas1Flow += (Rand.Next(5));
        //        }
        //        else
        //        {
        //            iGas1Flow -= (Rand.Next(5));
        //        }
        //    }
        //    else if (iGas2StartFlow > 0)
        //    {
        //        if (iGas2Flow < iGas2StartFlow)
        //        {
        //            iGas2Flow += (Rand.Next(5));
        //        }
        //        else
        //        {
        //            iGas2Flow -= (Rand.Next(5));
        //        }
        //    }
        //    else
        //    {
        //        if (iGas1Flow < 50)
        //        {
        //            iGas1Flow += (Rand.Next(5));
        //        }
        //        else
        //        {
        //            iGas1Flow -= (Rand.Next(5));
        //        }
        //    }
        //}

        private void DoProcess()
        {
            lLastTimeStamp = lTimeStamp;
            lTimeStamp = SPStopwatch.ElapsedMilliseconds;

            iAnodeVoltage = iAnodeVoltageTarget;
            dAnodeCurrent = dAnodeCurrentTarget;
            dCathodeCurrent = dCathodeCurrentLimit;
            dEmissionCurrent = dEmissionCurrentTarget;
            iNeutralizerCurrent = iNeutralizerCurrentTarget;
            if (iGas1StartFlow > 0)
            {
                if (iGas1Flow < iGas1StartFlow)
                {
                    iGas1Flow += (Rand.Next(5));
                }
                else
                {
                    iGas1Flow -= (Rand.Next(5));
                }
            }
            else if (iGas2StartFlow > 0)
            {
                if (iGas2Flow < iGas2StartFlow)
                {
                    iGas2Flow += (Rand.Next(5));
                }
                else
                {
                    iGas2Flow -= (Rand.Next(5));
                }
            }
            else
            {
                if (iGas1Flow < 50)
                {
                    iGas1Flow += (Rand.Next(5));
                }
                else
                {
                    iGas1Flow -= (Rand.Next(5));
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
            int index = 0;
            byte[] command = ReadCommand();
            string commandStr = Encoding.ASCII.GetString(command, index++, 1);
            if (commandStr == "G")
            {
                commandStr += Encoding.ASCII.GetString(command, index++, 1);
            }
            if (commandStr != "B" && commandStr != "M")
            {
                commandStr += Encoding.ASCII.GetString(command, index++, 1);
            }
            string valueStr = Encoding.ASCII.GetString(command, index, command.Length - index - 5);

            byte[] response = null;
            string responseStr = null;
            switch (commandStr)
            {
                case "RA":
                    responseStr = "A0,";
                    responseStr += "10,";
                    responseStr += (iBeamOnOff + "11111,");
                    responseStr += "000000,";
                    responseStr += (iAnodeVoltage.ToString("00000") + ",");
                    responseStr += (dAnodeCurrent.ToString("00.00") + ",");
                    responseStr += (iGas1Flow.ToString("00.00") + ",");
                    responseStr += (iGas2Flow.ToString("00.00") + ",");
                    responseStr += "00000,";
                    responseStr += (dCathodeCurrent.ToString("00.00") + ",");
                    responseStr += (dEmissionCurrent.ToString("00.00") + ",");
                    responseStr += (iNeutralizerCurrent.ToString("00000") + ",");
                    responseStr += (lTimeStamp.ToString("X8") + ",");
                    responseStr += Checksum(Encoding.ASCII.GetBytes(responseStr), 0, responseStr.Length);
                    responseStr += "\x0D\x0A";
                    response = Encoding.ASCII.GetBytes(responseStr);
                    break;
                case "RT":
                    responseStr = "A";
                    responseStr += (iAnodeVoltageTarget.ToString("00000") + ",");
                    responseStr += (dAnodeCurrentTarget.ToString("00.00") + ",");
                    responseStr += (iGas1Flow.ToString("00.00") + ",");
                    responseStr += (iGas1StartFlow.ToString("00.00") + ",");
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += (iGas2Flow.ToString("00.00") + ",");
                    responseStr += (iGas2StartFlow.ToString("00.00") + ",");
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += "00000,";
                    responseStr += (dCathodeCurrent.ToString("00.00") + ",");
                    responseStr += (dCathodeCurrentLimit.ToString("00.00") + ",");
                    responseStr += (iNeutralizerCurrentTarget.ToString("00000") + ",");
                    responseStr += (lTimeStamp.ToString("X8") + ",");
                    responseStr += Checksum(Encoding.ASCII.GetBytes(responseStr), 0, responseStr.Length);
                    responseStr += "\x0D\x0A";
                    response = Encoding.ASCII.GetBytes(responseStr);
                    break;
                case "B":
                    int onoff = 0;
                    if (int.TryParse(valueStr, out onoff))
                    {
                        iBeamOnOff = onoff + 2;
                    }
                    break;
                case "AV":
                    int.TryParse(valueStr, out iAnodeVoltageTarget);
                    break;
                case "AI":
                    double.TryParse(valueStr, out dAnodeCurrentTarget);
                    break;
                case "CL":
                    double.TryParse(valueStr, out dCathodeCurrentLimit);
                    break;
                case "EI":
                    double.TryParse(valueStr, out dEmissionCurrentTarget);
                    break;
                case "NI":
                    int.TryParse(valueStr, out iNeutralizerCurrentTarget);
                    break;
                case "G1S":
                    int.TryParse(valueStr, out iGas1StartFlow);
                    break;
                case "G2S":
                    int.TryParse(valueStr, out iGas2StartFlow);
                    break;
                default:
                    break;
            }

            if (response != null)
            {
                WriteResponse(response);
            }
        }

        private string Checksum(byte[] data, int offset, int count)
        {
            UInt64 cs = 0;
            for (int i = 0; i < (count / 2); i++)
            {
                cs += BitConverter.ToUInt16(data, offset + (i * 2));
            }
            if (count % 2 != 0)
            {
                cs += data[offset + count - 1];
            }
            cs = (cs >> 16) + (cs & 0xFFFF);
            cs += (cs >> 16);

            return ((UInt16)~cs).ToString("X4");
        }
    }
}
