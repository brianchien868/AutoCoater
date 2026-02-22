using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using System.IO;
using System.Threading;

using Gigasoft.ProEssentials.Enums;

using CoaterLib;

namespace PLCLib
{
    public partial class MainForm : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private static readonly int TIMER_INTERVAL = 100;   // MainTimer interval
        private static readonly int MAX_TRY_COUNT = 5;
        private static readonly string CONFIG_FILE = "PLCConfig.txt";
        private static readonly string EGUN_FILE = "EGun.txt";
        private static readonly string CONFIG_DELIMITER = "=";
        private static readonly string ADDRESS_FILE = "PLCAddress.txt";
        //private static readonly string ADDRESS_DELIMITER = "=";

        private MicrexSX PLC;
        private System.Windows.Forms.Timer MainTimer;
        private System.Diagnostics.Stopwatch StopWatch;
        private int iSyncPoint = 0;   // lock variable
        private long TimeSpan = 0;
        private string Response = string.Empty;
        private bool AutoSend = false;
        private int DataPoint = 0;   // current data point

        private SortedDictionary<string, string> CommandMap;

        private BackgroundWorker Worker;
        
        public MainForm()
        {
            InitializeComponent();
            InitPlot();
            btnSend.Enabled = false;
            rbFromPLC.Checked = false;
            rbFromFile.Checked = true;
            tbAddrFile.Text = ADDRESS_FILE;
            numInterval.Minimum = 10;
            numInterval.Maximum = 1000;
            numInterval.Increment = 10;
            numInterval.Value = 100;
            
            PLC = new MicrexSX(CONFIG_FILE, EGUN_FILE, CONFIG_DELIMITER);
            PLC.SetErrorHandler(HandleError);
            VCUtils.SetLogFile("PLCLog.txt", DeviceType.PLC);

            StopWatch = new System.Diagnostics.Stopwatch();
            MainTimer = new System.Windows.Forms.Timer();
            MainTimer.Interval = TIMER_INTERVAL;
            MainTimer.Tick += new EventHandler(MainTimerHandler);

            CommandMap = new SortedDictionary<string, string>();

            Worker = new BackgroundWorker();
            Worker.DoWork += new DoWorkEventHandler(DoWork);
        }

        private void InitPlot()
        {
            MainChart.PeLegend.SubsetLineTypes[0] = LineType.ThinSolid;
            MainChart.PeLegend.SubsetColors[0] = Color.Red;
            MainChart.PeData.Subsets = 1;
            MainChart.PeData.Points = 5000;
            MainChart.PeData.NullDataValue = -9999;
            MainChart.PeData.NullDataValueX = -9999;
            MainChart.PeString.MainTitle = "PLC Chart";
            MainChart.PeString.SubTitle = string.Empty;
            MainChart.PeString.XAxisLabel = "Time";
            MainChart.PeString.YAxisLabel = "Value";
            MainChart.PeString.SubsetLabels[0] = "Subset 0";
            MainChart.PeGrid.Configure.ManualScaleControlX = ManualScaleControl.MinMax;
            MainChart.PeGrid.Configure.ManualMinX = 0.0;
            MainChart.PeGrid.Configure.ManualMaxX = 20.0;
            MainChart.PeGrid.Configure.ManualScaleControlY = ManualScaleControl.MinMax;
            MainChart.PeGrid.Configure.ManualMinY = 0.0;
            MainChart.PeGrid.Configure.ManualMaxY = 100.0;
            MainChart.PeConfigure.RenderEngine = RenderEngine.Direct2D;

            for (int i = 0; i < 5000; i++)
            {
                MainChart.PeData.X[0, i] = -9999;
                MainChart.PeData.Y[0, i] = -9999;
            }
            MainChart.PeFunction.ReinitializeResetImage();
            MainChart.Refresh();
        }

        private void MainTimerHandler(Object sender, EventArgs e)
        {
            cbAuto.Checked = AutoSend;
            // Set iSyncPoint to 1 only if it is currently 0, which means no event handler running.
            int count = 0;
            while (count < MAX_TRY_COUNT && Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                Thread.Sleep(TIMER_INTERVAL);
                count++;
            }
            if (count == MAX_TRY_COUNT)
            {
                return;
            }

            lStatus.Text = "Time: " + TimeSpan + " ms";
            if (Response != null)
            {
                tbResponse.Text = Response;
            }
            else
            {
                tbResponse.Text = "Failed";
            }
            DoProcess();
            iSyncPoint = 0;
        }

