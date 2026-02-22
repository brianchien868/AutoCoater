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

namespace Auto
{
    /// <summary>
    /// Interaction logic for IonSrcDelay.xaml
    /// </summary>
    public partial class IonSrcDelay : Window
    {
        private DepositProcess Process;
        private System.Windows.Threading.DispatcherTimer MainTimer;
        private int RemainTime = 0;

        public IonSrcDelay(DepositProcess process)
        {
            InitializeComponent();

            this.Process = process;
            RemainTime = Math.Abs(this.Process.iIonSrcDelay);
            MainTimer = new System.Windows.Threading.DispatcherTimer();
            MainTimer.Interval = new TimeSpan(0, 0, 0, 0, 1000);
            MainTimer.Tick += MainTimerHandler;
            MainTimer.Start();
        }

        private void InitText()
        {
            lblIonSrcDelay.Content = this.TryFindResource("label_ionsrc_delay").ToString() + RemainTime;
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            if (Process.ActionStopwatch.IsRunning)
            {
                RemainTime = Math.Abs(Process.iIonSrcDelay) - (int)(Process.ActionStopwatch.ElapsedMilliseconds / 1000.0);
            }
            else
            {
                RemainTime = 0;
            }

            if (RemainTime <= 0 || Process.IsIonSrcDelaySkipped)
            {
                lblIonSrcDelay.Content = this.TryFindResource("label_ionsrc_delay").ToString() + "0";
                MainTimer.IsEnabled = false;
                this.Close();
            }
            else
            {
                lblIonSrcDelay.Content = this.TryFindResource("label_ionsrc_delay").ToString() + RemainTime;
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("ionsrc_delay");
        }

        private void btnSkip_Click(object sender, RoutedEventArgs e)
        {
            Process.IsIonSrcDelaySkipped = true;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Process.IsIonSrcDelaySkipped = true;
        }
    }
}
