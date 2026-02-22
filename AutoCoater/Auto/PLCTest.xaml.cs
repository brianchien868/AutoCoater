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

using PLCLib;
using CoaterLib;
using System.IO;
using Gigasoft.ProEssentials.Enums;

namespace Auto
{
    /// <summary>
    /// PLCTest.xaml 的互動邏輯
    /// </summary>
    public partial class PLCTest : Window, Language
    {
        private readonly string CONFIG_FILE = Resource.CONFIG_DIR + "PLCConfig.txt";
        private readonly string ADDRESS_FILE = Resource.CONFIG_DIR + "PLCAddress.txt";
        private readonly string PUMPINGDATA_FILE = Resource.CONFIG_DIR + "PumpingData.txt";
        private readonly string EGUN_FILE = Resource.CONFIG_DIR + "EGun.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private readonly string STATUS_TIMER_TAG = "PLCTest_StatusTimer";
        private readonly string DATA_TIMER_TAG = "PLCTest_DataTimer";
        private readonly string POWER_TIMER_TAG = "PLCTest_PowerTimer";
        private const int STATUS_TIMER_INTERVAL = 250;
        private const int DATA_TIMER_INTERVAL = 250;
        private const int POWER_TIMER_INTERVAL = 1000;

        private MicrexSX PLC;
        private System.Diagnostics.Stopwatch PLCStopwatch;
        private long lStatusTimerID;
        private long lDataTimerID;
        private long lPowerTimerID;
        private int iDataTimerCounter;
        private double dChamberVacuum;
        private double dChamberGas;
        private int iCrucibleNo;
        private int iCrystalNo;
        private double dPolycoldTemp;
        private double dRotateSpeed;
        private double dHeaterTemp;
        private int iPumpTime;
        private double dPowerIncrement;
        private double dCurrentPower;
        private int iCurrentTime;
        private double dPowerSet;
        private int iCurrentGun = 0;

        private const int MAX_DATA_POINT = 10000;
        private PLCState PLCCurrentState = PLCState.Close;
        private double[] DataX;
        private double[] DataY1, DataY2;
        private bool bTimerTicking = false;
        private int datacount = 0;
        private int TotalPoints;
        private int SubsetIndex = 0;

        public PLCTest()
        {
            InitializeComponent();

            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;

            CommandList.Items.Add("Chamber Vacuum");
            CommandList.Items.Add("Polycold Temp");
            CommandList.Items.Add("Rotate Speed");
            CommandList.Items.Add("Heater Temp");
            CommandList.Items.Add("Gas Flow");
            CommandList.Items.Add("Pump Time");
            CommandList.Items.Add("Crucible1 Position");
            CommandList.Items.Add("Crucible2 Position");
            CommandList.Items.Add(new Separator());
            CommandList.Items.Add("EGun Power On");
            CommandList.Items.Add("EGun Power Off");
            CommandList.Items.Add("Gun2 ACC On");
            CommandList.Items.Add("Gun2 Fil On");
            CommandList.Items.Add("Gun2 Off");
            CommandList.Items.Add("Shutter1 On");
            CommandList.Items.Add("Shutter1 Off");
            CommandList.Items.Add("Shutter2 On");
            CommandList.Items.Add("Shutter2 Off");
            CommandList.Items.Add("Shutter3 On");
            CommandList.Items.Add("Shutter3 Off");
            CommandList.Items.Add("Shutter4 On");
            CommandList.Items.Add("Shutter4 Off");
            CommandList.Items.Add("Left Masker On");
            CommandList.Items.Add("Left Masker Off");
            CommandList.Items.Add("Right Masker On");
            CommandList.Items.Add("Right Masker Off");
            CommandList.Items.Add("Gas On");
            CommandList.Items.Add("Gas Off");

            //PLC = new MicrexSX(CONFIG_FILE, EGUN_FILE, CONFIG_DELIMITER);
            PLCStopwatch = new System.Diagnostics.Stopwatch();
            lStatusTimerID = TimerManager.AddUITimer(STATUS_TIMER_TAG, STATUS_TIMER_INTERVAL, StatusTimerTask);
            lDataTimerID = TimerManager.AddTimer(DATA_TIMER_TAG, DATA_TIMER_INTERVAL, DataTimerTask);
            lPowerTimerID = TimerManager.AddTimer(POWER_TIMER_TAG, POWER_TIMER_INTERVAL, PowerTimerTask);

            DataX = new double[MAX_DATA_POINT];
            DataY1 = new double[MAX_DATA_POINT];
            DataY2 = new double[MAX_DATA_POINT];

            Connect();
            InitText();

            ReloadPumpCurve();
        }

