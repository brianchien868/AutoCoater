using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using System.Threading;
using System.IO;

using CoaterLib;
//using Gigasoft.ProEssentials.Enums;

namespace AutoCoater
{
    public partial class MainForm : Form
    {
        delegate void ErrorHandlerCallback(Enum code, string message);

        private static readonly int UI_TIMER_INTERVAL = 250;
        //private static readonly int WAIT_INTERVAL = 50;
        //private static readonly int MAX_TRY_TIMES = 5;
        
        private static readonly int MAX_DATA_POINT = 5000;

        private static readonly string MAIN_CHART_TITLE = "厚度, 速率, 功率對時間曲線";
        private static readonly string MAIN_CHART_XAXIS_LABEL = "Time (mm:ss)";
        private static readonly string MAIN_CHART_YAXIS_LABEL = "Thickness (kÅ)";
        private static readonly string MAIN_CHART_RYAXIS_LABEL = "Rate (Å/s)";
        private static readonly string MAIN_CHART_RYAXIS2_LABEL = "Power";
        private static readonly string MAIN_CHART_SUBSET_LABEL0 = "厚度";
        private static readonly string MAIN_CHART_SUBSET_LABEL1 = "速率";
        private static readonly string MAIN_CHART_SUBSET_LABEL2 = "功率";

        private static readonly string SUB_CHART_TITLE = "真空度, 離子源, MFC, 溫度";
        private static readonly string SUB_CHART_XAXIS_LABEL = "Time (mm:ss)";
        private static readonly string SUB_CHART_YAXIS_LABEL = "真空度 (Torr)";
        private static readonly string SUB_CHART_RYAXIS_LABEL = "氣體流量 (sccm)";
        private static readonly string SUB_CHART_RYAXIS2_LABEL = "氣體流量 (sccm)";
        private static readonly string SUB_CHART_RYAXIS3_LABEL = "溫度 (°C)";
        private static readonly string SUB_CHART_SUBSET_LABEL0 = "真空度";
        private static readonly string SUB_CHART_SUBSET_LABEL1 = "離子源";
        private static readonly string SUB_CHART_SUBSET_LABEL2 = "MFC";
        private static readonly string SUB_CHART_SUBSET_LABEL3 = "溫度";

        private System.Diagnostics.Stopwatch ChartStopwatch;
        private System.Windows.Forms.Timer UITimer;
        private int iSyncPoint = 0;
        private MainProcess Process;

        private string sDepositFileName = string.Empty;

        private ProcessState ProcessCurrentState = ProcessState.Initial;
        private string ProcessCurrentStep = string.Empty;
        private PLCLib.PLCState PLCCurrentState = PLCLib.PLCState.Close;
        private XtalLib.XtalState XtalCurrentState = XtalLib.XtalState.Close;
        private IonSrcLib.IonSrcState IonSrcCurrentState = IonSrcLib.IonSrcState.Close;
        private List<string> StepList;

        private bool OpenCheckPumpTime = false;
        private bool OpenEGunPower = false;
        private bool ResetChart = false;

        public MainForm()
        {
            InitializeComponent();
            Resource.SetLocale(Locale.zh_CN);
            InitText();

            StepList = new List<string>();
            
            ChartStopwatch = new System.Diagnostics.Stopwatch();
            UITimer = new System.Windows.Forms.Timer();
            UITimer.Interval = UI_TIMER_INTERVAL;
            UITimer.Tick += new EventHandler(UITimerHandler);
        }

        private void InitText()
        {
            fileMenu.Text = Resource.TextString.menu_file;
            fileNewMenu.Text = Resource.TextString.menu_file_new;
            fileOpenMenu.Text = Resource.TextString.menu_file_open;
            fileCloseMenu.Text = Resource.TextString.menu_file_close;
            fileExitMenu.Text = Resource.TextString.menu_file_exit;
        }

