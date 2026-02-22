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
    /// Interaction logic for CheckVacuum.xaml
    /// </summary>
    public partial class CheckVacuum : Window
    {
        private System.Windows.Threading.DispatcherTimer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private DepositProcess Process;
        private bool VacuumPassed;

        public CheckVacuum(DepositProcess process)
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
            lblVacuumSet.Content = this.TryFindResource("label_vacuum_sp").ToString() + (Process.dVacuumSet * Math.Pow(10, -5)).ToString("0.0E+0");
            lblCurrentVacuum.Content = this.TryFindResource("label_vacuum_pv").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0");
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            lblVacuumSet.Content = this.TryFindResource("label_vacuum_sp").ToString() + (Process.dVacuumSet * Math.Pow(10, -5)).ToString("0.0E+0");
            lblCurrentVacuum.Content = this.TryFindResource("label_vacuum_pv").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0");

            if (Process.PLC.dChamberVacuum >= (Process.dVacuumSet * Math.Pow(10, -5)))
            {
                VacuumPassed = true;
            }

            if (MainStopwatch.ElapsedMilliseconds > 3000 && VacuumPassed)
            {
                MainTimer.IsEnabled = false;
                this.Close();
            }
        }

        private void btnSkip_Click(object sender, RoutedEventArgs e)
        {
            Process.IsVacuumControlSkipped = true;
            VacuumPassed = true;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Process.IsVacuumControlSkipped = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("check_vacuum");
        }
    }
}
