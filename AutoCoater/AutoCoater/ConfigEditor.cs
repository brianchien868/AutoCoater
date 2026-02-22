using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.IO;

using CoaterLib;

namespace AutoCoater
{
    public partial class ConfigEditor : Form
    {
        private static readonly string BASE_CONFIG_DIR = VCUtils.CONFIG_DIR;
        private static readonly string CONFIG_FILE = BASE_CONFIG_DIR + "Config.txt";
        private static readonly string CONFIG_DELIMITER = "=";
        private static readonly string[] OPTICAL_MONITOR = { "Auto", "Manual", "None" };
        private static readonly string[] XTAL_MONITOR = { "Auto", "None" };
        private static readonly string[] VENT_MODE = { "Auto", "Manual" };
        private static readonly string[] SPEED_CHECK = { "Yes", "No" };
        private static readonly string[] VACUUM_UNIT = { "Torr", "Pa" };

        public ConfigEditor()
        {
            InitializeComponent();
            label1.Text = Resource.TextString.label_config_start_vacuum;
            label2.Text = Resource.TextString.label_config_pumptime;
            label3.Text = Resource.TextString.label_config_xtal_life;
            label4.Text = Resource.TextString.label_config_stable_time;
            label5.Text = Resource.TextString.label_config_polycold_temp;
            label6.Text = Resource.TextString.label_config_rotate_speed;
            label7.Text = Resource.TextString.label_config_ionsrc_shutter_delay;
            label8.Text = Resource.TextString.label_config_optical_monitor;
            label9.Text = Resource.TextString.label_config_xtal_monitor;
            label10.Text = Resource.TextString.label_config_vent_mode;
            label11.Text = Resource.TextString.label_config_speed_check;
            label12.Text = Resource.TextString.label_config_vacuum_unit;
            label13.Text = Resource.TextString.label_config_o2_increment;
            label14.Text = Resource.TextString.label_config_vacuum_increment;
            label15.Text = Resource.TextString.label_config_egun_increment;
            label16.Text = Resource.TextString.label_config_o2_factor;
            label17.Text = Resource.TextString.label_config_egun_low_factor;
            label18.Text = Resource.TextString.label_config_egun_high_factor;
            label19.Text = Resource.TextString.label_config_boat_low_factor;
            label20.Text = Resource.TextString.label_config_boat_high_factor;
            label21.Text = Resource.TextString.label_config_egun_high_max;
            label22.Text = Resource.TextString.label_config_egun_high_min;
            label23.Text = Resource.TextString.label_config_egun_low_max;
            label24.Text = Resource.TextString.label_config_egun_low_min;
            label25.Text = Resource.TextString.label_config_boat_high_max;
            label26.Text = Resource.TextString.label_config_boat_high_min;
            label27.Text = Resource.TextString.label_config_boat_low_max;
            label28.Text = Resource.TextString.label_config_boat_low_min;

            groupBox1.Text = Resource.TextString.group_parameter1;
            groupBox2.Text = Resource.TextString.group_parameter2;
            groupBox3.Text = Resource.TextString.group_adjust_increment;
            groupBox4.Text = Resource.TextString.group_adjust_factor;
            groupBox5.Text = Resource.TextString.group_power_limit;

            btnSave.Text = Resource.TextString.button_save;

            LoadConfig();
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
                }
                if (config.TryGetValue("PumpTime", out value))
                {
                    tbPumpTime.Text = value;
                }
                if (config.TryGetValue("XtalLife", out value))
                {
                    tbXtalLife.Text = value;
                }
                if (config.TryGetValue("StableTime", out value))
                {
                    tbStableTime.Text = value;
                }
                if (config.TryGetValue("PolycoldTemp", out value))
                {
                    tbPolycoldTemp.Text = value;
                }
                if (config.TryGetValue("RotateSpeed", out value))
                {
                    tbRotateSpeed.Text = value;
                }
                if (config.TryGetValue("IonSrcShutterDelay", out value))
                {
                    tbIonSrcShutterDelay.Text = value;
                }

