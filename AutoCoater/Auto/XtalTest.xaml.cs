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

using XtalLib;
using CoaterLib;

namespace Auto
{
    /// <summary>
    /// XtalTest.xaml 的互動邏輯
    /// </summary>
    public partial class XtalTest : Window, Language
    {
        private readonly string CONFIG_FILE = Resource.CONFIG_DIR + "XtalConfig.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly string STATUS_TIMER_TAG = "XtalTest_StatusTimer";
        private readonly string DATA_TIMER_TAG = "XtalTest_DataTimer";
        private const int STATUS_TIMER_INTERVAL = 250;
        private const int DATA_TIMER_INTERVAL = 250;

        private XTC3S Xtal;
        private System.Diagnostics.Stopwatch XtalStopwatch;
        private long lStatusTimerID;
        private long lDataTimerID;
        private int iDataTimerCounter;
        private double dThicknessSP;
        private double dThicknessPV;
        private double dRatePV;
        private double dLife;
        private double dTooling;
        private double dDenisty;
        private double dZRatio;
        private double dFrequency;
        private bool bIsDeposit;
        private bool bIsIdle;

        public XtalTest()
        {
            InitializeComponent();

            InitText();

            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;

            CommandList.Items.Add("STATUS_THICKNESS");
            CommandList.Items.Add("STATUS_RATE");
            CommandList.Items.Add("STATUS_LIFE");
            CommandList.Items.Add("STATUS_END_OF_PROCESS");
            CommandList.Items.Add(new Separator());
            CommandList.Items.Add("REMOTE_START");
            CommandList.Items.Add("REMOTE_RESET");
            CommandList.Items.Add("REMOTE_STOP");
            CommandList.Items.Add(new Separator());
            CommandList.Items.Add("UPDATE_RISE_TIME1");
            CommandList.Items.Add("UPDATE_FINAL_THICKNESS");
            CommandList.Items.Add("UPDATE_DEPOSIT_RATE");
            CommandList.Items.Add("UPDATE_TOOL_FACTOR");
            CommandList.Items.Add("UPDATE_DENSITY");
            CommandList.Items.Add("UPDATE_ZRATIO");
            //CommandList.Items.Add("UPDATE_ALL_PARAMETERS");

            //Xtal = new XTC3S(CONFIG_FILE, CONFIG_DELIMITER);
            XtalStopwatch = new System.Diagnostics.Stopwatch();
            lStatusTimerID = TimerManager.AddUITimer(STATUS_TIMER_TAG, STATUS_TIMER_INTERVAL, StatusTimerTask);
            lDataTimerID = TimerManager.AddTimer(DATA_TIMER_TAG, DATA_TIMER_INTERVAL, DataTimerTask);

            Connect();
        }

        private void InitText()
        {
            btnConnect.Visibility = System.Windows.Visibility.Hidden;
            btnReset.Visibility = System.Windows.Visibility.Hidden;
        }

        private void StatusTimerTask()
        {
            lblThicknessSP.Content = this.FindResource("label_test_thickness_sp").ToString()
                + dThicknessSP.ToString("0.000");
            lblTooling.Content = this.FindResource("label_test_tooling").ToString()
                + dTooling.ToString("0.0");
            lblDensity.Content = this.FindResource("label_test_density").ToString()
                + dDenisty.ToString("0.0#");
            lblZRatio.Content = this.FindResource("label_test_zratio").ToString() 
                + dZRatio.ToString("0.0##");
            lblThicknessPV.Content = this.FindResource("label_test_thickness_pv").ToString() 
                + dThicknessPV.ToString("0.000");
            lblRatePV.Content = this.FindResource("label_test_rate_pv").ToString() 
                + dRatePV.ToString("0.0");
            lblLife.Content = this.FindResource("label_test_life").ToString() 
                + dLife.ToString("0.0#");
            lblFrequency.Content = this.FindResource("label_test_frequency").ToString() 
                + dFrequency.ToString("0.000");
            if(bIsDeposit)
                lblState.Content = this.FindResource("label_test_state").ToString() + this.FindResource("label_test_deposit_state").ToString();
            else if(bIsIdle)
                lblState.Content = this.FindResource("label_test_state").ToString() + this.FindResource("label_test_idle_state").ToString();
            else
                lblState.Content = this.FindResource("label_test_state").ToString() + "";
        }