        private void InitializeChart()
        {
            // Main chart.
            MainChart.SetTitles(MAIN_CHART_TITLE, string.Empty);
            MainChart.SetXAxisLabel(MAIN_CHART_XAXIS_LABEL);
            MainChart.SetXAxisRange(0.0, 180.0);

            MainChart.ClearGraphs();
            MainChart.SetDataPoints(MAX_DATA_POINT);
            MainChart.AddGraph();
            MainChart.AddGraph(true);
            MainChart.AddGraph(true);

            MainChart.Graph(0).SetLegendColor(Color.Red);
            MainChart.Graph(0).SetLegendLabel(MAIN_CHART_SUBSET_LABEL0);
            MainChart.Graph(0).SetYAxisColor(Color.Red);
            MainChart.Graph(0).SetYAxisLabel(MAIN_CHART_YAXIS_LABEL);
            MainChart.Graph(0).SetYAxisRange(0.0, 2.5);

            MainChart.Graph(1).SetLegendColor(Color.Green);
            MainChart.Graph(1).SetLegendLabel(MAIN_CHART_SUBSET_LABEL1);
            MainChart.Graph(1).SetRYAxisColor(Color.Green);
            MainChart.Graph(1).SetRYAxisLabel(MAIN_CHART_RYAXIS_LABEL);
            MainChart.Graph(1).SetRYAxisRange(0.0, 5.0);

            MainChart.Graph(2).SetLegendColor(Color.Blue);
            MainChart.Graph(2).SetLegendLabel(MAIN_CHART_SUBSET_LABEL2);
            MainChart.Graph(2).SetRYAxisColor(Color.Blue);
            MainChart.Graph(2).SetRYAxisLabel(MAIN_CHART_RYAXIS2_LABEL);
            MainChart.Graph(2).SetRYAxisRange(0.0, 5.0);

            MainChart.RePlot();

            // Sub chart.
            SubChart.SetTitles(SUB_CHART_TITLE, string.Empty);
            SubChart.SetXAxisLabel(SUB_CHART_XAXIS_LABEL);
            SubChart.SetXAxisRange(0.0, 180.0);

            SubChart.ClearGraphs();
            SubChart.SetDataPoints(MAX_DATA_POINT);
            SubChart.AddGraph();
            SubChart.AddGraph(true);
            SubChart.AddGraph(true);
            SubChart.AddGraph();

            SubChart.Graph(0).SetLegendColor(Color.Red);
            SubChart.Graph(0).SetLegendLabel(SUB_CHART_SUBSET_LABEL0);
            SubChart.Graph(0).SetYAxisColor(Color.Red);
            SubChart.Graph(0).SetYAxisLabel(SUB_CHART_YAXIS_LABEL);
            SubChart.Graph(0).SetYAxisRange(0.0, 10.0);

            SubChart.Graph(1).SetLegendColor(Color.Green);
            SubChart.Graph(1).SetLegendLabel(SUB_CHART_SUBSET_LABEL1);
            SubChart.Graph(1).SetRYAxisColor(Color.Green);
            SubChart.Graph(1).SetRYAxisLabel(SUB_CHART_RYAXIS_LABEL);
            SubChart.Graph(1).SetRYAxisRange(0.0, 100.0);

            SubChart.Graph(2).SetLegendColor(Color.Blue);
            SubChart.Graph(2).SetLegendLabel(SUB_CHART_SUBSET_LABEL2);
            SubChart.Graph(2).SetRYAxisColor(Color.Blue);
            SubChart.Graph(2).SetRYAxisLabel(SUB_CHART_RYAXIS2_LABEL);
            SubChart.Graph(2).SetRYAxisRange(0.0, 100.0);

            SubChart.Graph(3).SetLegendColor(Color.Orange);
            SubChart.Graph(3).SetLegendLabel(SUB_CHART_SUBSET_LABEL3);
            SubChart.Graph(3).SetYAxisColor(Color.Orange);
            SubChart.Graph(3).SetYAxisLabel(SUB_CHART_RYAXIS3_LABEL);
            SubChart.Graph(3).SetYAxisRange(0.0, 200.0);

            SubChart.RePlot();
        }

