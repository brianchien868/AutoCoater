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

using IonSrcLib;
using CoaterLib;

namespace AutoCoater
{
    public partial class IonSrcTest : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private readonly string CONFIG_FILE = "IonSrcConfig.txt";
        private readonly string IONSRC_FILE = "IonSrc.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly int IONSRC_TIMER_INTERVAL = 250;

        private const string IONSRC_CHART_TITLE = "IonSrc Chart";
        private const string XAXIS_LABEL = "Time (s)";
        private const string YAXIS_LABEL = "Ar Flow (sccm)";
        private const string RYAXIS_LABEL = "O2 Flow (sccm)";
        private const string SUBSET_LABEL0 = "Ar Flow";
        private const string SUBSET_LABEL1 = "O2 Flow";
        private const int DATA_POINTS = 5000;

        private KRI IonSrc;
        private System.Diagnostics.Stopwatch IonSrcStopwatch;
        private System.Windows.Forms.Timer IonSrcTimer;
        private int iSyncPoint = -1;
        private double dIonSrcTimerTick;

        public IonSrcTest()
        {
            InitializeComponent();

            InitializeChart();
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;

            cbCommandList.BeginUpdate();
            cbCommandList.Items.Add("SET_BEAM");
            cbCommandList.Items.Add("SET_GAS1_START_FLOW");
            cbCommandList.Items.Add("SET_GAS2_START_FLOW");
            cbCommandList.Items.Add("GET_GAS1_FLOW");
            cbCommandList.Items.Add("GET_GAS2_FLOW");
            cbCommandList.Items.Add("SET_ANODE_VOLTAGE");
            cbCommandList.Items.Add("SET_ANODE_CURRENT");
            cbCommandList.Items.Add("SET_EMI_CURRENT");
            cbCommandList.Items.Add("READ_ALL");
            //cbCommandList.Items.Add("READ_ALL_TARGET");
            cbCommandList.EndUpdate();

            //IonSrc = new MarkII(CONFIG_FILE, CONFIG_DELIMITER);
            IonSrc = new KRI(CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
            IonSrc.SetErrorHandler(HandleError);
            IonSrcStopwatch = new System.Diagnostics.Stopwatch();
            IonSrcTimer = new System.Windows.Forms.Timer();
            IonSrcTimer.Interval = IONSRC_TIMER_INTERVAL;
            IonSrcTimer.Tick += IonSrcTimerHandler;
        }

        private void InitializeChart()
        {
            IonSrcChart.SetTitles(IONSRC_CHART_TITLE, string.Empty);
            IonSrcChart.SetXAxisLabel(XAXIS_LABEL);
            IonSrcChart.SetXAxisRange(0.0, 60.0);

            IonSrcChart.ClearGraphs();
            IonSrcChart.SetDataPoints(DATA_POINTS);
            IonSrcChart.AddGraph();
            IonSrcChart.AddGraph(true);

            IonSrcChart.Graph(0).SetLegendColor(Color.Red);
            IonSrcChart.Graph(0).SetLegendLabel(SUBSET_LABEL0);
            IonSrcChart.Graph(0).SetYAxisColor(Color.Red);
            IonSrcChart.Graph(0).SetYAxisLabel(YAXIS_LABEL);
            IonSrcChart.Graph(0).SetYAxisRange(0.0, 50.0);

            IonSrcChart.Graph(1).SetLegendColor(Color.Green);
            IonSrcChart.Graph(1).SetLegendLabel(SUBSET_LABEL1);
            IonSrcChart.Graph(1).SetRYAxisColor(Color.Green);
            IonSrcChart.Graph(1).SetRYAxisLabel(RYAXIS_LABEL);
            IonSrcChart.Graph(1).SetRYAxisRange(0.0, 50.0);

            IonSrcChart.RePlot();
        }

        private void IonSrcTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            dIonSrcTimerTick = IonSrcStopwatch.ElapsedMilliseconds / 1000.0;
            double gas1Flow = IonSrc.GetGas1Flow();
            double gas2Flow = IonSrc.GetGas2Flow();
            IonSrcChart.Graph(0).AddData(dIonSrcTimerTick, gas1Flow);
            IonSrcChart.Graph(1).AddData(dIonSrcTimerTick, gas2Flow);
            IonSrcChart.Refresh();

            if (cbAutoRepeat.Checked)
            {
                SendCommand();
            }

            iSyncPoint = 0;
        }

