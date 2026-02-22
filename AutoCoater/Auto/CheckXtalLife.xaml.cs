using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    /// CheckXtalLife.xaml 的互動邏輯
    /// </summary>
    public partial class CheckXtalLife : Window, Language
    {
        private const long WAIT_TIME = 10000;

        private System.Windows.Threading.DispatcherTimer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private MainWindow Window;
        private DepositProcess Process;
        private int RemainTime;
        //20180111
        private int CrystalSwitch = 0;

        public CheckXtalLife(MainWindow window)
        {
            InitializeComponent();

            this.Window = window;
            this.Process = window.Process;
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
            lblXtalLifeSetPoint.Content = this.FindResource("label_xtal_life_setpoint").ToString() + Process.iXtalLife;
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            lblXtalLife.Content = this.FindResource("label_xtal_life").ToString() + Process.Xtal.dCurrentLife.ToString("0.00");
            lblCurrentThickness.Content = this.FindResource("label_thickness_pv").ToString() + Process.Xtal.dCurrentThickness.ToString("0.000");
            RemainTime = (int)((WAIT_TIME - MainStopwatch.ElapsedMilliseconds) / 1000.0);
            if (RemainTime < 0)
            {
                RemainTime = 0;
            }
            lblCountDown.Content = this.FindResource("label_count_down").ToString() + RemainTime;

            if (Process.IsDepositRestarted) //20250303 added by chiao: 補層不檢查震盪片壽命，以免造成切換震盪片後，currentThickness數值錯誤
            {
                lblCurrentThickness.Content = this.FindResource("label_thickness_pv").ToString() + Process.Xtal.dCurrentThickness.ToString("0.000");
                Process.IsXtalLifeSkipped = true;
                MainTimer.IsEnabled = false;
                this.Close();
            }

            if (MainStopwatch.ElapsedMilliseconds > 3000
                && ((Process.Xtal.dCurrentLife >= Process.iXtalLife) || Process.IsXtalLifeSkipped)
                && (Process.dRemainThickness != 0 || (Process.Xtal.dCurrentThickness <= 0.01 && Process.Xtal.dCurrentThickness >= -0.05)))
            {
                lblCurrentThickness.Content = this.FindResource("label_thickness_pv").ToString() + Process.Xtal.dCurrentThickness.ToString("0.000");
                //System.Threading.Thread.Sleep(1000);
                MainTimer.IsEnabled = false;
                this.Close();
            }
            else if (RemainTime <= 0 && Process.Xtal.dCurrentLife < Process.iXtalLife)
            {
                if (CrystalSwitch >= 6)
                {
                    Window.Alarm(this.FindResource("info_change_crystal").ToString());
                    MainTimer.IsEnabled = false;
                    this.Close();
                }
                else
                {
                    Process.PLC.CrystalSwitch();
                    MainStopwatch.Restart();
                    CrystalSwitch++;
                }
                //Process.PLC.CrystalSwitch();
                //MainStopwatch.Restart();
            }
        }

        private void btnSkip_Click(object sender, RoutedEventArgs e)
        {
            Process.IsXtalLifeSkipped = true;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Process.IsXtalLifeSkipped = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("check_xtal_life");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