        private void InitText()
        {
            btnConnect.Visibility = System.Windows.Visibility.Hidden;
            btnReset.Visibility = System.Windows.Visibility.Hidden;
            btnLeftMaskerOn.Visibility = System.Windows.Visibility.Hidden;
            btnRightMaskerOn.Visibility = System.Windows.Visibility.Hidden;
            //btnShutter3Open.Visibility = System.Windows.Visibility.Hidden;
            //btnBoatS3On.Visibility = System.Windows.Visibility.Hidden;
            //btnBoatS4On.Visibility = System.Windows.Visibility.Hidden;
            GunList.SelectedIndex = 0;
        }
        private void InitPlot()
        {
            PumpCurve.SetTitles(this.FindResource("plot_label_pumping_curve").ToString(), string.Empty);
            PumpCurve.SetXAxisLabel(string.Empty);

            //PumpCurve.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
            PumpCurve.ClearGraphs();
            PumpCurve.SetDataPoints(MAX_DATA_POINT);
            PumpCurve.AddGraph(false, true, true);

            PumpCurve.Graph(0).SetLegendColor(Colors.Green);
            PumpCurve.Graph(0).SetYAxisColor(Colors.Green);
            PumpCurve.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_vacuum").ToString());
            //PumpCurve.Graph(0).SetYAxisRange(Math.Pow(10, -8), Math.Pow(10, -5));
            PumpCurve.Graph(0).SetYAxisRange(Math.Pow(10, -7), Math.Pow(10, -5));
            PumpCurve.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            PumpCurve.RePlot();
        }
        private void ReloadPumpCurve()
        {
            InitPlot();
            ReadTextFile(PUMPINGDATA_FILE);
            InitPumpData();
        }
        private void StatusTimerTask()
        {
            datacount++;
            lblChamberVacuum.Content = this.FindResource("label_test_chamber_vacuum").ToString()
                + dChamberVacuum.ToString("0.0E+0");
            lblChamberGas.Content = this.FindResource("label_test_chamber_gas").ToString()
                + dChamberGas.ToString("0.0");
            lblCrucibleNo.Content = this.FindResource("label_test_crucible_number").ToString()
                + iCrucibleNo;
            lblCrystalNo.Content = this.FindResource("label_test_crystal_number").ToString()
                + iCrystalNo;
            lblPolycoldTemp.Content = this.FindResource("label_test_polycold_temp").ToString()
                + dPolycoldTemp.ToString("0.0");
            lblRotateSpeed.Content = this.FindResource("label_test_rotate_speed").ToString()
                + dRotateSpeed.ToString("0.0");
            lblHeaterTemp.Content = this.FindResource("label_test_heater_temp").ToString()
                + dHeaterTemp.ToString("0.0");

            int hour = (int)(iPumpTime / 60.0);
            int minute = (int)(iPumpTime % 60);
            lblPumpTime.Content = this.FindResource("label_test_pump_time").ToString()
                + hour + " h " + minute + " m";

            //lblInfo.Content = "Power: " + dCurrentPower.ToString("0.00");
            lblPower.Content = this.FindResource("label_test_power").ToString() + "  " + dCurrentPower.ToString("0.00");
            lblTime.Content = this.FindResource("label_test_time").ToString() + "  " + iCurrentTime;
            if (datacount % 4 == 0) //250ms * 4 = 1s
            {
                if (dChamberVacuum < (1 * Math.Pow(10, -4)))
                {
                    RealtimePumpData(datacount/4, dChamberVacuum);
                    DataY2[datacount/4] = dChamberVacuum;
                }
            }
            //tbAlarmCode.Text = PLC.GetPlcAlarm().ToString(); //20250410 remove by chiao: 暫不使用
        }
        private void RealtimePumpData(int count, double vacuum)
        {
            PumpCurve.Graph(SubsetIndex).AddData(count, vacuum);
            PumpCurve.RePlot();
        }
        private void DataTimerTask()
        {
            if (iDataTimerCounter == 0)
            {
                dChamberVacuum = PLC.dChamberVacuum;
            }
            else if (iDataTimerCounter == 1)
            {
                dChamberGas = PLC.dGasFlow;
            }
            else if (iDataTimerCounter == 2)
            {
                iCrucibleNo = PLC.iCrucible2Position;
            }
            else if (iDataTimerCounter == 3)
            {
                iCrystalNo = PLC.iCrystalNo;
            }
            else if (iDataTimerCounter == 4)
            {
                dPolycoldTemp = PLC.dPolycoldTemp;
            }
            else if (iDataTimerCounter == 5)
            {
                dRotateSpeed = PLC.dRotateSpeed;
            }
            else if (iDataTimerCounter == 6)
            {
                dHeaterTemp = PLC.dHeaterTemp;
            }
            else if (iDataTimerCounter == 7)
            {
                iPumpTime = PLC.iPumpTime;
            }

            if (iDataTimerCounter >= 7)
            {
                iDataTimerCounter = 0;
            }
            else
            {
                iDataTimerCounter++;
            }
        }

