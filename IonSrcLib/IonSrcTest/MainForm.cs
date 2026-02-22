using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using CoaterLib;
using Gigasoft.ProEssentials.Enums;

namespace IonSrcLib
{
    public partial class MainForm : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private const int CURRENT_DATA_SUBSET = 4;
        private const int FLOW_DATA_SUBSET = 2;
        private const int MAX_DATA_POINT = 5000;
        private const float NULL_DATA_VALUE = -9999;
        private const int TIMER_INTERVAL = 500;
        private const string CONFIG_FILE = "IonSrcConfig.txt";
        private const string CONFIG_DELIMITER = "=";

        //private string[] RAStatus;
        //private string[] RTStatus;
        private long CommandID;
        //private long TargetID;
        private string Status = string.Empty;
        private BackgroundWorker Worker;

        private MarkII IonSrc;
        //private System.Windows.Forms.Timer MainTimer;
        //private int iMainTimerTick;

        public MainForm()
        {
            InitializeComponent();
            btnSend.Enabled = false;
            InitPlot();

            Worker = new BackgroundWorker();
            Worker.DoWork += new DoWorkEventHandler(UpdateStatus);

            IonSrc = new MarkII(CONFIG_FILE, CONFIG_DELIMITER);
            IonSrc.SetErrorHandler(HandleError);
            VCUtils.SetLogFile("IonSrcLog.txt", DeviceType.IonSrc);

            //iMainTimerTick = 0;
            //MainTimer = new System.Windows.Forms.Timer();
            //MainTimer.Interval = TIMER_INTERVAL;
            //MainTimer.Tick += new EventHandler(MainTimerHandler);

            CommandBox.BeginUpdate();
            CommandBox.Items.Add("READ_ACTUAL_STATE");
            CommandBox.Items.Add("READ_TARGET_STATE");
            CommandBox.Items.Add("SET_CONTROL_MODE");
            CommandBox.Items.Add("SET_BEAM");
            CommandBox.Items.Add("SET_ANODE_VOLTAGE");
            CommandBox.Items.Add("SET_ANODE_CURRENT");
            //CommandBox.Items.Add("SET_CATHODE_CURRENT_LIMIT");
            CommandBox.Items.Add("SET_EMISSION_CURRENT");
            //CommandBox.Items.Add("SET_NEUTRALIZER_CURRENT");
            //CommandBox.Items.Add("SET_GAS1_ACTIVE");
            //CommandBox.Items.Add("SET_GAS1_MASTER");
            //CommandBox.Items.Add("SET_GAS1_PROPORTION");
            CommandBox.Items.Add("SET_GAS1_START_FLOW");
            //CommandBox.Items.Add("SET_GAS2_ACTIVE");
            //CommandBox.Items.Add("SET_GAS2_MASTER");
            //CommandBox.Items.Add("SET_GAS2_PROPORTION");
            CommandBox.Items.Add("SET_GAS2_START_FLOW");
            CommandBox.EndUpdate();
        }

