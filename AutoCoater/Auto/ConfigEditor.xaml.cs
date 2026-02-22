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

using System.IO;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// ConfigEditor.xaml 的互動邏輯
    /// </summary>
    public partial class ConfigEditor : Window, Language
    {
        private static readonly string[] OPTICAL_MONITOR = { "Auto", "Manual", "None" };
        private static readonly string[] XTAL_MONITOR = { "Auto", "None" };
        private static readonly string[] VENT_MODE = { "Auto", "Manual" };
        private static readonly string[] SPEED_CHECK = { "Yes", "No" };
        private static readonly string[] VACUUM_UNIT = { "Torr", "Pa" };

        private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "Config.txt";
        private static readonly string CONFIG_DELIMITER = "=";

        private MainWindow MainWin;
        private bool Modified;

        public ConfigEditor(MainWindow win = null)
        {
            InitializeComponent();

            this.MainWin = win;
            Modified = false;

            InitText();
            LoadConfig();
        }

        private void InitText()
        {
            //foreach (string s in OPTICAL_MONITOR)
            //{
            //    cbOpticalMonitor.Items.Add(s);
            //}
            //foreach (string s in XTAL_MONITOR)
            //{
            //    cbXtalMonitor.Items.Add(s);
            //}
            //foreach (string s in VENT_MODE)
            //{
            //    cbVentMode.Items.Add(s);
            //}
            //foreach (string s in SPEED_CHECK)
            //{
            //    cbSpeedCheck.Items.Add(s);
            //}
            //foreach (string s in VACUUM_UNIT)
            //{
            //    cbVacuumUnit.Items.Add(s);
            //}
        }

        private void LoadConfig()
        {
            FileStream fs = null;
            StreamReader sr = null;

            try
            {
                Dictionary<string, string> config = new Dictionary<string, string>();
                fs = new FileStream(CONFIG_FILE, FileMode.Open);
                sr = new StreamReader(fs);

                string line = string.Empty;
                while ((line = sr.ReadLine()) != null)
                {
                    string[] tokens = line.Split(CONFIG_DELIMITER.ToCharArray());
                    if (tokens.Length == 2)
                    {
                        config.Add(tokens[0], tokens[1]);
                    }
                }

                string value;
                if (config.TryGetValue("StartVacuum", out value))
                {
                    tbStartVacuum.Text = value;
                    tbStartVacuum.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("PumpTime", out value))
                {
                    tbPumpTime.Text = value;
                    tbPumpTime.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("XtalLife", out value))
                {
                    tbXtalLife.Text = value;
                    tbXtalLife.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("StableTime", out value))
                {
                    tbStableTime.Text = value;
                    tbStableTime.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("PolycoldTemp", out value))
                {
                    tbPolycoldTemp.Text = value;
                    tbPolycoldTemp.TextChanged += TextBoxTextChanged;
                }
                //if (config.TryGetValue("HeaterTempMax", out value))
                //{
                //    tbHeaterTempMax.Text = value;
                //}
                if (config.TryGetValue("RotateSpeed", out value))
                {
                    tbRotateSpeed.Text = value;
                    tbRotateSpeed.TextChanged += TextBoxTextChanged;
                }
                //if (config.TryGetValue("IonSrcShutterDelay", out value))
                //{
                //    tbIonSrcShutterDelay.Text = value;
                //}
                if (config.TryGetValue("PreDepositThicknessMax", out value))
                {
                    tbPreDepositThicknessMax.Text = value;
                    tbPreDepositThicknessMax.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("PreDepositThicknessMin", out value))
                {
                    tbPreDepositThicknessMin.Text = value;
                    tbPreDepositThicknessMin.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("RateControlDelay", out value))
                {
                    tbRateControlDelay.Text = value;
                    tbRateControlDelay.TextChanged += TextBoxTextChanged;
                }

                //if (config.TryGetValue("OpticalMonitor", out value))
                //{
                //    cbOpticalMonitor.Text = value;
                //}
                //if (config.TryGetValue("XtalMonitor", out value))
                //{
                //    cbXtalMonitor.Text = value;
                //}
                //if (config.TryGetValue("VentMode", out value))
                //{
                //    cbVentMode.Text = value;
                //}
                //if (config.TryGetValue("SpeedCheck", out value))
                //{
                //    cbSpeedCheck.Text = value;
                //}
                //if (config.TryGetValue("VacuumUnit", out value))
                //{
                //    cbVacuumUnit.Text = value;
                //}

                if (config.TryGetValue("O2Factor", out value))
                {
                    tbGasFactor.Text = value;
                    tbGasFactor.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("EGunLowFactor", out value))
                {
                    tbEGunLowFactor.Text = value;
                    tbEGunLowFactor.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("EGunHighFactor", out value))
                {
                    tbEGunHighFactor.Text = value;
                    tbEGunHighFactor.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatLowFactor", out value))
                {
                    tbBoatLowFactor.Text = value;
                    tbBoatLowFactor.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatHighFactor", out value))
                {
                    tbBoatHighFactor.Text = value;
                    tbBoatHighFactor.TextChanged += TextBoxTextChanged;
                }

                if (config.TryGetValue("O2Increment", out value))
                {
                    tbGasIncrement.Text = value;
                    tbGasIncrement.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("PowerIncrement", out value))
                {
                    tbPowerIncrement.Text = value;
                    tbPowerIncrement.TextChanged += TextBoxTextChanged;
                }

                if (config.TryGetValue("EGunHighMax", out value))
                {
                    tbEGunHighMax.Text = value;
                    tbEGunHighMax.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("EGunHighMin", out value))
                {
                    tbEGunHighMin.Text = value;
                    tbEGunHighMin.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("EGunLowMax", out value))
                {
                    tbEGunLowMax.Text = value;
                    tbEGunLowMax.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("EGunLowMin", out value))
                {
                    tbEGunLowMin.Text = value;
                    tbEGunLowMin.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatHighMax", out value))
                {
                    tbBoatHighMax.Text = value;
                    tbBoatHighMax.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatHighMin", out value))
                {
                    tbBoatHighMin.Text = value;
                    tbBoatHighMin.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatLowMax", out value))
                {
                    tbBoatLowMax.Text = value;
                    tbBoatLowMax.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("BoatLowMin", out value))
                {
                    tbBoatLowMin.Text = value;
                    tbBoatLowMin.TextChanged += TextBoxTextChanged;
                }
                if(config.TryGetValue("RatePID", out value))
                {
                    if(value == "true")
                        cbRatePIDEnable.IsChecked = true;
                    else
                        cbRatePIDEnable.IsChecked = false;
                }
                if (config.TryGetValue("RateKp", out value))
                {
                    tbRateKp.Text = value;
                    tbRateKp.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("RateKi", out value))
                {
                    tbRateKi.Text = value;
                    tbRateKi.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("RateKd", out value))
                {
                    tbRateKd.Text = value;
                    tbRateKd.TextChanged += TextBoxTextChanged;
                }
                if (config.TryGetValue("ConnChecktime", out value))
                {
                    tbConnChecktime.Text = value;
                    tbConnChecktime.TextChanged += TextBoxTextChanged;
                }
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("ConfigEditor -> LoadConfig(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);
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

        private void SaveConfig()
        {
            FileStream fs = null;
            StreamWriter sw = null;

            try
            {
                fs = new FileStream(CONFIG_FILE, FileMode.Create);
                sw = new StreamWriter(fs);

                sw.WriteLine("StartVacuum=" + tbStartVacuum.Text);
                sw.WriteLine("PumpTime=" + tbPumpTime.Text);
                sw.WriteLine("XtalLife=" + tbXtalLife.Text);
                sw.WriteLine("StableTime=" + tbStableTime.Text);
                sw.WriteLine("PolycoldTemp=" + tbPolycoldTemp.Text);
                //sw.WriteLine("HeaterTempMax=" + tbHeaterTempMax.Text);
                sw.WriteLine("RotateSpeed=" + tbRotateSpeed.Text);
                //sw.WriteLine("IonSrcShutterDelay=" + tbIonSrcShutterDelay.Text);
                sw.WriteLine("PreDepositThicknessMax=" + tbPreDepositThicknessMax.Text);
                sw.WriteLine("PreDepositThicknessMin=" + tbPreDepositThicknessMin.Text);
                sw.WriteLine("RateControlDelay=" + tbRateControlDelay.Text);
                //sw.WriteLine("OpticalMonitor=" + cbOpticalMonitor.Text);
                //sw.WriteLine("XtalMonitor=" + cbXtalMonitor.Text);
                //sw.WriteLine("VentMode=" + cbVentMode.Text);
                //sw.WriteLine("SpeedCheck=" + cbSpeedCheck.Text);
                //sw.WriteLine("VacuumUnit=" + cbVacuumUnit.Text);
                sw.WriteLine("O2Increment=" + tbGasIncrement.Text);
                sw.WriteLine("PowerIncrement=" + tbPowerIncrement.Text);
                sw.WriteLine("O2Factor=" + tbGasFactor.Text);
                sw.WriteLine("EGunLowFactor=" + tbEGunLowFactor.Text);
                sw.WriteLine("EGunHighFactor=" + tbEGunHighFactor.Text);
                sw.WriteLine("BoatLowFactor=" + tbBoatLowFactor.Text);
                sw.WriteLine("BoatHighFactor=" + tbBoatHighFactor.Text);
                sw.WriteLine("EGunHighMax=" + tbEGunHighMax.Text);
                sw.WriteLine("EGunHighMin=" + tbEGunHighMin.Text);
                sw.WriteLine("EGunLowMax=" + tbEGunLowMax.Text);
                sw.WriteLine("EGunLowMin=" + tbEGunLowMin.Text);
                sw.WriteLine("BoatHighMax=" + tbBoatHighMax.Text);
                sw.WriteLine("BoatHighMin=" + tbBoatHighMin.Text);
                sw.WriteLine("BoatLowMax=" + tbBoatLowMax.Text);
                sw.WriteLine("BoatLowMin=" + tbBoatLowMin.Text);
                sw.WriteLine("RatePID=" + Convert.ToString(cbRatePIDEnable.IsChecked == true ? "true" : "false"));
                sw.WriteLine("RateKp=" + tbRateKp.Text);
                sw.WriteLine("RateKi=" + tbRateKi.Text);
                sw.WriteLine("RateKd=" + tbRateKd.Text);
                sw.WriteLine("ConnChecktime=" + tbConnChecktime.Text);
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("ConfigEditor -> SaveConfig(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);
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

        private bool CheckConfig()
        {
            return true;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CheckConfig())
            {
                SaveConfig();
                MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
                Modified = false;

                UpdateParameters();
            }
        }

        private void UpdateParameters()
        {
            if (MainWin != null && MainWin.Process != null)
            {
                MainWin.Process.IsConfigDataChanged = true;
            }

            if (MainWin != null && MainWin.Process != null)
            {
                //MainWin.Process.dEGunHighReflectCoefficient = double.Parse(tbEGunHighFactor.Text);
                //MainWin.Process.dEGunHighReflectMaxPower = double.Parse(tbEGunHighMax.Text);
                //MainWin.Process.dEGunHighReflectMinPower = double.Parse(tbEGunHighMin.Text);
                //MainWin.Process.dEGunLowReflectCoefficient = double.Parse(tbEGunLowFactor.Text);
                //MainWin.Process.dEGunLowReflectMaxPower = double.Parse(tbEGunLowMax.Text);
                //MainWin.Process.dEGunLowReflectMinPower = double.Parse(tbEGunLowMin.Text);
                //MainWin.Process.dBoatHighReflectCoefficient = double.Parse(tbBoatHighFactor.Text);
                //MainWin.Process.dBoatHighReflectMaxPower = double.Parse(tbBoatHighMax.Text);
                //MainWin.Process.dBoatHighReflectMinPower = double.Parse(tbBoatHighMin.Text);
                //MainWin.Process.dBoatLowReflectCoefficient = double.Parse(tbBoatLowFactor.Text);
                //MainWin.Process.dBoatLowReflectMaxPower = double.Parse(tbBoatLowMax.Text);
                //MainWin.Process.dBoatLowReflectMinPower = double.Parse(tbBoatLowMin.Text);

                double value = 0;
                int iValue = 0;
                if (double.TryParse(tbEGunHighFactor.Text, out value))
                {
                    MainWin.Process.dEGunHighReflectCoefficient = value;
                }
                if (double.TryParse(tbEGunHighMax.Text, out value))
                {
                    MainWin.Process.dEGunHighReflectMaxPower = value;
                }
                if (double.TryParse(tbEGunHighMin.Text, out value))
                {
                    MainWin.Process.dEGunHighReflectMinPower = value;
                }
                if (double.TryParse(tbEGunLowFactor.Text, out value))
                {
                    MainWin.Process.dEGunLowReflectCoefficient = value;
                }
                if (double.TryParse(tbEGunLowMax.Text, out value))
                {
                    MainWin.Process.dEGunLowReflectMaxPower = value;
                }
                if (double.TryParse(tbEGunLowMin.Text, out value))
                {
                    MainWin.Process.dEGunLowReflectMinPower = value;
                }
                if (double.TryParse(tbBoatHighFactor.Text, out value))
                {
                    MainWin.Process.dBoatHighReflectCoefficient = value;
                }
                if (double.TryParse(tbBoatHighMax.Text, out value))
                {
                    MainWin.Process.dBoatHighReflectMaxPower = value;
                }
                if (double.TryParse(tbBoatHighMin.Text, out value))
                {
                    MainWin.Process.dBoatHighReflectMinPower = value;
                }
                if (double.TryParse(tbBoatLowFactor.Text, out value))
                {
                    MainWin.Process.dBoatLowReflectCoefficient = value;
                }
                if (double.TryParse(tbBoatLowMax.Text, out value))
                {
                    MainWin.Process.dBoatLowReflectMaxPower = value;
                }
                if (double.TryParse(tbBoatLowMin.Text, out value))
                {
                    MainWin.Process.dBoatLowReflectMinPower = value;
                }
                if(cbRatePIDEnable.IsChecked == true)
                {
                    MainWin.Process.bRatePIDControl = true;
                }
                if (double.TryParse(tbRateKp.Text, out value))
                {
                    MainWin.Process.dRateKp = value;
                }
                if (double.TryParse(tbRateKi.Text, out value))
                {
                    MainWin.Process.dRateKi = value;
                }
                if (double.TryParse(tbRateKd.Text, out value))
                {
                    MainWin.Process.dRateKd = value;
                }
                if (int.TryParse(tbConnChecktime.Text, out iValue))
                {
                    MainWin.Process.iConnChecktime = iValue;
                }
            }
        }

        private void TextBoxTextChanged(object sender, RoutedEventArgs e)
        {
            Modified = true;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("config_editor");
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (Modified)
            {
                e.Cancel = PromptSaveFile();
            }
        }

        private bool PromptSaveFile()
        {
            MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_config").ToString(),
                string.Empty, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (CheckConfig())
                {
                    SaveConfig();
                    MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
                    Modified = false;

                    UpdateParameters();
                }

                return false;
            }
            else if (result == MessageBoxResult.No)
            {
                return false;
            }
            else if (result == MessageBoxResult.Cancel)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        public void SetLanguage()
        {
            InitText();
        }

        private void cbRatePIDEnable_Checked(object sender, RoutedEventArgs e)
        {
            tbRateKp.IsEnabled = true;
            tbRateKi.IsEnabled = true;
            tbRateKd.IsEnabled = true;
        }
        private void cbRatePIDEnable_Unchecked(object sender, RoutedEventArgs e)
        {
            tbRateKp.IsEnabled = false;
            tbRateKi.IsEnabled = false;
            tbRateKd.IsEnabled = false;
        }

        //20250306 added by chiao
        private void tbXtalLife_TextChanged(object sender, TextChangedEventArgs e)
        {          
            string input = tbXtalLife.Text;
            if(string.IsNullOrEmpty(input))
            {
                return;
            }
            else if (!int.TryParse(input, out int intValue))
            {
                MessageBox.Show(string.Format("{0}不是整數。", input));
                return;
            }
        }
    }
}
