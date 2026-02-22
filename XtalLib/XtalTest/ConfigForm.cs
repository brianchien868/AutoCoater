using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using System.IO;

using CoaterLib;

namespace XtalLib
{
    public partial class ConfigForm : Form
    {
        private const string CONFIG_FILE = "XtalConfig.txt";
        private const char CONFIG_DELIMITER = '=';
        private FileStream ConfigFS;
        private StreamReader ConfigSR;
        private StreamWriter ConfigSW;

        public ConfigForm()
        {
            InitializeComponent();
        }

        private void Config_Load(object sender, EventArgs e)
        {
            try
            {
                ConfigFS = new FileStream(CONFIG_FILE, FileMode.Open);
                ConfigSR = new StreamReader(ConfigFS);
                Dictionary<string, string> config = new Dictionary<string,string>();
                string portName = "";
                string baudRate = "";
                string readTimeout = "";
                string writeTimeout = "";
                string testMode = "";
                string rateTolerance = "";
                string thicknessTolerance = "";
                string frequencyTolerance = "";
                string line;
                string[] tokens;
                while ((line = ConfigSR.ReadLine()) != null)
                {
                    tokens = line.Split(CONFIG_DELIMITER);
                    if (tokens.Length > 1)
                    {
                        config.Add(tokens[0], tokens[1]);
                    }
                }

                config.TryGetValue("PortName", out portName);
                config.TryGetValue("BaudRate", out baudRate);
                config.TryGetValue("ReadTimeout", out readTimeout);
                config.TryGetValue("WriteTimeout", out writeTimeout);
                config.TryGetValue("TestMode", out testMode);
                config.TryGetValue("RateTolerance", out rateTolerance);
                config.TryGetValue("ThicknessTolerance", out thicknessTolerance);
                config.TryGetValue("FrequencyTolerance", out frequencyTolerance);
                tbPortName.Text = portName;
                tbBaudRate.Text = baudRate;
                tbReadTimeout.Text = readTimeout;
                tbWriteTimeout.Text = writeTimeout;
                tbTestMode.Text = testMode;
                tbRateTolerance.Text = rateTolerance;
                tbThicknessTolerance.Text = thicknessTolerance;
                tbFrequencyTolerance.Text = frequencyTolerance;

                ConfigSR.Close();
                ConfigFS.Close();
            }
            catch (Exception ex)
            {
                VCUtils.Log("Config -> Config_Load(): " + ex.ToString(), DeviceType.Xtal);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                ConfigFS = new FileStream(CONFIG_FILE, FileMode.Create);
                ConfigSW = new StreamWriter(ConfigFS);
                ConfigSW.WriteLine("PortName" + CONFIG_DELIMITER + tbPortName.Text);
                ConfigSW.WriteLine("BaudRate" + CONFIG_DELIMITER + tbBaudRate.Text);
                ConfigSW.WriteLine("ReadTimeout" + CONFIG_DELIMITER + tbReadTimeout.Text);
                ConfigSW.WriteLine("WriteTimeout" + CONFIG_DELIMITER + tbWriteTimeout.Text);
                ConfigSW.WriteLine("TestMode" + CONFIG_DELIMITER + tbTestMode.Text);
                ConfigSW.WriteLine("RateTolerance" + CONFIG_DELIMITER + tbRateTolerance.Text);
                ConfigSW.WriteLine("ThicknessTolerance" + CONFIG_DELIMITER + tbThicknessTolerance.Text);
                ConfigSW.WriteLine("FrequencyTolerance" + CONFIG_DELIMITER + tbFrequencyTolerance.Text);

                ConfigSW.Close();
                ConfigFS.Close();
            }
            catch (Exception ex)
            {
                VCUtils.Log("Config -> btnSave_Click(): " + ex.ToString(), DeviceType.Xtal);
            }
            finally
            {
                Close();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
