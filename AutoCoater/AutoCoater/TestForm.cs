using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.IO.Ports;

namespace AutoCoater
{
    public partial class TestForm : Form
    {
        private VirtualPort SendPort;
        private SerialPort ReceivePort;
        private System.Windows.Forms.Timer ReceiveTimer;

        public TestForm()
        {
            InitializeComponent();

            ReceivePort = new SerialPort("COM3");
            ReceivePort.BaudRate = 9600;
            ReceivePort.Handshake = Handshake.None;
            ReceivePort.Parity = Parity.None;
            ReceivePort.DataBits = 8;
            ReceivePort.StopBits = StopBits.One;
            ReceivePort.Open();
            ReceivePort.DiscardInBuffer();
            ReceivePort.DiscardOutBuffer();

            ReceiveTimer = new System.Windows.Forms.Timer();
            ReceiveTimer.Interval = 1000;
            ReceiveTimer.Tick += ReceiveTimerHandler;
            ReceiveTimer.Start();

            SendPort = new VirtualPort("COM3");
            SendPort.SetData("Test");
            SendPort.Open(1000);
        }

        private void ReceiveTimerHandler(object source, EventArgs e)
        {
            string text = ReceivePort.ReadLine();
            lblReceive.Text = "Received: " + text;
        }

        private void TestForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            ReceiveTimer.Enabled = false;
            ReceivePort.Close();
            SendPort.Close();
        }
    }
}