        private void InitPlot()
        {
            // Current chart
            CurrentChart.PeLegend.SubsetLineTypes[0] = LineType.ThinSolid;
            CurrentChart.PeLegend.SubsetLineTypes[1] = LineType.ThinSolid;
            CurrentChart.PeLegend.SubsetLineTypes[2] = LineType.ThinSolid;
            CurrentChart.PeLegend.SubsetLineTypes[3] = LineType.ThinSolid;
            CurrentChart.PeLegend.SubsetColors[0] = Color.Blue;
            CurrentChart.PeLegend.SubsetColors[1] = Color.Green;
            CurrentChart.PeLegend.SubsetColors[2] = Color.Red;
            CurrentChart.PeLegend.SubsetColors[3] = Color.Orange;
            CurrentChart.PeData.Subsets = CURRENT_DATA_SUBSET;
            CurrentChart.PeData.Points = MAX_DATA_POINT;
            CurrentChart.PeData.NullDataValue = NULL_DATA_VALUE;
            CurrentChart.PeData.NullDataValueX = NULL_DATA_VALUE;
            CurrentChart.PeString.MainTitle = "Current Chart";
            CurrentChart.PeString.SubTitle = "";
            CurrentChart.PeString.XAxisLabel = "Time (s)";
            CurrentChart.PeString.YAxisLabel = "Current (A)";
            CurrentChart.PeString.RYAxisLabel = "Current (mA)";
            CurrentChart.PeString.SubsetLabels[0] = "Anode";
            CurrentChart.PeString.SubsetLabels[1] = "Cathode";
            CurrentChart.PeString.SubsetLabels[2] = "Emission";
            CurrentChart.PeString.SubsetLabels[3] = "Neutralizer";
            CurrentChart.PeGrid.Configure.ManualScaleControlX = ManualScaleControl.MinMax;
            CurrentChart.PeGrid.Configure.ManualMinX = 0.0;
            CurrentChart.PeGrid.Configure.ManualMaxX = 20.0;
            CurrentChart.PeGrid.Configure.ManualScaleControlY = ManualScaleControl.MinMax;
            CurrentChart.PeGrid.Configure.ManualMinY = 0.0;
            CurrentChart.PeGrid.Configure.ManualMaxY = 30.0;
            CurrentChart.PeGrid.Configure.ManualScaleControlRY = ManualScaleControl.MinMax;
            CurrentChart.PeGrid.Configure.ManualMinRY = 0.0;
            CurrentChart.PeGrid.Configure.ManualMaxRY = 500.0;

            CurrentChart.PePlot.RYAxisComparisonSubsets = 1;
            CurrentChart.PeConfigure.RenderEngine = RenderEngine.Direct2D;

            CurrentChart.PeData.X[0, 0] = 0.0f;
            CurrentChart.PeData.X[1, 0] = 0.0f;
            CurrentChart.PeData.X[2, 0] = 0.0f;
            CurrentChart.PeData.X[3, 0] = 0.0f;
            CurrentChart.PeData.Y[0, 0] = 0.0f;
            CurrentChart.PeData.Y[1, 0] = 0.0f;
            CurrentChart.PeData.Y[2, 0] = 0.0f;
            CurrentChart.PeData.Y[3, 0] = 0.0f;
            for (int i = 1; i < MAX_DATA_POINT; i++)
            {
                CurrentChart.PeData.X[0, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.X[1, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.X[2, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.X[3, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.Y[0, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.Y[1, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.Y[2, i] = NULL_DATA_VALUE;
                CurrentChart.PeData.Y[3, i] = NULL_DATA_VALUE;
            }

            CurrentChart.PeFunction.ReinitializeResetImage();
            CurrentChart.Refresh();

            // Flow chart
            FlowChart.PeLegend.SubsetLineTypes[0] = LineType.ThinSolid;
            FlowChart.PeLegend.SubsetLineTypes[1] = LineType.ThinSolid;
            FlowChart.PeLegend.SubsetColors[0] = Color.Blue;
            FlowChart.PeLegend.SubsetColors[1] = Color.Green;
            FlowChart.PeData.Subsets = FLOW_DATA_SUBSET;
            FlowChart.PeData.Points = MAX_DATA_POINT;
            FlowChart.PeData.NullDataValue = NULL_DATA_VALUE;
            FlowChart.PeData.NullDataValueX = NULL_DATA_VALUE;
            FlowChart.PeString.MainTitle = "Flow Chart";
            FlowChart.PeString.SubTitle = "";
            FlowChart.PeString.XAxisLabel = "Time (s)";
            FlowChart.PeString.YAxisLabel = "Flow (sccm)";
            FlowChart.PeString.RYAxisLabel = "Flow (sccm)";
            FlowChart.PeString.SubsetLabels[0] = "Gas 1";
            FlowChart.PeString.SubsetLabels[1] = "Gas 2";
            FlowChart.PeGrid.Configure.ManualScaleControlX = ManualScaleControl.MinMax;
            FlowChart.PeGrid.Configure.ManualMinX = 0.0;
            FlowChart.PeGrid.Configure.ManualMaxX = 20.0;
            FlowChart.PeGrid.Configure.ManualScaleControlY = ManualScaleControl.MinMax;
            FlowChart.PeGrid.Configure.ManualMinY = 0.0;
            FlowChart.PeGrid.Configure.ManualMaxY = 100.0;
            FlowChart.PeGrid.Configure.ManualScaleControlRY = ManualScaleControl.MinMax;
            FlowChart.PeGrid.Configure.ManualMinRY = 0.0;
            FlowChart.PeGrid.Configure.ManualMaxRY = 100.0;

            FlowChart.PePlot.RYAxisComparisonSubsets = 1;
            FlowChart.PeConfigure.RenderEngine = RenderEngine.Direct2D;

            FlowChart.PeData.X[0, 0] = 0.0f;
            FlowChart.PeData.X[1, 0] = 0.0f;
            FlowChart.PeData.Y[0, 0] = 0.0f;
            FlowChart.PeData.Y[1, 0] = 0.0f;
            for (int i = 1; i < MAX_DATA_POINT; i++)
            {
                FlowChart.PeData.X[0, i] = NULL_DATA_VALUE;
                FlowChart.PeData.X[1, i] = NULL_DATA_VALUE;
                FlowChart.PeData.Y[0, i] = NULL_DATA_VALUE;
                FlowChart.PeData.Y[1, i] = NULL_DATA_VALUE;
            }

            FlowChart.PeFunction.ReinitializeResetImage();
            FlowChart.Refresh();
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            //if (CommandID != 0 && !Worker.IsBusy)
            //{
            //    Worker.RunWorkerAsync();
            //}
            //lStatus.Text = Status;

            //string ra = IonSrc.GetAllStatus();
            //if (ra != null)
            //{
            //    RAStatus = ra.Split(',');
            //}
            //if (RAStatus == null)
            //{
            //    return;
            //}

            //string rt = null;
            //if (rt != null)
            //{
            //    RTStatus = rt.Split(',');
            //}

            //if (RAStatus[0] == "3")
            //{
            //    btnBeam.Text = "Beam Off";
            //    tbAnodeVoltage.Text = RAStatus[1];
            //    tbAnodeCurrent.Text = RAStatus[2];
            //    tbGas1Flow.Text = RAStatus[3];
            //    tbGas2Flow.Text = RAStatus[4];
            //    tbFilamentCurrent.Text = RAStatus[5];
            //    tbEmisCurrent.Text = RAStatus[6];
            //    tbNeutCurrent.Text = RAStatus[7];
            //}
            //else
            //{
            //    //btnBeam.Text = "Beam On";
            //    //tbEmisCurrent.Text = "";
            //    //tbAnodeVoltage.Text = RTStatus[0];
            //    //tbAnodeCurrent.Text = RTStatus[1];
            //    //tbGas1Flow.Text = RTStatus[2];
            //    //tbGas2Flow.Text = RTStatus[5];
            //    //tbFilamentCurrent.Text = RTStatus[8];
            //    //tbNeutCurrent.Text = RTStatus[10];
            //}

            //if (btnBeam.Text == "Beam Off")
            //{
            //    UpdatePlot(RAStatus);
            //}
        }

        private void UpdateStatus(object sender, DoWorkEventArgs e)
        {
            //Status = IonSrc.GetResponse(CommandID);
            CommandID = 0;
        }

        private void UpdatePlot(string[] status)
        {
            //iMainTimerTick++;
            //CurrentChart.PeGrid.Configure.ManualMaxX = (MainTimer.Interval * 0.001f) * iMainTimerTick + 10.0;
            //FlowChart.PeGrid.Configure.ManualMaxX = (MainTimer.Interval * 0.001f) * iMainTimerTick + 10.0;

            //CurrentChart.PeData.X[0, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //CurrentChart.PeData.X[1, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //CurrentChart.PeData.X[2, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //CurrentChart.PeData.X[3, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //CurrentChart.PeData.Y[0, iMainTimerTick] = float.Parse(status[2]);
            //CurrentChart.PeData.Y[1, iMainTimerTick] = float.Parse(status[5]);
            //CurrentChart.PeData.Y[2, iMainTimerTick] = float.Parse(status[6]);
            //CurrentChart.PeData.Y[3, iMainTimerTick] = float.Parse(status[7]);

            //CurrentChart.PeFunction.ReinitializeResetImage();
            //CurrentChart.Refresh();

            //FlowChart.PeData.X[0, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //FlowChart.PeData.X[1, iMainTimerTick] = (MainTimer.Interval * 0.001f) * iMainTimerTick;
            //FlowChart.PeData.Y[0, iMainTimerTick] = float.Parse(status[3]);
            //FlowChart.PeData.Y[1, iMainTimerTick] = float.Parse(status[4]);

            //FlowChart.PeFunction.ReinitializeResetImage();
            //FlowChart.Refresh();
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
            //iMainTimerTick = 0;
            InitPlot();
            try
            {
                IonSrc.OpenIonSrc();
                //TargetID = IonSrc.ReadTargetState();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connect(): " + ex.Message);
                VCUtils.Log("Connect(): " + ex.ToString(), DeviceType.IonSrc);
                return;
            }

            btnSend.Enabled = true;
            btnBeam.Enabled = true;
            btnConnect.Text = "Disconnect";
            //MainTimer.Start();
        }

        private void Disconnect()
        {
            try
            {
                //MainTimer.Stop();
                IonSrc.CloseIonSrc();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Disconnect(): " + ex.Message);
                VCUtils.Log("Disconnect(): " + ex.ToString(), DeviceType.IonSrc);
                return;
            }

            btnSend.Enabled = false;
            btnBeam.Enabled = false;
            btnConnect.Text = "Connect";
        }

        private void Send()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    //case "READ_ACTUAL_STATE":
                    //    CommandID = IonSrc.ReadActualState();
                    //    break;
                    //case "READ_TARGET_STATE":
                    //    CommandID = IonSrc.ReadTargetState();
                    //    break;
                    case "SET_CONTROL_MODE":
                        IonSrc.SetControlMode(int.Parse(tbValue.Text));
                        break;
                    //case "SET_BEAM":
                    //    IonSrc.SetBeam(int.Parse(tbValue.Text));
                    //    break;
                    case "SET_ANODE_VOLTAGE":
                        if (VCUtils.IsValidInteger(tbValue.Text, 0, 300))
                        {
                            IonSrc.SetAnodeVoltage(int.Parse(tbValue.Text));
                            //TargetID = IonSrc.ReadTargetState();
                        }
                        else
                        {
                            MessageBox.Show("請輸入 0 到 300 之間的整數！");
                            tbValue.Text = "";
                            tbValue.Focus();
                        }
                        break;
                    case "SET_ANODE_CURRENT":
                        if (VCUtils.IsValidNumber(tbValue.Text, 0.0, 10.0))
                        {
                            IonSrc.SetAnodeCurrent(double.Parse(tbValue.Text));
                            //TargetID = IonSrc.ReadTargetState();
                        }
                        else
                        {
                            MessageBox.Show("請輸入 0 到 10 之間的數值！");
                            tbValue.Text = "";
                            tbValue.Focus();
                        }
                        break;
                    //case "SET_CATHODE_CURRENT_LIMIT":
                    //    if (VCUtils.IsValidNumber(tbValue.Text, 0.0, 25.0))
                    //    {
                    //        IonSrc.SetCathodeCurrentLimit(double.Parse(tbValue.Text));
                    //        //TargetID = IonSrc.ReadTargetState();
                    //    }
                    //    else
                    //    {
                    //        MessageBox.Show("請輸入 0 到 25 之間的數值！");
                    //        tbValue.Text = "";
                    //        tbValue.Focus();
                    //    }
                    //    break;
                    case "SET_EMISSION_CURRENT":
                        if (VCUtils.IsValidNumber(tbValue.Text, 0.0, 12.5))
                        {
                            IonSrc.SetEmissionCurrent(double.Parse(tbValue.Text));
                            //TargetID = IonSrc.ReadTargetState();
                        }
                        else
                        {
                            MessageBox.Show("請輸入 0 到 12.5 之間的數值！");
                            tbValue.Text = "";
                            tbValue.Focus();
                        }
                        break;
                    //case "SET_NEUTRALIZER_CURRENT":
                    //    if (VCUtils.IsValidInteger(tbValue.Text, -5000, 9999))
                    //    {
                    //        IonSrc.SetNeutralizerCurrent(int.Parse(tbValue.Text));
                    //        //TargetID = IonSrc.ReadTargetState();
                    //    }
                    //    else
                    //    {
                    //        MessageBox.Show("請輸入 -5000 到 9999 之間的整數！");
                    //        tbValue.Text = "";
                    //        tbValue.Focus();
                    //    }
                    //    break;
                    //case "SET_GAS1_ACTIVE":
                    //    IonSrc.SetGas1Active(int.Parse(tbValue.Text));
                    //    break;
                    //case "SET_GAS1_MASTER":
                    //    IonSrc.SetGas1Master();
                    //    break;
                    //case "SET_GAS1_PROPORTION":
                    //    if (VCUtils.IsValidInteger(tbValue.Text, 0, 1000))
                    //    {
                    //        IonSrc.SetGas1Proportion(int.Parse(tbValue.Text));
                    //        //TargetID = IonSrc.ReadTargetState();
                    //    }
                    //    else
                    //    {
                    //        MessageBox.Show("請輸入 0 到 1000 之間的整數！");
                    //        tbValue.Text = "";
                    //        tbValue.Focus();
                    //    }
                    //    break;
                    case "SET_GAS1_START_FLOW":
                        //if (VCUtils.IsValidNumber(tbValue.Text, 0.0, IonSrc.GetGas1FlowLimit()))
                        //{
                        //    IonSrc.SetGas1StartFlow(double.Parse(tbValue.Text));
                        //    //TargetID = IonSrc.ReadTargetState();
                        //}
                        //else
                        //{
                        //    MessageBox.Show("請輸入 0 到 " + IonSrc.GetGas1FlowLimit() + " 之間的整數！");
                        //    tbValue.Text = "";
                        //    tbValue.Focus();
                        //}
                        IonSrc.SetGas1StartFlow(int.Parse(tbValue.Text));
                        break;
                    //case "SET_GAS2_ACTIVE":
                    //    IonSrc.SetGas2Active(int.Parse(tbValue.Text));
                    //    break;
                    //case "SET_GAS2_MASTER":
                    //    IonSrc.SetGas2Master();
                    //    break;
                    //case "SET_GAS2_PROPORTION":
                    //    if (VCUtils.IsValidInteger(tbValue.Text, 0, 1000))
                    //    {
                    //        IonSrc.SetGas2Proportion(int.Parse(tbValue.Text));
                    //        //TargetID = IonSrc.ReadTargetState();
                    //    }
                    //    else
                    //    {
                    //        MessageBox.Show("請輸入 0 到 1000 之間的整數！");
                    //        tbValue.Text = "";
                    //        tbValue.Focus();
                    //    }
                    //    break;
                    case "SET_GAS2_START_FLOW":
                        //if (VCUtils.IsValidNumber(tbValue.Text, 0.0, IonSrc.GetGas2FlowLimit()))
                        //{
                        //    IonSrc.SetGas2StartFlow(double.Parse(tbValue.Text));
                        //    //TargetID = IonSrc.ReadTargetState();
                        //}
                        //else
                        //{
                        //    MessageBox.Show("請輸入 0 到 " + IonSrc.GetGas2FlowLimit() + " 之間的整數！");
                        //    tbValue.Text = "";
                        //    tbValue.Focus();
                        //}
                        IonSrc.SetGas2StartFlow(int.Parse(tbValue.Text));
                        break;
                    default:
                        CommandID = IonSrc.SetCommand(tbCommand.Text, tbValue.Text, 2);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Send(): " + ex.Message);
                VCUtils.Log("Send(): " + ex.ToString(), DeviceType.IonSrc);
            }
        }

        private void HandleError(Enum code, string message)
        {
            if (this.InvokeRequired)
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
            lStatus.Text = message;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
            VCUtils.CloseLogFile(DeviceType.IonSrc);
        }

        private void CommandBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            tbCommand.Text = CommandBox.SelectedItem.ToString();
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
            Send();
        }

        private void btnConfig_Click(object sender, EventArgs e)
        {
            new ConfigForm().Show();
        }

        private void btnReload_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void btnBeam_Click(object sender, EventArgs e)
        {
            if (btnBeam.Text == "Beam On")
            {
                IonSrc.StartIonSrc();
            }
            else if (btnBeam.Text == "Beam Off")
            {
                IonSrc.StopIonSrc();
            }
        }
    }
}
