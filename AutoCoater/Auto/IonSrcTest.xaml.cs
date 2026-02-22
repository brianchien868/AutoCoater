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

using IonSrcLib;
using PLCLib;
using CoaterLib;

namespace Auto
{
    /// <summary>
    /// IonSrcTest.xaml 的互動邏輯
    /// </summary>
    public partial class IonSrcTest : Window
    {
        private readonly string IONSRC_CONFIG_FILE = Resource.CONFIG_DIR + "IonSrcConfig.txt";
        private readonly string IONSRC_FILE = Resource.CONFIG_DIR + "IonSrc.txt";
        private readonly string PLC_CONFIG_FILE = Resource.CONFIG_DIR + "PLCConfig.txt";
        private readonly string PLC_ADDRESS_FILE = Resource.CONFIG_DIR + "PLCAddress.txt";
        private readonly string EGUN_FILE = Resource.CONFIG_DIR + "EGun.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly string STATUS_TIMER_TAG = "IonSrcTest_StatusTimer";
        private readonly string DATA_TIMER_TAG = "IonSrcTest_DataTimer";
        private const int STATUS_TIMER_INTERVAL = 250;
        private const int DATA_TIMER_INTERVAL = 250;

        private MarkII IonSrc;
        private MicrexSX PLC;
        private System.Diagnostics.Stopwatch IonSrcStopwatch;
        private long lStatusTimerID;
        private long lDataTimerID;
        private int iDataTimerCounter;
        private int iMaster;
        private double dGas1Flow;
        private double dGas2Flow;
        private double dAnodeVoltage;
        private double dAnodeCurrent;
        private double dNeutralizerCurrent;

        public IonSrcTest()
        {
            InitializeComponent();

            InitText();
            
            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;

            CommandList.Items.Add("BEAM_ON");
            CommandList.Items.Add("BEAM_OFF");
            //CommandList.Items.Add(new Separator());

            //IonSrc = new KRI(CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
            IonSrcStopwatch = new System.Diagnostics.Stopwatch();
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
            lblMaster.Content = this.FindResource("label_test_master_channel").ToString() 
                + iMaster;
            lblGas1Flow.Content = this.FindResource("label_test_gas1_flow").ToString() 
                + dGas1Flow.ToString("0.0");
            lblGas2Flow.Content = this.FindResource("label_test_gas2_flow").ToString() 
                + dGas2Flow.ToString("0.0");
            lblAnodeVoltage.Content = this.FindResource("label_test_anode_voltage").ToString() 
                + dAnodeVoltage.ToString("0.0");
            lblAnodeCurrent.Content = this.FindResource("label_test_anode_current").ToString() 
                + dAnodeCurrent.ToString("0.00");
            lblNeutralizerCurrent.Content = this.FindResource("label_test_emission_current").ToString() 
                + dNeutralizerCurrent.ToString("0.00");
        }