                cbOpticalMonitor.Items.AddRange(OPTICAL_MONITOR);
                cbXtalMonitor.Items.AddRange(XTAL_MONITOR);
                cbVentMode.Items.AddRange(VENT_MODE);
                cbSpeedCheck.Items.AddRange(SPEED_CHECK);
                cbVacuumUnit.Items.AddRange(VACUUM_UNIT);
                if (config.TryGetValue("OpticalMonitor", out value))
                {
                    cbOpticalMonitor.Text = value;
                }
                if (config.TryGetValue("XtalMonitor", out value))
                {
                    cbXtalMonitor.Text = value;
                }
                if (config.TryGetValue("VentMode", out value))
                {
                    cbVentMode.Text = value;
                }
                if (config.TryGetValue("SpeedCheck", out value))
                {
                    cbSpeedCheck.Text = value;
                }
                if (config.TryGetValue("VacuumUnit", out value))
                {
                    cbVacuumUnit.Text = value;
                }

                if (config.TryGetValue("O2Increment", out value))
                {
                    tbO2Increment.Text = value;
                }
                if (config.TryGetValue("VacuumIncrement", out value))
                {
                    tbVacuumIncrement.Text = value;
                }
                if (config.TryGetValue("EGunIncrement", out value))
                {
                    tbEGunIncrement.Text = value;
                }

                if (config.TryGetValue("O2Factor", out value))
                {
                    tbO2Factor.Text = value;
                }
                if (config.TryGetValue("EGunLowFactor", out value))
                {
                    tbEGunLowFactor.Text = value;
                }
                if (config.TryGetValue("EGunHighFactor", out value))
                {
                    tbEGunHighFactor.Text = value;
                }
                if (config.TryGetValue("BoatLowFactor", out value))
                {
                    tbBoatLowFactor.Text = value;
                }
                if (config.TryGetValue("BoatHighFactor", out value))
                {
                    tbBoatHighFactor.Text = value;
                }

                if (config.TryGetValue("EGunHighMax", out value))
                {
                    tbEGunHighMax.Text = value;
                }
                if (config.TryGetValue("EGunHighMin", out value))
                {
                    tbEGunHighMin.Text = value;
                }
                if (config.TryGetValue("EGunLowMax", out value))
                {
                    tbEGunLowMax.Text = value;
                }
                if (config.TryGetValue("EGunLowMin", out value))
                {
                    tbEGunLowMin.Text = value;
                }
                if (config.TryGetValue("BoatHighMax", out value))
                {
                    tbBoatHighMax.Text = value;
                }
                if (config.TryGetValue("BoatHighMin", out value))
                {
                    tbBoatHighMin.Text = value;
                }
                if (config.TryGetValue("BoatLowMax", out value))
                {
                    tbBoatLowMax.Text = value;
                }
                if (config.TryGetValue("BoatLowMin", out value))
                {
                    tbBoatLowMin.Text = value;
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
                fs = new FileStream(CONFIG_FILE, FileMode.Open);
                sw = new StreamWriter(fs);

                sw.WriteLine("StartVacuum=" + tbStartVacuum.Text);
                sw.WriteLine("PumpTime=" + tbPumpTime.Text);
                sw.WriteLine("XtalLife=" + tbXtalLife.Text);
                sw.WriteLine("StableTime=" + tbStableTime.Text);
                sw.WriteLine("PolycoldTemp=" + tbPolycoldTemp.Text);
                sw.WriteLine("RotateSpeed=" + tbRotateSpeed.Text);
                sw.WriteLine("IonSrcShutterDelay=" + tbIonSrcShutterDelay.Text);
                sw.WriteLine("OpticalMonitor=" + cbOpticalMonitor.Text);
                sw.WriteLine("XtalMonitor=" + cbXtalMonitor.Text);
                sw.WriteLine("VentMode=" + cbVentMode.Text);
                sw.WriteLine("SpeedCheck=" + cbSpeedCheck.Text);
                sw.WriteLine("VacuumUnit=" + cbVacuumUnit.Text);
                sw.WriteLine("O2Increment=" + tbO2Increment.Text);
                sw.WriteLine("VacuumIncrement=" + tbVacuumIncrement.Text);
                sw.WriteLine("EGunIncrement=" + tbEGunIncrement.Text);
                sw.WriteLine("O2Factor=" + tbO2Factor.Text);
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

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (CheckConfig())
            {
                SaveConfig();
                MessageBox.Show("資料儲存完成", string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