        private bool IsConnected()
        {
            if (IonSrc != null && IonSrc.IsIonSrcOpen)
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
                    if (IonSrc == null)
                    {
                        //IonSrc = new MarkII(CONFIG_FILE, CONFIG_DELIMITER);
                        IonSrc = new KRI(CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
                        IonSrc.SetErrorHandler(HandleError);
                    }
                    IonSrc.OpenIonSrc();
                }
                catch (Exception ex)
                {
                    if (IonSrc.IsIonSrcOpen)
                    {
                        IonSrc.CloseIonSrc();
                    }
                    tbLog.AppendText("Connect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("IonSrcTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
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
                    StopIonSrc();
                    IonSrc.CloseIonSrc();
                    IonSrc = null;
                }
                catch (Exception ex)
                {
                    tbLog.AppendText("Disconnect(): " + ex.Message + Environment.NewLine);
                    VCUtils.Log("IonSrcTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.Enabled = false;
            btnStart.Enabled = false;
            btnReset.Enabled = false;
            btnStop.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void StartIonSrc()
        {
            dIonSrcTimerTick = 0;
            InitializeChart();
            if (!IonSrcTimer.Enabled)
            {
                iSyncPoint = 0;
                IonSrcStopwatch.Restart();
                IonSrcTimer.Start();
            }

            IonSrc.StartIonSrc();
        }

        private void ResetIonSrc()
        {
            StopIonSrc();
            Thread.Sleep(1000);
            StartIonSrc();
        }

        private void StopIonSrc()
        {
            IonSrc.StopIonSrc();

            if (IonSrcTimer.Enabled)
            {
                IonSrcTimer.Stop();
                IonSrcStopwatch.Reset();
            }
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    //case "SET_BEAM":
                    //    IonSrc.SetBeam(int.Parse(tbValue.Text));
                    //    break;
                    //case "SET_GAS1_START_FLOW":
                    //    IonSrc.SetGas1StartFlow(double.Parse(tbValue.Text));
                    //    break;
                    //case "SET_GAS2_START_FLOW":
                    //    IonSrc.SetGas2StartFlow(double.Parse(tbValue.Text));
                    //    break;
                    case "GET_GAS1_FLOW":
                        tbLog.AppendText("Gas1 Flow: " + IonSrc.GetGas1Flow() + Environment.NewLine);
                        break;
                    case "GET_GAS2_FLOW":
                        tbLog.AppendText("Gas2 Flow: " + IonSrc.GetGas2Flow() + Environment.NewLine);
                        break;
                    //case "SET_ANODE_VOLTAGE":
                    //    IonSrc.SetAnodeVoltage(double.Parse(tbValue.Text));
                    //    break;
                    //case "SET_ANODE_CURRENT":
                    //    IonSrc.SetAnodeCurrent(double.Parse(tbValue.Text));
                    //    break;
                    //case "SET_EMI_CURRENT":
                    //    IonSrc.SetEmissionCurrent(double.Parse(tbValue.Text));
                    //    break;
                    //case "READ_ALL":
                    //    tbLog.AppendText("Status: " + IonSrc.GetAllStatus() + Environment.NewLine);
                    //    break;
                    //case "READ_ALL_TARGET":
                    //    tbLog.AppendText("Target: " + IonSrc.ReadTargetState() + Environment.NewLine);
                    //    break;
                    default:
                        long startTime = IonSrcStopwatch.ElapsedMilliseconds;
                        long id = IonSrc.SetCommand(tbCommand.Text, tbValue.Text, 1);
                        string result = IonSrc.GetResponse(id);
                        long endTime = IonSrcStopwatch.ElapsedMilliseconds;
                        if (result != null)
                        {
                            lblInfo.Text = "ID:" + id + "(" + (endTime - startTime) + ") " + result;
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                tbLog.AppendText("SendCommand(): " + ex.Message + Environment.NewLine);
                VCUtils.Log("IonSrcTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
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
            StartIonSrc();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetIonSrc();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            StopIonSrc();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            SendCommand();
        }

        private void cbCommandList_SelectedIndexChanged(object sender, EventArgs e)
        {
            tbCommand.Text = cbCommandList.SelectedItem.ToString();
        }

        private void IonSrcTest_FormClosing(object sender, FormClosingEventArgs e)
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
            tbLog.AppendText("(" + code.ToString() + ") " +  message + Environment.NewLine);
        }
    }
}
