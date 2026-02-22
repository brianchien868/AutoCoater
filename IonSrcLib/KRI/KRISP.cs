using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IonSrcLib
{
    public class KRISP : CoaterLib.VCSerialPort
    {
        public KRISP()
            : this(CoaterLib.ConnectionMode.Simulation)
        {
        }

        public KRISP(string mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
            }
        }

        public KRISP(CoaterLib.ConnectionMode mode)
            : base(mode)
        {
            if (SPMode == CoaterLib.ConnectionMode.Simulation)
            {
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (SPMode == CoaterLib.ConnectionMode.SerialPort)
            {
                ComPort.Write(buffer, offset, count);
                return;
            }

            int total = 0;   // total bytes written
            // Write until OutBuffer is full or count bytes have been written.
            while (OutCount == OutBuffer.Length && total < count)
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
    }
}
