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
    /// IonSrcDialog.xaml 的互動邏輯
    /// </summary>
    public partial class IonSrcDialog : Window
    {
        private const int MAIN_TIMER_INTERVAL = 1000;
        private const int WAIT_INTERVAL = 100;

        private System.Windows.Threading.DispatcherTimer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private DepositProcess Process;
        private int iSyncPoint;
        private bool Skipped;

        public IonSrcDialog(DepositProcess process)
        {
            InitializeComponent();

            this.Process = process;
            InitText();

            MainStopwatch = new System.Diagnostics.Stopwatch();
            MainStopwatch.Start();
            MainTimer = new System.Windows.Threading.DispatcherTimer();
            MainTimer.Interval = new TimeSpan(0, 0, 0, 0, 1000);
            MainTimer.Tick += MainTimerHandler;
            MainTimer.Start();
        }

        private void InitText()
        {
            lblGas1Target.Content = Process.dArFlow.ToString("0.0");
            lblGas2Target.Content = Process.dO2Flow.ToString("0.0");
            lblAnodeCurrentTarget.Content = Process.dAnodeCurrent.ToString("0.0");
            lblAnodeVoltageTarget.Content = Process.dAnodeVoltage.ToString("0.0");
            lblNeutralizerCurrentTarget.Content = Process.dNeutralizerCurrent.ToString("0.0");
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
            {
                return;
            }

            if (Process.IsIonSrcSkipped || Process.ProcessCurrentAction != ProcessAction.ControlIonSrc)
            {
                MainTimer.IsEnabled = false;
                this.Close();
                return;
            }

            lblGas1Actual.Content = Process.IonSrc.dGas1Flow.ToString("0.0");
            lblGas2Actual.Content = Process.IonSrc.dGas2Flow.ToString("0.0");
            lblAnodeCurrentActual.Content = Process.IonSrc.dAnodeCurrent.ToString("0.0");
            lblAnodeVoltageActual.Content = Process.IonSrc.dAnodeVoltage.ToString("0.0");
            lblNeutralizerCurrentActual.Content = Process.IonSrc.dNeutralizerCurrent.ToString("0.0");
            lblAdjustTime.Content = this.FindResource("label_adjust_time").ToString() + " "+ Process.iAdjustTime;

            if (Process.iIonSrcStep == 5)
            {
                lblAdjustTime.Content = this.FindResource("label_adjust_time").ToString() +  Process.dIonSrcTimeElapsed
                    + "    " + (Process.iIonSrcAdjustCounter + 1);
            }
            if (Process.iIonSrcStep == 6)
            {
                lblAdjustTime.Content = this.FindResource("label_adjust_time").ToString() +  Process.iAdjustTime;
            }
            if (Process.iIonSrcStep == 7)
            {
                if (Process.LayerMethod == "CLEAN")
                {
                    double time = Process.dFinalThickness - Process.dIonSrcTimeElapsed;
                    if (time >= 0)
                    {
                        lblCountDown.Content = this.FindResource("label_count_down").ToString() +  time;
                    }
                }
            }
            if (Process.iIonSrcStep == 8)
            {
                lblCountDown.Content = this.FindResource("label_count_down").ToString() +  0;
            }
            else if (Process.iIonSrcStep == 9)
            {
                double time = Process.iIonSrcAdvance - Process.dIonSrcTimeElapsed;
                if (time >= 0)
                {
                    lblCountDown.Content = this.FindResource("label_count_down").ToString() +  time;
                }
            }

            iSyncPoint = 0;
        }

        private void StopMainTimer()
        {
            MainTimer.Stop();

            while (Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
            {
                Thread.Sleep(WAIT_INTERVAL);
            }
        }

        private void btnSkip_Click(object sender, RoutedEventArgs e)
        {
            //Skipped = true;
            //if (MainTimer.IsEnabled)
            //{
            //    Thread t = new Thread(StopMainTimer);
            //    t.Start();
            //    t.Join();
            //}
            //Process.IsIonSrcSkipped = true;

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
            Process.IsIonSrcSkipped = true;

            this.Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!Skipped && MainTimer.IsEnabled)
            {
                Thread t = new Thread(StopMainTimer);
                t.Start();
                t.Join();
            }
            Process.IsIonSrcSkipped = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("ionsrc_config");
        }
    }
}
