using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Threading;

using XtalLib;
using CoaterLib;

namespace AutoCoater
{
    public partial class XtalTest : Form
    {
        private readonly string CONFIG_FILE = "XtalConfig.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly int CHART_TIMER_INTERVAL = 250;
        private readonly int DATA_TIMER_INTERVAL = 250;

        private const string XTAL_CHART_TITLE = "Xtal Chart";
        private const string XAXIS_LABEL = "Time (s)";
        private const string YAXIS_LABEL = "Thickness (kÅ)";
        private const string RYAXIS_LABEL = "Rate (Å/s)";
        private const string SUBSET_LABEL0 = "Thickness";
        private const string SUBSET_LABEL1 = "Rate";
        private const int DATA_POINTS = 5000;

        private IXTC3S Xtal;
        private System.Diagnostics.Stopwatch XtalStopwatch;
        private System.Windows.Forms.Timer ChartTimer;
        private System.Timers.Timer DataTimer;
        private int iChartSyncPoint = -1;
        private int iDataSyncPoint = -1;
        private double dChartTimerTick;
        private double dThickness;
        private double dRate;

        public XtalTest()
        {
            InitializeComponent();

            InitializeChart();
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            
            cbCommandList.BeginUpdate();
            cbCommandList.Items.Add("STATUS_THICKNESS");
            cbCommandList.Items.Add("STATUS_RATE");
            cbCommandList.Items.Add("STATUS_LIFE");
            cbCommandList.Items.Add("REMOTE_START");
            cbCommandList.Items.Add("REMOTE_RESET");
            cbCommandList.Items.Add("REMOTE_STOP");
            cbCommandList.Items.Add("UPDATE_FINAL_THICKNESS");
            cbCommandList.Items.Add("UPDATE_DEPOSIT_RATE");
            cbCommandList.Items.Add("UPDATE_TOOL_FACTOR");
            cbCommandList.Items.Add("UPDATE_DENSITY");
            cbCommandList.Items.Add("UPDATE_ZRATIO");
            cbCommandList.EndUpdate();

            Xtal = new XTC3S(CONFIG_FILE, CONFIG_DELIMITER);
            XtalStopwatch = new System.Diagnostics.Stopwatch();
            ChartTimer = new System.Windows.Forms.Timer();
            ChartTimer.Interval = CHART_TIMER_INTERVAL;
            ChartTimer.Tick += ChartTimerHandler;
            DataTimer = new System.Timers.Timer();
            DataTimer.Interval = DATA_TIMER_INTERVAL;
            DataTimer.Elapsed += DataTimerHandler;
        }

        private void InitializeChart()
        {
            XtalChart.SetTitles(XTAL_CHART_TITLE, string.Empty);
            XtalChart.SetXAxisLabel(XAXIS_LABEL);
            XtalChart.SetXAxisRange(0.0, 60.0);

            XtalChart.ClearGraphs();
            XtalChart.SetDataPoints(DATA_POINTS);
            XtalChart.AddGraph();
            XtalChart.AddGraph(true);

            XtalChart.Graph(0).SetLegendColor(Color.Red);
            XtalChart.Graph(0).SetLegendLabel(SUBSET_LABEL0);
            XtalChart.Graph(0).SetYAxisColor(Color.Red);
            XtalChart.Graph(0).SetYAxisLabel(YAXIS_LABEL);
            XtalChart.Graph(0).SetYAxisRange(0.0, 3.0);

            XtalChart.Graph(1).SetLegendColor(Color.Green);
            XtalChart.Graph(1).SetLegendLabel(SUBSET_LABEL1);
            XtalChart.Graph(1).SetRYAxisColor(Color.Green);
            XtalChart.Graph(1).SetRYAxisLabel(RYAXIS_LABEL);
            XtalChart.Graph(1).SetRYAxisRange(0.0, 5.0);

            XtalChart.RePlot();
        }

        private void ChartTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iChartSyncPoint, 1, 0) != 0)
            {
                return;
            }

            dChartTimerTick = XtalStopwatch.ElapsedMilliseconds / 1000.0;
            XtalChart.Graph(0).AddData(dChartTimerTick, dThickness);
            XtalChart.Graph(1).AddData(dChartTimerTick, dRate);
            XtalChart.Refresh();

            iChartSyncPoint = 0;
        }

        private void DataTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (Interlocked.CompareExchange(ref iDataSyncPoint, 1, 0) != 0)
            {
                return;
            }

            dThickness = Xtal.GetThickness();
            dRate = Xtal.GetRate();

            iDataSyncPoint = 0;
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
            if (!IsConnected())
            {
                try
                {
                    if (Xtal == null)
                    {
                        Xtal = new XTC3S(CONFIG_FILE, CONFIG_DELIMITER);
                    }
                    Xtal.OpenXtal();
                }
                catch (Exception ex)
                {
                    tbLog.AppendText("Connect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("XtalTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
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
                try
                {
                    StopXtal();
                    Xtal.CloseXtal();
                    Xtal = null;
                }
                catch (Exception ex)
                {
                    tbLog.AppendText("Disconnect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("XtalTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void StartXtal()
        {
            dChartTimerTick = 0;
            InitializeChart();
            if (!ChartTimer.Enabled)
            {
                iChartSyncPoint = 0;
                XtalStopwatch.Restart();
                ChartTimer.Start();
            }

            Xtal.StartXtal();
            if (!DataTimer.Enabled)
            {
                iDataSyncPoint = 0;
                DataTimer.Start();
            }
        }

        private void ResetXtal()
        {
            StopXtal();
        }

        private void StopXtal()
        {
            if (DataTimer.Enabled)
            {
                DataTimer.Stop();
            }
            Xtal.StopXtal();

            if (ChartTimer.Enabled)
            {
                ChartTimer.Stop();
                XtalStopwatch.Reset();
            }
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "STATUS_RATE":
                        tbLog.AppendText("Rate: " + Xtal.GetRate() + Environment.NewLine);
                        break;
                    case "STATUS_THICKNESS":
                        tbLog.AppendText("Thickness: " + Xtal.GetThickness() + Environment.NewLine);
                        break;
                    case "STATUS_LIFE":
                        tbLog.AppendText("Life: " + Xtal.GetLife() + Environment.NewLine);
                        break;
                    case "REMOTE_START":
                        Xtal.StartXtal();
                        break;
                    case "REMOTE_STOP":
                        Xtal.StopXtal();
                        break;
                    case "REMOTE_RESET":
                        Xtal.StopXtal();
                        break;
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
                }
            }
            catch (Exception ex)
            {
                tbLog.AppendText("SendCommand(): " + ex.Message + Environment.NewLine);
                VCUtils.Log("XtalTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
            }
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

        private void btnStart_Click(object sender, EventArgs e)
        {
            StartXtal();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetXtal();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            StopXtal();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            SendCommand();
        }

        private void cbCommandList_SelectedIndexChanged(object sender, EventArgs e)
        {
            tbCommand.Text = cbCommandList.SelectedItem.ToString();
        }

        private void XtalTest_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }
    }
}