        private void PowerTimerTask()
        {
            if (dPowerIncrement == 0)
            {
                return;
            }

            iCurrentTime += (POWER_TIMER_INTERVAL / 1000);
            dCurrentPower += dPowerIncrement;
            if (dCurrentPower >= dPowerSet)
            {
                dCurrentPower = dPowerSet;
                dPowerIncrement = 0;
            }

            PLC.SetEGunPower(iCurrentGun, dCurrentPower);
        }

        private bool IsConnected()
        {
            if (PLC != null && PLC.IsPLCOpen)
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
                    if (PLC == null)
                    {
                        PLC = new MicrexSX(CONFIG_FILE, ADDRESS_FILE, EGUN_FILE, CONFIG_DELIMITER);
                        //Device.SetPLC(CONFIG_FILE, ADDRESS_FILE, EGUN_FILE, CONFIG_DELIMITER);
                        //PLC = Device.PLC;
                    }
                    PLC.OpenPLC();

                }
                catch (Exception ex)
                {
                    VCUtils.Log("PLCTest -> Connect(): " + ex.ToString(), DeviceType.AutoCoater);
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
                    StopPLC();
                    PLC.ClosePLC();
                    //PLC = null;
                }
                catch (Exception ex)
                {
                    VCUtils.Log("PLCTest -> Disconnect(): " + ex.ToString(), DeviceType.AutoCoater);
                    return;
                }
            }
            btnSend.IsEnabled = false;
            btnStart.IsEnabled = false;
            btnReset.IsEnabled = false;
            btnStop.IsEnabled = false;
            btnConnect.Content = this.FindResource("button_connect").ToString();
        }

        private void StartPLC()
        {
            //PLC.StartPLC();
            bTimerTicking = true;

            if (TimerManager.GetTimerState(lDataTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.StartTimer(lDataTimerID);
            }

            if (TimerManager.GetUITimerState(lStatusTimerID) == TimerManager.STATE_CREATED)
            {
                SubsetIndex++;
                PumpCurve.AddGraph(false, true, true);

                TimerManager.StartUITimer(lStatusTimerID);
            }
        }

        private void ResetPLC()
        {
            StopPLC();
        }

        private void StopPLC()
        {
            bTimerTicking = false;
            if (TimerManager.GetTimerState(lPowerTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopTimer(lPowerTimerID);
            }

            if (TimerManager.GetUITimerState(lStatusTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopUITimer(lStatusTimerID);
                InitPlot();
            }

            if (TimerManager.GetTimerState(lDataTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopTimer(lDataTimerID);
            }

            //PLC.StopPLC();
        }

        private void SendCommand()
        {
            try
            {
                switch (tbCommand.Text)
                {
                    case "Chamber Vacuum":
                        LogList.Items.Insert(0, "Chamber Vacuum: " + PLC.GetChamberVacuum().ToString("0.0E+0"));
                        break;
                    case "Polycold Temp":
                        LogList.Items.Insert(0, "Polycold Temp: " + PLC.GetPolycoldTemp().ToString("0.0"));
                        break;
                    case "Rotate Speed":
                        LogList.Items.Insert(0, "Rotate Speed: " + PLC.GetRotateSpeed().ToString("0.0"));
                        break;
                    case "Heater Temp":
                        LogList.Items.Insert(0, "Heater Temp: " + PLC.GetHeaterTemp().ToString("0.0"));
                        break;
                    case "Gas Flow":
                        LogList.Items.Insert(0, "Gas Flow: " + PLC.GetChamberGasFlow().ToString("0.0"));
                        break;
                    case "Pump Time":
                        LogList.Items.Insert(0, "Pump Time: " + PLC.GetPumpTime());
                        break;
                    case "Crucible1 Position":
                        LogList.Items.Insert(0, "Crucible 1: " + PLC.GetCrucible1Position());
                        break;
                    case "Crucible2 Position":
                        LogList.Items.Insert(0, "Crucible 2: " + PLC.GetCrucible2Position());
                        break;
                    case "EGun Power On":
                        PLC.EGunPowerOn();
                        break;
                    case "EGun Power Off":
                        PLC.EGunPowerOff();
                        break;
                    case "Gun2 ACC On":
                        PLC.Gun2ACCOn();
                        break;
                    case "Gun2 Fil On":
                        PLC.Gun2FILOn();
                        break;
                    case "Gun 2 Off":
                        PLC.Gun2Off();
                        break;
                    case "Shutter1 On":
                        PLC.Shutter1On();
                        break;
                    case "Shutter1 Off":
                        PLC.Shutter1Off();
                        break;
                    case "Shutter2 On":
                        PLC.Shutter2On();
                        break;
                    case "Shutter2 Off":
                        PLC.Shutter2Off();
                        break;
                    case "Shutter3 On":
                        PLC.Shutter3On();
                        break;
                    case "Shutter3 Off":
                        PLC.Shutter3Off();
                        break;
                    case "Shutter4 On":
                        PLC.Shutter4On();
                        break;
                    case "Shutter4 Off":
                        PLC.Shutter4Off();
                        break;
                    case "Left Masker On":
                        PLC.Masker1On();
                        break;
                    case "Left Masker Off":
                        PLC.Masker1Off();
                        break;
                    case "Right Masker On":
                        PLC.Masker2On();
                        break;
                    case "Right Masker Off":
                        PLC.Masker2Off();
                        break;
                    case "Gas On":
                        PLC.ChamberGasOn(1);
                        break;
                    case "Gas Off":
                        PLC.ChamberGasOff(1);
                        break;
                    default:
                        long id;
                        string response;
                        if (tbValue.Text == string.Empty)
                        {
                            id = PLC.SetCommand("Read", tbCommand.Text, null, 2);
                            response = PLC.GetResponse(id);
                            StringBuilder value = new StringBuilder();
                            if (response != null)
                            {
                                string[] tokens = response.Split(',');
                                for (int i = 0; i < tokens.Length; i++)
                                {
                                    value.Append(Convert.ToInt16(tokens[i], 16));
                                    if (i == tokens.Length - 1)
                                    {
                                        //value.Append(Environment.NewLine);
                                    }
                                    else if ((i + 1) % 10 == 0)
                                    {
                                        value.Append(";" + Environment.NewLine);
                                    }
                                    else
                                    {
                                        value.Append(",");
                                    }
                                }
                            }
                            LogList.Items.Insert(0, "id(" + id + "): " + value.ToString());
                        }
                        else
                        {
                            id = PLC.SetCommand("Write", tbCommand.Text, tbValue.Text, 1);
                            response = PLC.GetResponse(id);
                            if (response != null)
                            {
                                LogList.Items.Insert(0, "id(" + id + "): " + response);
                            }
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("PLCTest -> SendCommand(): " + ex.ToString(), DeviceType.AutoCoater);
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
            StartPLC();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            ResetPLC();
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            StopPLC();
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            SendCommand();
        }

        private void btnChamberGasOn_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnChamberGasOn.Content.ToString() == this.FindResource("button_chamber_gas_on").ToString())
            {
                PLC.ChamberGasOn(1);
                btnChamberGasOn.Content = this.FindResource("button_chamber_gas_off").ToString();
            }
            else if (btnChamberGasOn.Content.ToString() == this.FindResource("button_chamber_gas_off").ToString())
            {
                PLC.ChamberGasOff(1);
                btnChamberGasOn.Content = this.FindResource("button_chamber_gas_on").ToString();
            }
        }

        private void btnIonSrcGasOn_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnIonSrcGasOn.Content.ToString() == this.FindResource("button_ionsrc_gas_on").ToString())
            {
                PLC.IonSrcGasOn();
                btnIonSrcGasOn.Content = this.FindResource("button_ionsrc_gas_off").ToString();
            }
            else if (btnIonSrcGasOn.Content.ToString() == this.FindResource("button_ionsrc_gas_off").ToString())
            {
                PLC.IonSrcGasOff();
                btnIonSrcGasOn.Content = this.FindResource("button_ionsrc_gas_on").ToString();
            }
        }

        private void btnLeftMaskerOn_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnLeftMaskerOn.Content.ToString() == this.FindResource("button_left_masker_on").ToString())
            {
                PLC.Masker1On();
                btnLeftMaskerOn.Content = this.FindResource("button_left_masker_off").ToString();
            }
            else if (btnLeftMaskerOn.Content.ToString() == this.FindResource("button_left_masker_off").ToString())
            {
                PLC.Masker1Off();
                btnLeftMaskerOn.Content = this.FindResource("button_left_masker_on").ToString();
            }
        }

        private void btnRightMaskerOn_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnRightMaskerOn.Content.ToString() == this.FindResource("button_right_masker_on").ToString())
            {
                PLC.Masker2On();
                btnRightMaskerOn.Content = this.FindResource("button_right_masker_off").ToString();
            }
            else if (btnRightMaskerOn.Content.ToString() == this.FindResource("button_right_masker_off").ToString())
            {
                PLC.Masker2Off();
                btnRightMaskerOn.Content = this.FindResource("button_right_masker_on").ToString();
            }
        }

        private void btnShutter1Open_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnShutter1Open.Content.ToString() == this.FindResource("button_shutter1_on").ToString())
            {
                PLC.Shutter1On();
                btnShutter1Open.Content = this.FindResource("button_shutter1_off").ToString();
            }
            else if (btnShutter1Open.Content.ToString() == this.FindResource("button_shutter1_off").ToString())
            {
                PLC.Shutter1Off();
                btnShutter1Open.Content = this.FindResource("button_shutter1_on").ToString();
            }
        }

        private void btnShutter2Open_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnShutter2Open.Content.ToString() == this.FindResource("button_shutter2_on").ToString())
            {
                PLC.Shutter2On();
                btnShutter2Open.Content = this.FindResource("button_shutter2_off").ToString();
            }
            else if (btnShutter2Open.Content.ToString() == this.FindResource("button_shutter2_off").ToString())
            {
                PLC.Shutter2Off();
                btnShutter2Open.Content = this.FindResource("button_shutter2_on").ToString();
            }
        }

        private void btnShutter3Open_Click_1(object sender, RoutedEventArgs e)
        {
            if (btnShutter3Open.Content.ToString() == this.FindResource("button_shutter3_on").ToString())
            {
                PLC.Shutter3On();
                btnShutter3Open.Content = this.FindResource("button_shutter3_off").ToString();
            }
            else if (btnShutter3Open.Content.ToString() == this.FindResource("button_shutter3_off").ToString())
            {
                PLC.Shutter3Off();
                btnShutter3Open.Content = this.FindResource("button_shutter3_on").ToString();
            }
        }

        private void btnEGunPowerOn_Click(object sender, RoutedEventArgs e)
        {
            PLC.EGunPowerOn();
        }

        private void btnGun2ACCOn_Click(object sender, RoutedEventArgs e)
        {
            PLC.Gun2ACCOn();
        }

        private void btnGun2FILOn_Click(object sender, RoutedEventArgs e)
        {
            PLC.Gun2FILOn();
        }

        private void btnGun2Off_Click(object sender, RoutedEventArgs e)
        {
            PLC.Gun2Off();
        }

        private void btnEGunPowerOff_Click(object sender, RoutedEventArgs e)
        {
            PLC.EGunPowerOff();
        }

        private void btnGun2Sweep_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidInteger(tbGun2Sweep.Text, 0, 0))
            {
                PLC.SetGun2Sweep(int.Parse(tbGun2Sweep.Text));
            }
        }

        private void btnGun2Crucible_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidInteger(tbGun2Crucible.Text, 0, 0))
            {
                PLC.SetCrucible2Position(int.Parse(tbGun2Crucible.Text));
            }
        }

        private void btnGun2SetPower_Click(object sender, RoutedEventArgs e)
        {
            if (iCurrentGun == 0)
            {
                return;
            }

            if (VCUtils.IsValidNumber(tbGun2SetPower.Text, 0, 10) && VCUtils.IsValidInteger(tbGun2TimeInterval.Text, 0, 60))
            {
                iCurrentTime = 0;
                dCurrentPower = 0;
                dPowerSet = double.Parse(tbGun2SetPower.Text);
                dPowerIncrement = dPowerSet / double.Parse(tbGun2TimeInterval.Text);

                if (TimerManager.GetTimerState(lPowerTimerID) == TimerManager.STATE_DISPOSED)
                {
                    lPowerTimerID = TimerManager.AddTimer(POWER_TIMER_TAG, POWER_TIMER_INTERVAL, PowerTimerTask);
                }
                else if (TimerManager.GetTimerState(lPowerTimerID) != TimerManager.STATE_CREATED)
                {
                    TimerManager.StopTimer(lPowerTimerID);
                }

                TimerManager.StartTimer(lPowerTimerID);
            }

        }

        private void btnGun2ZeroPower_Click(object sender, RoutedEventArgs e)
        {
            if (TimerManager.GetTimerState(lPowerTimerID) != TimerManager.STATE_CREATED)
            {
                TimerManager.StopTimer(lPowerTimerID);
            }

            iCurrentTime = 0;
            dPowerSet = dCurrentPower = dPowerIncrement = 0;
            PLC.SetEGunPower(iCurrentGun, dPowerSet);
        }

        private void btnBoatS1On_Click(object sender, RoutedEventArgs e)
        {
            if (btnBoatS1On.Content.ToString() == this.FindResource("button_boat_s1_on").ToString())
            {
                PLC.BoatS1On();
                btnBoatS1On.Content = this.FindResource("button_boat_s1_off").ToString();
            }
            else if (btnBoatS1On.Content.ToString() == this.FindResource("button_boat_s1_off").ToString())
            {
                PLC.BoatS1Off();
                btnBoatS1On.Content = this.FindResource("button_boat_s1_on").ToString();
            }
        }

        private void btnBoatS2On_Click(object sender, RoutedEventArgs e)
        {
            if (btnBoatS2On.Content.ToString() == this.FindResource("button_boat_s2_on").ToString())
            {
                PLC.BoatS2On();
                btnBoatS2On.Content = this.FindResource("button_boat_s2_off").ToString();
            }
            else if (btnBoatS2On.Content.ToString() == this.FindResource("button_boat_s2_off").ToString())
            {
                PLC.BoatS2Off();
                btnBoatS2On.Content = this.FindResource("button_boat_s2_on").ToString();
            }
        }

        private void btnBoatS3On_Click(object sender, RoutedEventArgs e)
        {
            if (btnBoatS3On.Content.ToString() == this.FindResource("button_boat_s3_on").ToString())
            {
                PLC.BoatS3On();
                btnBoatS3On.Content = this.FindResource("button_boat_s3_off").ToString();
            }
            else if (btnBoatS3On.Content.ToString() == this.FindResource("button_boat_s3_off").ToString())
            {
                PLC.BoatS3Off();
                btnBoatS3On.Content = this.FindResource("button_boat_s3_on").ToString();
            }
        }

        private void btnBoatS4On_Click(object sender, RoutedEventArgs e)
        {
            if (btnBoatS4On.Content.ToString() == this.FindResource("button_boat_s4_on").ToString())
            {
                PLC.BoatS4On();
                btnBoatS4On.Content = this.FindResource("button_boat_s4_off").ToString();
            }
            else if (btnBoatS4On.Content.ToString() == this.FindResource("button_boat_s4_off").ToString())
            {
                PLC.BoatS4Off();
                btnBoatS4On.Content = this.FindResource("button_boat_s4_on").ToString();
            }
        }

        private void GunList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            //20231103 revised by chiao
            string gun = GunList.SelectedItem.ToString();
            if (gun == "EGun1" || gun == "EGun2")
            {
                iCurrentGun = PLC.EGun2Shutter;
            }
            else if (gun == "S1BOAT" || gun == "S2BOAT" || gun == "S3BOAT" || gun == "S4BOAT")
            {
                iCurrentGun = PLC.BoatShutter;
            }
            //20231103 deleted by chiao
            //int gun = GunList.SelectedIndex;
            //if (gun == 0 || gun ==1) //20231103 revised by chiao
            //{
            //    iCurrentGun = PLC.EGun2Shutter;
            //}
            //else if (gun == 2 || gun == 3) //20231103 revised by chiao
            //{
            //    iCurrentGun = PLC.BoatShutter;
            //}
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
            TimerManager.RemoveTimer(lPowerTimerID);
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("plc_test");
        }
        private void btnBiasOn_Click(object sender, RoutedEventArgs e)
        {
            if (btnBiasOn.Content.ToString() == this.FindResource("button_bias_on").ToString())
            {
                PLC.BiasOn();
                btnBiasOn.Content = this.FindResource("button_bias_off").ToString();
            }
            else if (btnBiasOn.Content.ToString() == this.FindResource("button_bias_off").ToString())
            {
                PLC.BiasOff();
                btnBiasOn.Content = this.FindResource("button_bias_on").ToString();
            }
        }

        private void btnSetBias_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbBiasSetPower.Text, 0, 0))
            {
                PLC.SetBiasVoltage(double.Parse(tbBiasSetPower.Text));
            }
        }

        private void btnBiasZero_Click(object sender, RoutedEventArgs e)
        {
            PLC.SetBiasVoltage(0);
        }
        private void btnSetChamberGas_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidNumber(tbSetChamberGas.Text, 0, 0))
            {
                PLC.SetChamberGasFlow(int.Parse(tbSetChamberGas.Text));
            }
        }

        private void btnCrystalSwitch_Click(object sender, RoutedEventArgs e)
        {
            PLC.CrystalSwitch();
        }
        public void SetLanguage()
        {
            InitText();
        }

        private void btnImport_Click(object sender, RoutedEventArgs e)
        {
            ReloadPumpCurve();
            OpenFile();
        }
        private void btnClearPlot_Click(object sender, RoutedEventArgs e)
        {
            ReloadPumpCurve();
            if (bTimerTicking)
            {
                SubsetIndex++;
                PumpCurve.AddGraph(false, true, true);
            }

        }
        private void btnPumpStart_Click(object sender, RoutedEventArgs e)
        {

        }

        private void btnSavePump_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog();
            dialog.FileName = "PumpingData"; // Default file name
            dialog.DefaultExt = ".txt"; // Default file extension
            dialog.Filter = "Text documents (.txt)|*.txt"; // Filter files by extension
            bool? result = dialog.ShowDialog();

            if (result == true)
            {
                    string filename = dialog.FileName;
                    WriteTextFile(filename);
            }
        }
        private void WriteTextFile(string file)
        {
            FileStream fs = null;
            StreamWriter sw = null;

            try
            {
                fs = new FileStream(file, FileMode.Create);
                sw = new StreamWriter(fs);
                for (int i = 0; i < DataY2.Length; i++)
                {
                    if (DataY2[i] !=0)
                        sw.WriteLine(i.ToString()+ "\t" + DataY2[i].ToString("E"));
                }
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("PumpingCurve -> WriteTextFile(): " + ex.ToString(), CoaterLib.DeviceType.Data);
            }
            finally
            {
                if (sw != null)
                {
                    sw.Close();
                    sw = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }
        }
        private void OpenFile()
        {
            // Configure open file dialog box
            var dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.FileName = "Document"; // Default file name
            dialog.DefaultExt = ".txt"; // Default file extension
            dialog.Filter = "Text documents (.txt)|*.txt"; // Filter files by extension

            // Show open file dialog box
            bool? result = dialog.ShowDialog();

            // Process open file dialog box results
            if (result == true)
            {
                // Open document
                string filename = dialog.FileName;
                ReadTextFile(filename);
                AddPumpData();
            }
        }
        private void AddPumpData()
        {
            SubsetIndex++;
            PumpCurve.AddGraph();
            for (int i = 0; i < TotalPoints; i++)
            {
                PumpCurve.Graph(SubsetIndex).AddData(DataX[i], DataY1[i]);
            }
            PumpCurve.Graph(SubsetIndex).SetYAxisRange(Math.Pow(10, -7), Math.Pow(10, -5));
            PumpCurve.RePlot();
        }
        private void ReadTextFile(string file)
        {
            FileStream fs = null;
            StreamReader sr = null;

            try
            {
                fs = new FileStream(file, FileMode.Open);
                sr = new StreamReader(fs);
                string line = null;
                TotalPoints = 0;
                while ((line = sr.ReadLine()) != null)
                {
                    string[] data = line.Split('\t');
                    if (data.Length == 2)
                    {
                        DataX[TotalPoints] = double.Parse(data[0]);
                        DataY1[TotalPoints] = double.Parse(data[1]);

                        TotalPoints++;
                    }
                }

            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("PumpingCurve -> ReadTextFile(): " + ex.ToString(), CoaterLib.DeviceType.Data);
            }
            finally
            {
                if (sr != null)
                {
                    sr.Close();
                    sr = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }
        }

        private void btnOffAlarm_Click(object sender, RoutedEventArgs e)
        {
            PLC.SetPlcAlarm(0);
        }

        private void InitPumpData()
        {

            SubsetIndex = 0;
            datacount = 0;
            for (int i = 0; i < TotalPoints; i++)
            {
                PumpCurve.Graph(SubsetIndex).AddData(DataX[i], DataY1[i]);
            }
            PumpCurve.Graph(SubsetIndex).SetYAxisRange(Math.Pow(10, -7), Math.Pow(10, -5));
            PumpCurve.RePlot();
        }
    }
}
