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

namespace IonSrcLib
{
    public partial class ConfigForm : Form
    {
        private const string CONFIG_FILE = "IonConfig.txt";
        private const char CONFIG_DELIMITER = '=';
        private FileStream ConfigFS;
        private StreamReader ConfigSR;
        private StreamWriter ConfigSW;

        public ConfigForm()
        {
            InitializeComponent();
        }

        private void ConfigForm_Load(object sender, EventArgs e)
        {
            try
            {
                ConfigFS = new FileStream(CONFIG_FILE, FileMode.Open);
                ConfigSR = new StreamReader(ConfigFS);
                Dictionary<string, string> config = new Dictionary<string, string>();
                string portName = "";
                string baudRate = "";
                string readTimeout = "";
                string writeTimeout = "";
                string voltageTolerance = "";
                string currentTolerance = "";
                string flowTolerance = "";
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
                config.TryGetValue("VoltageTolerance", out voltageTolerance);
                config.TryGetValue("CurrentTolerance", out currentTolerance);
                config.TryGetValue("FlowTolerance", out flowTolerance);
                tbPortName.Text = portName;
                tbBaudRate.Text = baudRate;
                tbReadTimeout.Text = readTimeout;
                tbWriteTimeout.Text = writeTimeout;
                tbVoltageTolerance.Text = voltageTolerance;
                tbCurrentTolerance.Text = currentTolerance;
                tbFlowTolerance.Text = flowTolerance;

                ConfigSR.Close();
                ConfigFS.Close();
            }
            catch (Exception ex)
            {
                VCUtils.Log("Config -> ConfigForm_Load(): " + ex.ToString(), DeviceType.IonSrc);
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
                ConfigSW.WriteLine("VoltageTolerance" + CONFIG_DELIMITER + tbVoltageTolerance.Text);
                ConfigSW.WriteLine("CurrentTolerance" + CONFIG_DELIMITER + tbCurrentTolerance.Text);
                ConfigSW.WriteLine("FlowTolerance" + CONFIG_DELIMITER + tbFlowTolerance.Text);

                ConfigSW.Close();
                ConfigFS.Close();
            }
            catch (Exception ex)
            {
                VCUtils.Log("ConfigFrom -> btnSave_Click(): " + ex.ToString(), DeviceType.IonSrc);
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
