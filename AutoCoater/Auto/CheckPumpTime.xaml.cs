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
    /// CheckPumpTime.xaml 的互動邏輯
    /// </summary>
    public partial class CheckPumpTime : Window, Language
    {
        private System.Windows.Threading.DispatcherTimer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private DepositProcess Process;
        private int PumpTimeRemain;
        private bool VacuumPassed;
        private bool PumpTimePassed;
        //private bool HeaterTempMaxPassed;

        public CheckPumpTime(DepositProcess process)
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
            if (Process.dStartVacuum > 0)
            {
                lblStartVacuum.Content = this.FindResource("label_start_vacuum").ToString() + (Process.dStartVacuum * Math.Pow(10, -5)).ToString("0.0E+0");
            }
            else
            {
                lblStartVacuum.Content = this.FindResource("label_start_vacuum").ToString() + "N/A";
            }
            if (Process.dVacuumWait > 0)
            {
                lblVacuumWait.Content = this.FindResource("label_vacuum_wait").ToString() + (Process.dVacuumWait * Math.Pow(10, -5)).ToString("0.0E+0");
            }
            else
            {
                lblVacuumWait.Content = this.FindResource("label_vacuum_wait").ToString() + "N/A";
            }
            lblPumpTimeSet.Content = this.FindResource("label_time_setpoint").ToString() + Process.iPumpTimeSet;
            //if (Process.iCurrentLayer == 1)
            //{
            //    lblHeaterTempMax.Content = this.FindResource("label_heater_temp_max").ToString() + Process.dHeaterTempMax;
            //}
            //else
            //{
            //    lblHeaterTempMax.IsEnabled = false;
            //}
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            if (Process.PLC.dChamberVacuum == 0)
            {
                lblCurrentVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + "N/A";
            }
            else
            {
                lblCurrentVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0");
            }

            PumpTimeRemain = Process.iPumpTimeSet - Process.iCurrentPumpTime;
            if (PumpTimeRemain < 0)
            {
                PumpTimeRemain = 0;
            }
            lblCurrentTime.Content = this.FindResource("label_current_time").ToString() + Process.iCurrentPumpTime;
            lblRemainTime.Content = this.FindResource("label_remain_time").ToString() + PumpTimeRemain;

            //if (Process.iCurrentLayer == 1)
            //{
            //    lblHeaterTempCurrent.Content = this.FindResource("label_heater_temp_current").ToString() + Process.PLC.dHeaterTemp;
            //}
            //else
            //{
            //    lblHeaterTempCurrent.IsEnabled = false;
            //}

            //if (MainStopwatch.ElapsedMilliseconds > 3000 && Process.dCurrentVacuum <= Process.dStartVacuum * Math.Pow(10, -5)
            //    && (Process.IsPumpTimeSkipped || Process.iCurrentPumpTime >= Process.iPumpTimeSet))
            //{
            //    MainTimer.IsEnabled = false;
            //    this.Close();
            //}

            if (Process.iCurrentLayer == Process.iFirstLayer && Process.PLC.dChamberVacuum > 0)
            {
                if (Process.dVacuumWait == 0)
                {
                    if (Process.PLC.dChamberVacuum <= Process.dStartVacuum * Math.Pow(10, -5))
                    {
                        VacuumPassed = true;
                    }
                }
                else
                {
                    if (Process.PLC.dChamberVacuum <= Process.dVacuumWait * Math.Pow(10, -5))
                    {
                        VacuumPassed = true;
                    }
                }
            }
            else if (Process.PLC.dChamberVacuum > 0)
            {
                if (Process.dVacuumWait == 0)
                {
                    VacuumPassed = true;
                }
                else if (Process.PLC.dChamberVacuum <= Process.dVacuumWait * Math.Pow(10, -5))
                {
                    VacuumPassed = true;
                }
            }

            if (Process.iCurrentLayer != Process.iFirstLayer)
            {
                PumpTimePassed = true;
            }
            else if (Process.IsPumpTimeSkipped)
            {
                PumpTimePassed = true;
            }
            else if (Process.iCurrentPumpTime >= Process.iPumpTimeSet)
            {
                if (Process.PLC.dChamberVacuum <= Process.dStartVacuum * Math.Pow(10, -5)) //20240410 added by chiao
                {
                    PumpTimePassed = true;
                }
            }

            //if (Process.iCurrentLayer != 1)
            //{
            //    HeaterTempMaxPassed = true;
            //}
            //else if (Process.IsHeaterTempMaxSkipped)
            //{
            //    HeaterTempMaxPassed = true;
            //}
            //else if (Process.PLC.dHeaterTemp <= Process.dHeaterTempMax)
            //{
            //    HeaterTempMaxPassed = true;
            //}
            //else
            //{
            //    Process.Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_temp_abnormal").ToString());
            //    MainTimer.IsEnabled = false;
            //    this.Close();
            //}

            if (MainStopwatch.ElapsedMilliseconds > 3000 && VacuumPassed && PumpTimePassed /*&& HeaterTempMaxPassed*/)
            {
                MainTimer.IsEnabled = false;
                this.Close();
            }

            //if (Process.IsVacuumCheckSkipped)
            //{
            //    VacuumPassed = true;
            //}

            //if (Process.iCurrentLayer == Process.iFirstLayer)
            //{
            //    if (Process.dVacuumWait == 0)
            //    {
            //        if (Process.PLC.dChamberVacuum <= Process.dStartVacuum * Math.Pow(10, -5))
            //        {
            //            VacuumPassed = true;
            //        }
            //    }
            //    else
            //    {
            //        if (Process.PLC.dChamberVacuum <= Process.dVacuumWait * Math.Pow(10, -5))
            //        {
            //            VacuumPassed = true;
            //        }
            //    }
            //}
            //else
            //{
            //    if (Process.dVacuumWait == 0)
            //    {
            //        VacuumPassed = true;
            //    }
            //    else if (Process.PLC.dChamberVacuum <= Process.dVacuumWait * Math.Pow(10, -5))
            //    {
            //        VacuumPassed = true;
            //    }
            //}

            //if (Process.iCurrentLayer != Process.iFirstLayer)
            //{
            //    PumpTimePassed = true;
            //}
            //else if (Process.IsPumpTimeSkipped)
            //{
            //    PumpTimePassed = true;
            //}
            //else if (Process.iCurrentPumpTime >= Process.iPumpTimeSet)
            //{
            //    PumpTimePassed = true;
            //}

            //if (MainStopwatch.ElapsedMilliseconds > 3000 && VacuumPassed && PumpTimePassed)
            //{
            //    MainTimer.IsEnabled = false;
            //    this.Close();
            //}
        }

        private void btnSkip_Click(object sender, RoutedEventArgs e)
        {
            Process.IsPumpTimeSkipped = true;
            Process.IsVacuumCheckSkipped = true;
            //Process.IsHeaterTempMaxSkipped = true;
            PumpTimePassed = VacuumPassed /*= HeaterTempMaxPassed*/ = true;
        }
        internal void Skip() //20240805 added by chiao
        {
            Process.IsPumpTimeSkipped = true;
            Process.IsVacuumCheckSkipped = true;
            //Process.IsHeaterTempMaxSkipped = true;
            PumpTimePassed = VacuumPassed = /* HeaterTempMaxPassed = */ true;

            this.Close();
        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Process.IsPumpTimeSkipped = true;
            Process.IsVacuumCheckSkipped = true;
            //Process.IsHeaterTempMaxSkipped = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("check_pump_time");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