        private void DataTimerTask()
        {
            if (iDataTimerCounter == 0)
            {
                iMaster = IonSrc.iMaster;
            }
            else if (iDataTimerCounter == 1)
            {
                dGas1Flow = IonSrc.dGas1Flow;
            }
            else if (iDataTimerCounter == 2)
            {
                dGas2Flow = IonSrc.dGas2Flow;
            }
            else if (iDataTimerCounter == 3)
            {
                dAnodeVoltage = IonSrc.dAnodeVoltage;
            }
            else if (iDataTimerCounter == 4)
            {
                dAnodeCurrent = IonSrc.dAnodeCurrent;
            }
            else if (iDataTimerCounter == 5)
            {
                dNeutralizerCurrent = IonSrc.dNeutralizerCurrent;
            }

            if (iDataTimerCounter >= 5)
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
            if (IonSrc != null && IonSrc.IsIonSrcOpen
                && PLC != null && PLC.IsPLCOpen)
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
                    if (IonSrc == null)
                    {
                        IonSrc = new MarkII(IONSRC_CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
                        //Device.SetIonSrc(CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
                        //IonSrc = Device.IonSrc;
                    }
                    IonSrc.OpenIonSrc();

                    if (PLC == null)
                    {
                        PLC = new MicrexSX(PLC_CONFIG_FILE, PLC_ADDRESS_FILE, EGUN_FILE, CONFIG_DELIMITER);
                    }
                    PLC.OpenPLC();
                    //PLC.IonSrcGasOn(); 
                }
                catch (Exception ex)
                {
                    VCUtils.Log("IonSrcTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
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
                    StopIonSrc();
                    IonSrc.CloseIonSrc();
                    //IonSrc = null;
                    PLC.IonSrcGasOff();
                    PLC.GetPumpTime();
                    PLC.ClosePLC();
                }
                catch (Exception ex)
                {
                    VCUtils.Log("IonSrcTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;
            btnConnect.Content = this.FindResource("button_connect").ToString();
        }

        private void StartIonSrc()
        {
            //IonSrc.StartIonSrc();

            if (TimerManager.GetTimerState(lDataTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.StartTimer(lDataTimerID);
            }

            if (TimerManager.GetUITimerState(lStatusTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.StartUITimer(lStatusTimerID);
            }

            //IonSrc.SetOutput(1);
        }

        private void ResetIonSrc()
        {
            StopIonSrc();
        }

        private void StopIonSrc()
        {
            //IonSrc.SetOutput(0);

            if (TimerManager.GetUITimerState(lStatusTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopUITimer(lStatusTimerID);
            }

            if (TimerManager.GetTimerState(lDataTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopTimer(lDataTimerID);
            }

            //IonSrc.StopIonSrc();
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "BEAM_ON":
                        IonSrc.SetOutput(1);
                        break;
                    case "BEAM_OFF":
                        IonSrc.SetOutput(0);
                        break;
                    default:
                        long id = IonSrc.SetCommand(tbCommand.Text, tbValue.Text, 2);
                        LogList.Items.Insert(0, id + ": " + IonSrc.GetResponse(id));
                        break;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("IonSrcTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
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
            StartIonSrc();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            ResetIonSrc();
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            StopIonSrc();
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            SendCommand();
        }

        private void btnSetMaster_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidInteger(tbSetMaster.Text, 1, 2))
            {
                int master = 0;
                int.TryParse(tbSetMaster.Text, out master);
                if (master == 1)
                {
                    IonSrc.SetGas1Master();
                }
                else if (master == 2)
                {
                    IonSrc.SetGas2Master();
                }
            }
        }

        private void btnSetGas1Flow_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbSetGas1Flow.Text, 0, 100))
            {
                IonSrc.SetGas1StartFlow(double.Parse(tbSetGas1Flow.Text));
            }
        }

        private void btnSetGas2Flow_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbSetGas2Flow.Text, 0, 100))
            {
                IonSrc.SetGas2StartFlow(double.Parse(tbSetGas2Flow.Text));
            }
        }

        private void btnSetAnodeVoltage_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidInteger(tbSetAnodeVoltage.Text, 0, 0))
            {
                IonSrc.SetAnodeVoltage(int.Parse(tbSetAnodeVoltage.Text));
            }
        }

        private void btnSetAnodeCurrent_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbSetAnodeCurrent.Text, 0, 0))
            {
                IonSrc.SetAnodeCurrent(double.Parse(tbSetAnodeCurrent.Text));
            }
        }

        private void btnSetNeutralizerCurrent_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbSetNeutralizerCurrent.Text, 0, 0))
            {
                IonSrc.SetNeutralizerCurrent(double.Parse(tbSetNeutralizerCurrent.Text));
            }
        }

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
            MainWindow.WindowMap.Remove("ionsrc_test");
        }

        private void btnBeamOn_Click(object sender, RoutedEventArgs e)
        {
            IonSrc.SetOutput(1);
        }

        private void btnBeamOff_Click(object sender, RoutedEventArgs e)
        {
            IonSrc.SetOutput(0);
        }
    }
}
