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

using PLCLib;
using CoaterLib;

namespace AutoCoater
{
    public partial class PLCTest : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private readonly string CONFIG_FILE = "PLCConfig.txt";
        private readonly string EGUN_FILE = "EGun.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly int PLC_TIMER_INTERVAL = 250;

        private const string MAIN_CHART_TITLE = "PLC Main Chart";
        private const string MAIN_XAXIS_LABEL = "Time (s)";
        private const string MAIN_YAXIS_LABEL = "Vacuum (Torr)";
        private const string MAIN_RYAXIS_LABEL = "Flow (sccm)";
        private const string MAIN_SUBSET_LABEL0 = "Vacuum";
        private const string MAIN_SUBSET_LABEL1 = "Flow";

        private const string SUB_CHART_TITLE = "PLC Sub Chart";
        private const string SUB_XAXIS_LABEL = "Time (s)";
        private const string SUB_YAXIS_LABEL = "Temperature (°C)";
        private const string SUB_RYAXIS_LABEL = "Power (watt)";
        private const string SUB_SUBSET_LABEL0 = "Temperature";
        private const string SUB_SUBSET_LABEL1 = "Power";

        private const int DATA_POINTS = 5000;

        private MicrexSX PLC;
        private System.Diagnostics.Stopwatch PLCStopwatch;
        private System.Windows.Forms.Timer PLCTimer;
        private int iSyncPoint = -1;
        private double dPLCTimerTick;

        public PLCTest()
        {
            InitializeComponent();

            InitializeChart();
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;

            cbCommandList.BeginUpdate();
            cbCommandList.Items.Add("GET_CHAMBER_VACUUM");
            cbCommandList.Items.Add("Masker 1 On");
            cbCommandList.Items.Add("Masker 1 Off");
            cbCommandList.EndUpdate();

            PLC = new MicrexSX(CONFIG_FILE, EGUN_FILE, CONFIG_DELIMITER);
            PLCStopwatch = new System.Diagnostics.Stopwatch();
            PLCTimer = new System.Windows.Forms.Timer();
            PLCTimer.Interval = PLC_TIMER_INTERVAL;
            PLCTimer.Tick += PLCTimerHandler;
        }

        private void InitializeChart()
        {
            MainChart.SetTitles(MAIN_CHART_TITLE, string.Empty);
            MainChart.SetXAxisLabel(MAIN_XAXIS_LABEL);
            MainChart.SetXAxisRange(0.0, 60.0);

            MainChart.ClearGraphs();
            MainChart.SetDataPoints(DATA_POINTS);
            MainChart.AddGraph();
            MainChart.AddGraph(true);

            MainChart.Graph(0).SetLegendColor(Color.Red);
            MainChart.Graph(0).SetLegendLabel(MAIN_SUBSET_LABEL0);
            MainChart.Graph(0).SetYAxisColor(Color.Red);
            MainChart.Graph(0).SetYAxisLabel(MAIN_YAXIS_LABEL);
            MainChart.Graph(0).SetYAxisRange(0.0, 3.0);

            MainChart.Graph(1).SetLegendColor(Color.Green);
            MainChart.Graph(1).SetLegendLabel(MAIN_SUBSET_LABEL1);
            MainChart.Graph(1).SetRYAxisColor(Color.Green);
            MainChart.Graph(1).SetRYAxisLabel(MAIN_RYAXIS_LABEL);
            MainChart.Graph(1).SetRYAxisRange(0.0, 5.0);

            MainChart.RePlot();

            SubChart.SetTitles(SUB_CHART_TITLE, string.Empty);
            SubChart.SetXAxisLabel(SUB_XAXIS_LABEL);
            SubChart.SetXAxisRange(0.0, 60.0);

            SubChart.ClearGraphs();
            SubChart.SetDataPoints(DATA_POINTS);
            SubChart.AddGraph();
            SubChart.AddGraph(true);

            SubChart.Graph(0).SetLegendColor(Color.Red);
            SubChart.Graph(0).SetLegendLabel(SUB_SUBSET_LABEL0);
            SubChart.Graph(0).SetYAxisColor(Color.Red);
            SubChart.Graph(0).SetYAxisLabel(SUB_YAXIS_LABEL);
            SubChart.Graph(0).SetYAxisRange(0.0, 3.0);

            SubChart.Graph(1).SetLegendColor(Color.Green);
            SubChart.Graph(1).SetLegendLabel(SUB_SUBSET_LABEL1);
            SubChart.Graph(1).SetRYAxisColor(Color.Green);
            SubChart.Graph(1).SetRYAxisLabel(SUB_RYAXIS_LABEL);
            SubChart.Graph(1).SetRYAxisRange(0.0, 5.0);

            SubChart.RePlot();
        }

        private void PLCTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            dPLCTimerTick = PLCStopwatch.ElapsedMilliseconds / 1000.0;
            double vacuum = PLC.GetChamberVacuum();
            //double flow = PLC.GetChamberGasFlow();
            MainChart.Graph(0).AddData(dPLCTimerTick, vacuum);
            //MainChart.Graph(1).AddData(dPLCTimerTick, flow);
            MainChart.Refresh();

            iSyncPoint = 0;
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
                    if (PLC == null)
                    {
                        PLC = new MicrexSX(CONFIG_FILE, EGUN_FILE, CONFIG_DELIMITER);
                    }
                    PLC.OpenPLC();
                }
                catch (Exception ex)
                {
                    tbLog.AppendText("Connect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("PLCTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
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
                    StopPLC();
                    ResetPLC();
                    PLC.ClosePLC();
                    PLC = null;
                }
                catch (Exception ex)
                {
                    tbLog.AppendText("Disconnect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("PLCTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void StartPLC()
        {
            dPLCTimerTick = 0;
            InitializeChart();
            if (!PLCTimer.Enabled)
            {
                iSyncPoint = 0;
                PLCStopwatch.Restart();
                PLCTimer.Start();
            }
        }

        private void ResetPLC()
        {
            // TODO
        }

        private void StopPLC()
        {
            if (PLCTimer.Enabled)
            {
                PLCTimer.Stop();
                PLCStopwatch.Reset();
            }
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "GET_CHAMBER_VACUUM":
                        tbLog.AppendText("Vacuum: " + PLC.GetChamberVacuum() + Environment.NewLine);
                        break;
                    case "Masker 1 On":
                        PLC.Masker1On();
                        break;
                    case "Masker 1 Off":
                        PLC.Masker1Off();
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                tbLog.AppendText("SendCommand(): " + ex.Message + Environment.NewLine);
                VCUtils.Log("PLCTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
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
            StartPLC();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetPLC();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            StopPLC();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            SendCommand();
        }

        private void cbCommandList_SelectedIndexChanged(object sender, EventArgs e)
        {
            tbCommand.Text = cbCommandList.SelectedItem.ToString();
        }

        private void PLCTest_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }

        private void HandleError(Enum code, string message)
        {
            if (tbLog.InvokeRequired)
            {
                ErrorHandlerCallback callback = new ErrorHandlerCallback(SetErrorMessage);
                Invoke(callback, new object[] { code, message });
            }
            else
            {
                SetErrorMessage(code, message);
            }
        }

        private void SetErrorMessage(Enum code, string message)
        {
            tbLog.AppendText("(" + code.ToString() + ") " + message + Environment.NewLine);
        }
    }
}