        private void DataTimerTask()
        {
            if (iDataTimerCounter == 0)
            {
                dThicknessSP = Xtal.QueryFinalThickness();
            }
            else if (iDataTimerCounter == 1)
            {
                dThicknessPV = Xtal.dCurrentThickness;
            }
            else if (iDataTimerCounter == 2)
            {
                dRatePV = Xtal.dCurrentRate;
            }
            else if (iDataTimerCounter == 3)
            {
                dLife = Xtal.dCurrentLife;
            }
            else if (iDataTimerCounter == 4)
            {
                dTooling = Xtal.QueryToolFactor();
            }
            else if (iDataTimerCounter == 5)
            {
                dDenisty = Xtal.QueryDensity();
            }
            else if (iDataTimerCounter == 6)
            {
                dZRatio = Xtal.QueryZRatio();
            }
            else if (iDataTimerCounter == 7)
            {
                dFrequency = Xtal.dCurrentFrequency;
            }
            else if (iDataTimerCounter == 8)
            {
                bIsDeposit = Xtal.bDepositState;
            }
            else if (iDataTimerCounter == 9)
            {
                bIsIdle = Xtal.bIdleState;
            }

            if (iDataTimerCounter >= 10)
            {
                iDataTimerCounter = 0;
            }
            else
            {
                iDataTimerCounter++;
            }
        }

        private bool IsConnected()
        {
            if (Xtal != null && Xtal.IsXtalOpen)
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
                    if (Xtal == null)
                    {
                        Xtal = new XTC3S(CONFIG_FILE, CONFIG_DELIMITER);
                        //Device.SetXtal(CONFIG_FILE, CONFIG_DELIMITER);
                        //Xtal = Device.Xtal;
                    }
                    Xtal.OpenXtal();
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XtalTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.IsEnabled = true;
            btnStart.IsEnabled = true;
            btnReset.IsEnabled = true;
            btnStop.IsEnabled = true;
            btnConnect.Content = this.FindResource("button_disconnect").ToString();
        }