        private void UITimerHandler(object sender, EventArgs e)
        {
            // Skip if another event handler is running.
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            StringBuilder state = new StringBuilder();
            state.Append(ProcessCurrentState + Environment.NewLine);
            state.Append("PLC: " + PLCCurrentState + Environment.NewLine);
            state.Append("Xtal: " + XtalCurrentState + Environment.NewLine);
            state.Append("IonSrc: " + IonSrcCurrentState + Environment.NewLine);
            tbStatus.Text = state.ToString();

            if (OpenCheckPumpTime)
            {
                CheckPumpTime checker = new CheckPumpTime(Process);
                checker.Show();
                OpenCheckPumpTime = false;
            }
            if (OpenEGunPower)
            {
                EGunPower egun = new EGunPower(Process);
                egun.Show();
                OpenEGunPower = false;
            }
            if (ResetChart)
            {
                InitializeChart();
                ResetChart = false;
            }

            if (StepList.Count > 0 && ProcessCurrentStep != StepList[0])
            {
                ProcessCurrentStep = StepList[0];
                lbStep.DataSource = null;
                lbStep.DataSource = StepList;
            }

            if (ProcessCurrentState == ProcessState.Deposit)
            {
                UpdateMainChart();
                UpdateSubChart();
            }
            else if (ProcessCurrentState == ProcessState.Idle)
            {
                UITimer.Enabled = false;
                depositStartMenu.Enabled = true;
                iSyncPoint = -1;
                return;
            }
            
            iSyncPoint = 0;
        }

        private void UpdateMainChart()
        {
            MainChart.Graph(0).AddData(Process.dDepositTime, Process.Xtal.GetThickness());
            MainChart.Graph(1).AddData(Process.dDepositTime, Process.Xtal.GetRate());
            MainChart.Refresh();
        }

        private void UpdateSubChart()
        {
            //SubChart.Graph(0).AddData(Process.DepositTime, Process.PLC.GetChamberVacuum());
            //SubChart.Graph(3).AddData(Process.DepositTime, Process.PLC.GetHeaterTemp());
            SubChart.Refresh();
        }

        private void fileNewMenu_Click(object sender, EventArgs e)
        {
        }