        private void ControlThreadProc()
        {
            MainTimer.Stop();
            // Set iSyncPoint to -1 only if it is currently 0, which means no event handler running.
            int count = 0;
            while (count < MAX_TRY_COUNT && Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
            {
                Thread.Sleep(TIMER_INTERVAL);
            }
            StopWatch.Reset();
        }

        private void DoProcess()
        {
            if (AutoSend && !Worker.IsBusy)
            {
                Worker.RunWorkerAsync();
            }

            string[] status = PLC.GetAllStatus().Split(',');
            if (status != null && status[0] != string.Empty)
            {
                float time = StopWatch.ElapsedMilliseconds / 1000.0f;
                float value = float.Parse(status[0]) / 1000.0f;
                if (time >= MainChart.PeGrid.Configure.ManualMaxX * 0.8)
                {
                    MainChart.PeGrid.Configure.ManualMaxX = time + 20.0;
                }

                MainChart.PeData.X[0, DataPoint] = time;
                MainChart.PeData.Y[0, DataPoint++] = value;
                MainChart.PeFunction.ReinitializeResetImage();
                MainChart.Refresh();
            }
        }

        private void DoWork(object sender, DoWorkEventArgs e)
        {
            long start;
            start = StopWatch.ElapsedMilliseconds;
            Response = Send();
            TimeSpan = StopWatch.ElapsedMilliseconds - start;
        }
        
        private bool IsConnected()
        {
            if (PLC != null && PLC.IsPLCOpen)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private void Connect()
        {
            if (!IsConnected())
            {
                try
                {
                    PLC.OpenPLC();
                    if (rbFromPLC.Checked)
                    {
                        // TODO
                    }
                    else if (rbFromFile.Checked && tbAddrFile.Text != string.Empty)
                    {
                        UpdateCommandBox(tbAddrFile.Text);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Connect(): " + ex.Message);
                    VCUtils.Log("Connect(): " + ex.ToString(), DeviceType.PLC);
                    return;
                }
            }
            
            btnSend.Enabled = true;
            tbResponse.Text = string.Empty;
            btnConnect.Text = "Disconnect";

            DataPoint = 0;
            InitPlot();
            TimeSpan = 0;
            Response = string.Empty;
            iSyncPoint = 0;
            StopWatch.Start();
            MainTimer.Start();
        }

        private void UpdateCommandBox(string file)
        {
            CommandMap.Clear();
            CommandBox.Items.Clear();
            CommandBox.Text = "Select a command";
            try
            {
                //FileStream fs = new FileStream(file, FileMode.Open);
                //StreamReader sr = new StreamReader(fs);
                //string line;
                //string[] words;
                //while ((line = sr.ReadLine()) != null)
                //{
                //    words = line.Split(ADDRESS_DELIMITER.ToCharArray());
                //    if (words.Length == 2)
                //    {
                //        CommandBox.Items.Add(words[0]);
                //        CommandMap.Add(words[0], words[1]);
                //    }
                //}
                //sr.Close();
                //fs.Close();
                CommandBox.Items.Add("Get Chamber Vacuum");
                CommandBox.Items.Add("Open O2 Valve");
                CommandBox.Items.Add("Close O2 Valve");
            }
            catch (Exception ex)
            {
                MessageBox.Show("UpdateCommandBox(): " + ex.Message);
                VCUtils.Log("UpdateCommandBox(): " + ex.ToString(), DeviceType.PLC);
            }
        }

        private void Disconnect()
        {
            if (MainTimer.Enabled)
            {
                // Shut off MainTimer.
                Thread t = new Thread(ControlThreadProc);
                t.Start();
                // Wait until the control thread is done.
                t.Join();
            }

            if (IsConnected())
            {
                try
                {
                    PLC.ClosePLC();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Disconnect(): " + ex.Message);
                    VCUtils.Log("Disconnect(): " + ex.ToString(), DeviceType.PLC);
                    return;
                }
            }

            CommandBox.Items.Clear();
            CommandMap.Clear();
            CommandBox.Text = string.Empty;
            tbCmdAddress.Text = string.Empty;
            tbCmdValue.Text = string.Empty;
            cbAuto.Checked = false;
            
            btnSend.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void HandleError(Enum code, string message)
        {
            if (this.InvokeRequired)
            {
                ErrorHandlerCallback callback = new ErrorHandlerCallback(SetErrorMessage);
                this.Invoke(callback, new object[] { code, message });
            }
            else
            {
                SetErrorMessage(code, message);
            }
        }

        private void SetErrorMessage(Enum code, string message)
        {
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
            VCUtils.CloseLogFile(DeviceType.PLC);
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (btnConnect.Text == "Connect")
            {
                Connect();
            }
            else if (btnConnect.Text == "Disconnect")
            {
                Disconnect();
            }
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            long start;
            start = StopWatch.ElapsedMilliseconds;
            Response = Send();
            TimeSpan = StopWatch.ElapsedMilliseconds - start;
            lStatus.Text = "Time: " + TimeSpan + " ms";
            if (Response != null)
            {
                tbResponse.Text = Response;
            }
            else
            {
                tbResponse.Text = "Failed";
            }
        }

        private string Send()
        {
            if (!CheckCommandFormat())
            {
                AutoSend = false;
                MessageBox.Show("Command format error!");
                return null;
            }

            string command;
            if (tbCmdValue.Text == string.Empty)
            {
                command = "Read";
            }
            else
            {
                command = "Write";
            }

            long id;
            int priority;
            if (command.StartsWith("Read"))
            {
                priority = 2;
            }
            else if (command.StartsWith("Write"))
            {
                priority = 1;
            }
            else
            {
                return null;
            }
            id = PLC.SetCommand(command, tbCmdAddress.Text, tbCmdValue.Text, priority);
            string response = PLC.GetResponse(id);
            StringBuilder value = new StringBuilder();
            if (command == "Read" && response != null)
            {
                string[] tokens = response.Split(',');
                for (int i = 0; i < tokens.Length; i++)
                {
                    value.Append(Convert.ToInt16(tokens[i], 16));
                    if (i == tokens.Length - 1)
                    {
                        value.Append(Environment.NewLine);
                    }
                    else if ((i + 1) % 10 == 0)
                    {
                        value.Append(";" + Environment.NewLine);
                    }
                    else
                    {
                        value.Append(",");
                    }
                }
            }
            return "id(" + id + "): " + Environment.NewLine + value.ToString();
        }

        private bool CheckCommandFormat()
        {
            if (tbCmdAddress.Text == string.Empty)
            {
                return false;
            }
            else
            {
                string[] tokens = tbCmdAddress.Text.Split('.');
                if (tokens.Length != 3)
                {
                    return false;
                }
                else if (tokens[0] != "2" && tokens[0] != "4" && tokens[0] != "8")
                {
                    return false;
                }
                else if (!VCUtils.IsValidInteger(tokens[1], 0, 1999))
                {
                    return false;
                }
                else if (!VCUtils.IsValidInteger(tokens[2], 0, 1000))
                {
                    return false;
                }
            }

            if (tbCmdValue.Text == string.Empty)
            {
                return true;
            }
            else
            {
                string[] values = tbCmdValue.Text.Split(',');
                for (int i = 0; i < values.Length; i++)
                {
                    if (!VCUtils.IsValidInteger(values[i], -65536, 65535))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();

            openDialog.Filter = "txt files(*.txt)|*.txt";
            openDialog.FilterIndex = 1;
            openDialog.RestoreDirectory = true;

            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                tbAddrFile.Text = openDialog.FileName;
                UpdateCommandBox(openDialog.FileName);
            }
        }

        private void rbFromPLC_CheckedChanged(object sender, EventArgs e)
        {
            if (rbFromPLC.Checked)
            {
                tbAddrAddress.Enabled = true;
                tbAddrFile.Enabled = false;
                btnBrowse.Enabled = false;
            }
        }

        private void rbFromFile_CheckedChanged(object sender, EventArgs e)
        {
            if (rbFromFile.Checked)
            {
                tbAddrAddress.Enabled = false;
                tbAddrFile.Enabled = true;
                btnBrowse.Enabled = true;
            }
        }

        private void CommandBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            string key, value;
            key = CommandBox.SelectedItem.ToString();
            CommandMap.TryGetValue(key, out value);

            //string[] words;
            //words = value.Split('#');
            //if (words.Length == 2)
            //{
            //    tbCmdAddress.Text = words[0];
            //    tbCmdValue.Text = words[1];
            //}

            switch (key)
            {
                case "Get Chamber Vacuum":
                    lStatus.Text = PLC.GetChamberVacuum().ToString();
                    break;
                case "Open O2 Valve":
                    PLC.ChamberGasOn();
                    break;
                case "Close O2 Valve":
                    PLC.ChamberGasOff();
                    break;
            }
        }

        private void cbAuto_CheckedChanged(object sender, EventArgs e)
        {
            AutoSend = cbAuto.Checked;
        }

        private void numInterval_ValueChanged(object sender, EventArgs e)
        {
            if (MainTimer != null)
            {
                MainTimer.Interval = (int)numInterval.Value;
            }
        }
    }
}
