using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using System.Threading;

using Gigasoft.ProEssentials.Enums;

using CoaterLib;

namespace XtalLib
{
    public partial class MainForm : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private static readonly int TIMER_INTERVAL = 250;
        private static readonly string CONFIG_FILE = "XtalConfig.txt";
        private static readonly string CONFIG_DELIMITER = "=";

        private const int DATA_SUBSET = 2;
        private const string XAXIS_LABEL = "Time (s)";
        private const string YAXIS_LABEL = "Thickness (kÅ)";
        private const string RYAXIS_LABEL = "Rate (Å/s)";
        private const string SUBSET_LABEL0 = "Thickness";
        private const string SUBSET_LABEL1 = "Rate";
        private const int MAX_DATA_POINT = 5000;
        private const float NULL_DATA_VALUE = 0.0f;
        
        private XTC3S Xtal;
        private System.Windows.Forms.Timer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private int iSyncPoint = -1;
        private int iMainTimerTick = 0;

        public MainForm()
        {
            InitializeComponent();
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            InitPlot();

            Xtal = new XTC3S(CONFIG_FILE, CONFIG_DELIMITER);
            Xtal.SetErrorHandler(HandleError);
            VCUtils.SetLogFile("XtalLog.txt", DeviceType.Xtal);

            MainStopwatch = new System.Diagnostics.Stopwatch();
            MainTimer = new System.Windows.Forms.Timer();
            MainTimer.Interval = TIMER_INTERVAL;
            MainTimer.Tick += new EventHandler(MainTimerHandler);

            CommandBox.BeginUpdate();
            CommandBox.Items.Add("STATUS_RATE");
            CommandBox.Items.Add("STATUS_THICKNESS");
            CommandBox.Items.Add("STATUS_LIFE");
            CommandBox.Items.Add("STATUS_FREQUENCY");
            //CommandBox.Items.Add("REMOTE_START");
            //CommandBox.Items.Add("REMOTE_STOP");
            //CommandBox.Items.Add("REMOTE_RESET");
            //CommandBox.Items.Add("REMOTE_ZERO_THICK");
            //CommandBox.Items.Add("REMOTE_BEEP");
            CommandBox.Items.Add("UPDATE_DEPOSIT_RATE");
            CommandBox.Items.Add("UPDATE_FINAL_THICKNESS");
            CommandBox.Items.Add("UPDATE_TOOL_FACTOR");
            CommandBox.Items.Add("UPDATE_DENSITY");
            CommandBox.Items.Add("UPDATE_ZRATIO");
            CommandBox.EndUpdate();
        }