        private void Disconnect()
        {
            if (IsConnected())
            {
                try
                {
                    StopXtal();
                    Xtal.CloseXtal();
                    //Xtal = null;
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XtalTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;
            btnConnect.Content = this.FindResource("button_connect").ToString();
        }

        private void StartXtal()
        {
            //Xtal.StartXtal();

            if (TimerManager.GetTimerState(lDataTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.StartTimer(lDataTimerID);
            }

            if (TimerManager.GetUITimerState(lStatusTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.StartUITimer(lStatusTimerID);
            }
        }

        private void ResetXtal()
        {
            StopXtal();
        }

        private void StopXtal()
        {
            if (TimerManager.GetUITimerState(lStatusTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopUITimer(lStatusTimerID);
            }

            if (TimerManager.GetTimerState(lDataTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopTimer(lDataTimerID);
            }

            //Xtal.StopXtal();
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "STATUS_RATE":
                        LogList.Items.Insert(0, "Rate: " + Xtal.GetRate().ToString("0.0"));
                        break;
                    case "STATUS_THICKNESS":
                        LogList.Items.Insert(0, "Thickness: " + Xtal.GetThickness().ToString("0.000"));
                        break;
                    case "STATUS_LIFE":
                        LogList.Items.Insert(0, "Life: " + Xtal.GetLife().ToString("0.0"));
                        break;
                    case "STATUS_END_OF_PROCESS":
                        LogList.Items.Insert(0, "EOP: " + Xtal.GetEndOfProcess());
                        break;
                    case "REMOTE_START":
                        Xtal.RemoteStart();
                        break;
                    case "REMOTE_STOP":
                        Xtal.RemoteStop();
                        break;
                    case "REMOTE_RESET":
                        Xtal.RemoteReset();
                        break;
                    case "UPDATE_RISE_TIME1":
                        Xtal.UpdateRiseTime1(int.Parse(tbValue.Text));
                        break;
                    case "UPDATE_DEPOSIT_RATE":
                        Xtal.UpdateDepositRate(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_FINAL_THICKNESS":
                        Xtal.UpdateFinalThickness(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_TOOL_FACTOR":
                        Xtal.UpdateToolFactor(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_DENSITY":
                        Xtal.UpdateDensity(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_ZRATIO":
                        Xtal.UpdateZRatio(float.Parse(tbValue.Text));
                        break;
                    case "UPDATE_ALL_PARAMETERS":
                        // 20250314 test only
                        double[] filmParams = new double[37];
                        for(int i = 0; i < 37; i++)
                        {
                            filmParams[i] = 0;
                        }
                        Xtal.UpdateAllParams(filmParams);
                        break;
                    default:
                        long id = Xtal.SetCommand(tbCommand.Text, tbValue.Text, 2);
                        LogList.Items.Insert(0, id + ": " + Xtal.GetResponse(id));
                        break;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("XtalTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
            }
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (btnConnect.Content.ToString() == this.FindResource("button_connect").ToString())
            {
                Connect();
            }
            else if (btnConnect.Content.ToString() == this.FindResource("button_disconnect").ToString())
            {
                Disconnect();
            }
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
            StartXtal();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            ResetXtal();
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            StopXtal();
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            SendCommand();
        }

        private void btnThicknessSP_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbThicknessSP.Text, 0, 999.9))
            {
                Xtal.UpdateFinalThickness(double.Parse(tbThicknessSP.Text));
            }
        }

        //private void btnTooling_Click(object sender, RoutedEventArgs e)
        //{
        //    if (VCUtils.IsValidNumber(tbTooling.Text, 10, 500))
        //    {
        //        Xtal.UpdateToolFactor(double.Parse(tbTooling.Text));
        //    }
        //}

        private void btnDensity_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbDensity.Text, 0.5, 99.99))
            {
                Xtal.UpdateDensity(double.Parse(tbDensity.Text));
            }
        }

        private void btnZRatio_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbZRatio.Text, 0.1, 9.999))
            {
                Xtal.UpdateZRatio(double.Parse(tbZRatio.Text));
            }
        }

        //private void btnThicknessPV_Click(object sender, RoutedEventArgs e)
        //{
        //    tbThicknessPV.Text = Xtal.GetThickness().ToString("0.000");
        //}

        //private void btnRatePV_Click(object sender, RoutedEventArgs e)
        //{
        //    tbRatePV.Text = Xtal.GetRate().ToString("0.0");
        //}

        //private void btnLife_Click(object sender, RoutedEventArgs e)
        //{
        //    tbLife.Text = Xtal.GetLife().ToString("0.0");
        //}

        //private void btnFrequency_Click(object sender, RoutedEventArgs e)
        //{
        //    tbFrequency.Text = Xtal.GetFrequency().ToString("0.000");
        //}

        private void CommandList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            tbCommand.Text = CommandList.SelectedItem.ToString();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Disconnect();

            TimerManager.RemoveUITimer(lStatusTimerID);
            TimerManager.RemoveTimer(lDataTimerID);
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("xtal_test");
        }

        private void btnRemoteStart_Click(object sender, RoutedEventArgs e)
        {
            Xtal.RemoteStart();
        }

        private void btnRemoteStop_Click(object sender, RoutedEventArgs e)
        {
            Xtal.RemoteStop();
        }

        private void btnRemoteReset_Click(object sender, RoutedEventArgs e)
        {
            Xtal.RemoteReset();
        }

        private void btnRemoteZeroThickness_Click(object sender, RoutedEventArgs e)
        {
            Xtal.RemoteZeroThick();
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
