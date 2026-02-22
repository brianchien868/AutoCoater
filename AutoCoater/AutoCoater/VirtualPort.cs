using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.IO.Ports;

namespace AutoCoater
{
    public class VirtualPort
    {
        private SerialPort ComPort;
        private System.Timers.Timer DataTimer;
        private string TimerData;
        private int TimerCount = 0;

        public VirtualPort(string portName)
        {
            ComPort = new SerialPort(portName);
            ComPort.BaudRate = 9600;
            ComPort.Handshake = Handshake.None;
            ComPort.Parity = Parity.None;
            ComPort.DataBits = 8;
            ComPort.StopBits = StopBits.One;
        }

        public void Open(int interval)
        {
            ComPort.Open();
            ComPort.DiscardInBuffer();
            ComPort.DiscardOutBuffer();
            DataTimer = new System.Timers.Timer();

            if (interval > 0)
            {
                DataTimer.Interval = interval;
                DataTimer.AutoReset = true;
            }
            else
            {
                DataTimer.Interval = 0;
                DataTimer.AutoReset = false;
            }

            DataTimer.Elapsed += DataTimerHandler;
            DataTimer.Start();
        }

        public void Close()
        {
            DataTimer.Enabled = false;
            ComPort.Close();
        }

        public void SetData(string data)
        {
            TimerData = data;
        }

        private void DataTimerHandler(object source, System.Timers.ElapsedEventArgs e)
        {
            ComPort.Write(TimerData + " " + (++TimerCount) + Environment.NewLine);
        }
    }
}
