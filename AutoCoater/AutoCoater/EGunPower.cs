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

namespace AutoCoater
{
    public partial class EGunPower : Form
    {
        private const int MAIN_TIMER_INTERVAL = 1000;
        private const int WAIT_INTERVAL = 100;
        private const int MAX_DATA_POINT = 5000;
        private const string CHART_TITLE = "EGun Power";
        private const string XAXIS_LABEL = "Time(s)";
        private const string YAXIS_LABEL = "Power";
        private const string SUBSET_LABEL = "EGun Power";

        private MainProcess Process;
        //private int iPoints = 0;
        private System.Windows.Forms.Timer MainTimer;
        private int iSyncPoint = -1;
        private int TotalTime;
        private double MaxPower;
        private bool Skipped;

        public EGunPower(MainProcess process)
        {
            InitializeComponent();

            this.Process = process;
            TotalTime = Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3 + Process.iTS3;
            MaxPower = Math.Max(Math.Max(Process.dPW1, Process.dPW2), Process.dPW3);
            InitializeChart();

            MainTimer = new System.Windows.Forms.Timer();
            MainTimer.Interval = MAIN_TIMER_INTERVAL;
            MainTimer.Tick += MainTimerHandler;
            iSyncPoint = 0;
            MainTimer.Start();
        }

        private void InitializeChart()
        {
            PowerChart.SetDataPoints(MAX_DATA_POINT);
            PowerChart.SetTitles(CHART_TITLE, string.Empty);
            PowerChart.SetXAxisLabel(XAXIS_LABEL);
            PowerChart.GridLines = (int)(Math.Ceiling(MaxPower) + 1.0);
            PowerChart.SetXAxisRange(0.0, 30.0);
            PowerChart.SetXAxisTickAndLine(1.0, 5.0);
            
            PowerChart.AddGraph();
            PowerChart.Graph(0).SetLegendColor(Color.Red);
            PowerChart.Graph(0).SetLegendLabel(SUBSET_LABEL);
            PowerChart.Graph(0).SetYAxisColor(Color.Red);
            PowerChart.Graph(0).SetYAxisLabel(YAXIS_LABEL);
            PowerChart.Graph(0).SetYAxisRange(0.0, 5.0);
            PowerChart.Graph(0).AddData(0, 0);

            PowerChart.RePlot();
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            UpdateChart();
            if (Process.dTimeElapsed >= TotalTime)
            {
                MainTimer.Enabled = false;
                
                this.Close();
                return;
            }

            iSyncPoint = 0;
        }

        public void UpdateChart()
        {
            PowerChart.Graph(0).AddData(Process.dTimeElapsed, Process.dCurrentPower);
            PowerChart.Refresh();
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            if (MainTimer.Enabled)
            {
                Thread t = new Thread(StopMainTimer);
                t.Start();
                t.Join();
            }
            Process.SkipEGun = true;
            Skipped = true;

            this.Close();
        }

        private void StopMainTimer()
        {
            MainTimer.Stop();

            while (Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
            {
                Thread.Sleep(WAIT_INTERVAL);
            }
        }

        private void EGunPower_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!Skipped && MainTimer.Enabled)
            {
                Thread t = new Thread(StopMainTimer);
                t.Start();
                t.Join();
            }
            Process.SkipEGun = true;
        }
    }
}