        private void InitPlot()
        {
            MainChart.PeLegend.SubsetLineTypes[0] = LineType.ThinSolid;
            MainChart.PeLegend.SubsetLineTypes[1] = LineType.ThinSolid;
            MainChart.PeLegend.SubsetColors[0] = Color.Red;
            MainChart.PeLegend.SubsetColors[1] = Color.Green;
            MainChart.PeData.Subsets = DATA_SUBSET;
            MainChart.PeData.Points = MAX_DATA_POINT;
            MainChart.PeData.NullDataValue = NULL_DATA_VALUE;
            MainChart.PeData.NullDataValueX = NULL_DATA_VALUE;

            MainChart.PeGrid.MultiAxesSubsets[0] = 2;
            MainChart.PeGrid.OverlapMultiAxes[0] = 2;

            MainChart.PeGrid.WorkingAxis = 0;
            MainChart.PePlot.RYAxisComparisonSubsets = 1;
            MainChart.PeString.YAxisLabel = YAXIS_LABEL;
            MainChart.PeString.RYAxisLabel = RYAXIS_LABEL;
            MainChart.PeColor.YAxis = Color.Red;
            MainChart.PeColor.RYAxis = Color.Green;
            MainChart.PeGrid.WorkingAxis = 0;

            MainChart.PeString.MainTitle = "Xtal Test";
            MainChart.PeString.SubTitle = string.Empty;
            MainChart.PeString.XAxisLabel = XAXIS_LABEL;
            MainChart.PeString.SubsetLabels[0] = SUBSET_LABEL0;
            MainChart.PeString.SubsetLabels[1] = SUBSET_LABEL1;

            MainChart.PeConfigure.RenderEngine = RenderEngine.GdiPlus;

            for (int i = 0; i < MAX_DATA_POINT; i++)
            {
                MainChart.PeData.X[0, i] = NULL_DATA_VALUE;
                MainChart.PeData.X[1, i] = NULL_DATA_VALUE;
                MainChart.PeData.Y[0, i] = NULL_DATA_VALUE;
                MainChart.PeData.Y[1, i] = NULL_DATA_VALUE;
            }

            MainChart.PeFunction.ReinitializeResetImage();
            MainChart.Refresh();
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            iMainTimerTick++;
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            float thickness = (float)Xtal.GetThickness();
            float rate = (float)Xtal.GetRate();

            MainChart.PeData.X[0, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            MainChart.PeData.X[1, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;

            MainChart.PeData.Y[0, iMainTimerTick] = thickness;
            MainChart.PeData.Y[1, iMainTimerTick] = rate;

            MainChart.Refresh();
            iSyncPoint = 0;
        }

        private bool IsConnected()
        {
            if (Xtal != null && Xtal.IsXtalOpen)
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
            iMainTimerTick = 0;
            InitPlot();
            if (!IsConnected())
            {
                try
                {
                    Xtal.OpenXtal();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Connect(): " + ex.Message);
                    tbMessage.AppendText("Connect(): " + ex.Message);
                    VCUtils.Log("Connect(): " + ex.ToString(), DeviceType.Xtal);
                    return;
                }
            }
            btnSend.Enabled = true;
            btnStart.Enabled = true;
            btnReset.Enabled = true;
            btnStop.Enabled = true;
            btnConnect.Text = "Disconnect";
        }

        private void Disconnect()
        {
            if (IsConnected())
            {
                Stop();
                Reset();
                // Wait for Stop() and Reset().
                System.Threading.Thread.Sleep(TIMER_INTERVAL);
                try
                {
                    Xtal.CloseXtal();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Disconnect(): " + ex.Message);
                    tbMessage.AppendText("Disconnect(): " + ex.Message);
                    VCUtils.Log("Disconnect(): " + ex.ToString(), DeviceType.Xtal);
                    return;
                }
            }
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void Send()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "STATUS_RATE":
                        lStatus.Text = "Received: " + Xtal.GetRate().ToString();
                        break;
                    case "STATUS_THICKNESS":
                        lStatus.Text = "Received: " + Xtal.GetThickness().ToString();
                        break;
                    case "STATUS_LIFE":
                        lStatus.Text = "Received: " + Xtal.GetLife().ToString();
                        break;
                    case "STATUS_FREQUENCY":
                        lStatus.Text = "Received: " + Xtal.GetFrequency().ToString();
                        break;
                    //case "REMOTE_START":
                    //    Xtal.RemoteStart();
                    //    break;
                    //case "REMOTE_STOP":
                    //    Xtal.RemoteStop();
                    //    break;
                    //case "REMOTE_RESET":
                    //    Xtal.RemoteReset();
                    //    break;
                    //case "REMOTE_ZERO_THICK":
                    //    Xtal.RemoteZeroThick();
                    //    break;
                    //case "REMOTE_BEEP":
                    //    Xtal.RemoteBeep();
                    //    break;
                    case "UPDATE_DEPOSIT_RATE":
                        Xtal.UpdateDepositRate(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_FINAL_THICKNESS":
                        Xtal.UpdateFinalThickness(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_TOOL_FACTOR":
                        Xtal.UpdateToolFactor(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_DENSITY":
                        Xtal.UpdateDensity(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_ZRATIO":
                        Xtal.UpdateZRatio(float.Parse(tbValue.Text));
                        break;
                    default:
                        lStatus.Text = "Received: " + Xtal.GetAllStatus();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Send(): " + ex.Message);
                tbMessage.AppendText("Send(): " + ex.Message);
                VCUtils.Log("Send(): " + ex.ToString(), DeviceType.Xtal);
            }
        }

        private void Start()
        {
            Xtal.StartXtal();
            if (!MainTimer.Enabled)
            {
                iSyncPoint = 0;
                MainStopwatch.Start();
                MainTimer.Start();
            }
        }

        private void Reset()
        {
            //
        }

        private void Stop()
        {
            if (MainTimer.Enabled)
            {
                MainTimer.Stop();
                MainStopwatch.Stop();
            }
            Xtal.StopXtal();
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
            tbMessage.AppendText(message);

            if (code is XtalErrorCode && (XtalErrorCode)code == XtalErrorCode.ConnectError)
            {
                Disconnect();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
            VCUtils.CloseLogFile(DeviceType.Xtal);
        }

        private void CommandBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            tbCommand.Text = CommandBox.SelectedItem.ToString();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            Send();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            Start();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            Stop();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            Reset();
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

        private void btnConfig_Click(object sender, EventArgs e)
        {
            new ConfigForm().Show();
        }

        private void btnReload_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void cbCheckData_CheckedChanged(object sender, EventArgs e)
        {
            //
        }
    }
}
