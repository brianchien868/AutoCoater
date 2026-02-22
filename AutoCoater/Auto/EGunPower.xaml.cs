using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

using System.Threading;

namespace Auto
{
    /// <summary>
    /// EGunPower.xaml 的互動邏輯
    /// </summary>
    public partial class EGunPower : Window, Language
    {
        private const int MAIN_TIMER_INTERVAL = 1000;
        private const int WAIT_INTERVAL = 100;
        private const int MAX_DATA_POINT = 5000;

        private DepositProcess Process;
        private System.Windows.Threading.DispatcherTimer MainTimer;
        private bool Skipped;
        private int iSyncPoint;
        private int iTotalTime;
        private double dMaxPower;

        public EGunPower(DepositProcess process)
        {
            InitializeComponent();
            InitText();

            this.Process = process;
            iTotalTime = Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3 + Process.iTS3;
            dMaxPower = Math.Max(Math.Max(Process.dPW1, Process.dPW2), Process.dPW3);
            InitPlot();

            MainTimer = new System.Windows.Threading.DispatcherTimer();
            MainTimer.Interval = new TimeSpan(0, 0, 0, 0, MAIN_TIMER_INTERVAL);
            MainTimer.Tick += MainTimerHandler;
            iSyncPoint = 0;
            MainTimer.Start();
        }

        private void InitText()
        {
            //
        }

        private void InitPlot()
        {
            EGunPlot.SetDataPoints(MAX_DATA_POINT);
            EGunPlot.SetTitles(this.FindResource("plot_title_egun_power").ToString(), string.Empty);
            EGunPlot.PeFont.MainTitle.Bold = true;
            EGunPlot.PeColor.Text = Colors.Green;
            EGunPlot.SetXAxisLabel(this.FindResource("plot_xaxis_time").ToString());
            EGunPlot.SetXAxisColor(Colors.Green);
            EGunPlot.GridLines = (int)(Math.Ceiling(dMaxPower) + 1.0);
            EGunPlot.SetXAxisRange(0, iTotalTime);
            EGunPlot.SetXAxisTickAndLine(1, 5);

            EGunPlot.AddGraph(false, true, false);
            EGunPlot.SetXAxisRange(0, iTotalTime);
            EGunPlot.Graph(0).SetLegendColor(System.Windows.Media.Colors.Red);
            EGunPlot.Graph(0).SetLegendLabel(this.FindResource("plot_subset_egun_power").ToString());
            EGunPlot.Graph(0).SetYAxisColor(System.Windows.Media.Colors.Green);
            EGunPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_egun_power").ToString());
            EGunPlot.Graph(0).SetYAxisRange(0, dMaxPower * 1.1);
            EGunPlot.Graph(0).AddData(0, 0);

            EGunPlot.RePlot();
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            UpdatePlot();
            if (Process.IsEGunSkipped || Process.dEGunTimeElapsed >= iTotalTime)
            {
                MainTimer.IsEnabled = false;

                this.Close();
                return;
            }

            iSyncPoint = 0;
        }

        public void UpdatePlot()
        {
            double time = Process.dEGunTimeElapsed;
            string step = string.Empty;
            if (time < Process.iTR1)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 1";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW1;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW1;
            }
            else if (time < Process.iTR1 + Process.iTS1)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 1";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW1;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 + Process.iTS1 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW1;
            }
            else if (time < Process.iTR1 + Process.iTS1 + Process.iTR2)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 2";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW2;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 + Process.iTS1 + Process.iTR2 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW2;
            }
            else if (time < Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 2";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW2;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW2;
            }
            else if (time < Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 3";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW3;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW3;
            }
            else if (time < Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3 + Process.iTS3)
            {
                lblSoakPhase.Content = this.FindResource("label_soak_phase").ToString() + "Soak 3";
                lblSoakPower.Content = this.FindResource("label_soak_power").ToString() + Process.dPW3;
                lblSoakRemainTime.Content = this.FindResource("label_soak_remain_time").ToString() + (int)(Process.iTR1 + Process.iTS1 + Process.iTR2 + Process.iTS2 + Process.iTR3 + Process.iTS3 - time);
                lblSweep.Content = this.FindResource("label_soak_sweep").ToString() + Process.iSW3;
            }

            EGunPlot.Graph(0).AddData(Process.dEGunTimeElapsed, Process.dEGunPower);
            EGunPlot.RePlot();
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            //Skipped = true;
            //if (MainTimer.IsEnabled)
            //{
            //    Thread t = new Thread(StopMainTimer);
            //    t.Start();
            //    t.Join();
            //}
            //Process.IsEGunSkipped = true;

            //this.Close();
            Skip();
        }

        internal void Skip()
        {
            Skipped = true;
            if (MainTimer.IsEnabled)
            {
                Thread t = new Thread(StopMainTimer);
                t.Start();
                t.Join();
            }
            Process.IsEGunSkipped = true;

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

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!Skipped && MainTimer.IsEnabled)
            {
                Thread t = new Thread(StopMainTimer);
                t.Start();
                t.Join();
            }
            Process.IsEGunSkipped = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("egun_power");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