        private void fileOpenMenu_Click(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "txt files (*.txt) | *.txt";
            dialog.RestoreDirectory = true;
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    sDepositFileName = dialog.FileName;
                    OpenDepositFile();
                }
                catch (Exception ex)
                {
                    CloseDepositFile();
                    VCUtils.Log("MainForm -> fileOpenMenu_Click(): " + ex.ToString(), DeviceType.AutoCoater);
                }
            }
        }

        private void OpenDepositFile()
        {
        }

        private void fileCloseMenu_Click(object sender, EventArgs e)
        {
            CloseDepositFile();
        }

        private void CloseDepositFile()
        {
            sDepositFileName = string.Empty;
        }

        private void fileExitMenu_Click(object sender, EventArgs e)
        {
            AbortMainProcess();
            this.Close();
        }

        private void depositStartMenu_Click(object sender, EventArgs e)
        {
            StartMainProcess();
        }

        private void StartMainProcess()
        {
            StepList.Clear();

            if (Process == null || Process.GetProcessCurrentState() == ProcessState.Idle)
            {
                if (sDepositFileName == string.Empty)
                {
                    MessageBox.Show("請選擇製程檔", "製程", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Process = new MainProcess(this, sDepositFileName);
                Process.DeviceStateChange += HandleDeviceStateChange;
                Process.ProcessStateChange += HandleProcessStateChange;
                Process.ProcessStepChange += HandleProcessStepChange;
            }
            Process.StartProcess(1);
            depositStartMenu.Enabled = false;
            InitializeChart();
            //CheckPumpTime checker = new CheckPumpTime(Process);
            //checker.ShowDialog();

            iSyncPoint = 0;
            ChartStopwatch.Start();
            UITimer.Start();
        }

        private void depositAbortMenu_Click(object sender, EventArgs e)
        {
            AbortMainProcess();
        }

        private void AbortMainProcess()
        {
            if (Process != null)
            {
                Process.StopProcess();
            }
            
            ChartStopwatch.Reset();
        }

        private void testXtalLifeMenu_Click(object sender, EventArgs e)
        {
            TestXtalLife();
        }

        private void TestXtalLife()
        {
            XtalLib.XTC3S xtal = new XtalLib.XTC3S("XtalConfig.txt", "=");
            CheckXtalLife xtalLife = new CheckXtalLife(xtal, 90);
            xtalLife.Show();
        }

        private void testEGunPowerOnMenu_Click(object sender, EventArgs e)
        {
            TestEGunPowerOn();
        }

        private void TestEGunPowerOn()
        {
            PLCLib.MicrexSX plc = new PLCLib.MicrexSX("PLCConfig.txt", "EGun.txt", "=");
            plc.OpenPLC();
            plc.EGunPowerOn();
            Thread.Sleep(2000);
            plc.Gun2ACCOn();
            Thread.Sleep(2000);
            plc.Gun2FILOn();
            Thread.Sleep(2000);
            plc.EGunPowerOff();
        }

        private void formProcessMenu_Click(object sender, EventArgs e)
        {
            ProcessEditor editor = new ProcessEditor();
            editor.ShowDialog();
        }

        private void formEGunMenu_Click(object sender, EventArgs e)
        {
            EGunEditor editor = new EGunEditor();
            editor.Show();
        }

        private void formIonSrcMenu_Click(object sender, EventArgs e)
        {
            IonSrcEditor editor = new IonSrcEditor();
            editor.Show();
        }

        private void formConfigMenu_Click(object sender, EventArgs e)
        {
            ConfigEditor editor = new ConfigEditor();
            editor.Show();
        }

        private void formPumpTimeMenu_Click(object sender, EventArgs e)
        {
            CheckPumpTime form = new CheckPumpTime(Process);
            form.Show();
        }

        private void formTestMenu_Click(object sender, EventArgs e)
        {
            TestForm test = new TestForm();
            test.Show();
        }

        private void formXMLMenu_Click(object sender, EventArgs e)
        {
            XMLForm xml = new XMLForm();
            xml.Show();
        }

        private void testPLCMenu_Click(object sender, EventArgs e)
        {
            PLCTest plc = new PLCTest();
            plc.Show();
        }

        private void testXtalMenu_Click(object sender, EventArgs e)
        {
            XtalTest xtal = new XtalTest();
            xtal.Show();
        }

        private void testIonSrcMenu_Click(object sender, EventArgs e)
        {
            IonSrcTest ionsrc = new IonSrcTest();
            ionsrc.Show();
        }

        private void plotChartJSMenu_Click(object sender, EventArgs e)
        {
            PlotChartJS();
        }

        private void PlotChartJS()
        {
            ChartJS chartJS1 = new ChartJS();
            ChartJS chartJS2 = new ChartJS();
            ChartJS chartJS3 = new ChartJS();
            ChartJS chartJS4 = new ChartJS();
            chartJS1.Show();
            chartJS2.Show();
            chartJS3.Show();
            chartJS4.Show();
        }

        private void plotPE8Menu_Click(object sender, EventArgs e)
        {
            PEChart chart = new PEChart();
            chart.Show();
        }

        private void plotDataLogMenu_Click(object sender, EventArgs e)
        {
            DataLog data = new DataLog();
            data.Show();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            AbortMainProcess();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }

        private void HandleDeviceStateChange(object sender, DeviceStateEventArgs e)
        {
            PLCCurrentState = e.PLCState;
            XtalCurrentState = e.XtalState;
            IonSrcCurrentState = e.IonSrcState;
        }

        private void HandleProcessStateChange(object sender, ProcessStateEventArgs e)
        {
            ProcessCurrentState = e.ProcessState;
        }

        private void HandleProcessStepChange(object sender, ProcessStepEventArgs e)
        {
            if (e.ProcessStep == ProcessStep.CheckPumpTime)
            {
                OpenCheckPumpTime = true;
            }
            else if (e.ProcessStep == ProcessStep.ControlEGun)
            {
                OpenEGunPower = true;
            }
            else if (e.ProcessStep == ProcessStep.OpenShutter)
            {
                ResetChart = true;
            }

            StepList.Insert(0, e.ProcessStep.GetStepName());
        }

        internal void HandleDeviceError(Enum code, string message)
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
            string device = string.Empty;
            if (code is PLCLib.PLCErrorCode)
            {
                device = "PLC";
            }
            else if (code is XtalLib.XtalErrorCode)
            {
                device = "Xtal";
            }
            else if (code is IonSrcLib.IonSrcErrorCode)
            {
                device = "IonSrc";
            }
            else
            {
                device = "Unknown";
            }
            statusLabel.Text = device + ": " + message;
        }
    }
}
