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

namespace Auto
{
    /// <summary>
    /// VentDialog.xaml 的互動邏輯
    /// </summary>
    public partial class VentDialog : Window,Language
    {
        private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "VentConfig.txt";
        private static readonly string CONFIG_DELIMITER = "=";

        private DepositProcess Process;

        public VentDialog(DepositProcess process)
        {
            InitializeComponent();

            this.Process = process;

            LoadConfig();
            InitText();
        }

        private void LoadConfig()
        {
            FileStream fs = null;
            StreamReader sr = null;

            try
            {
                Dictionary<string, string> config = new Dictionary<string, string>();
                fs = new FileStream(CONFIG_FILE, FileMode.OpenOrCreate);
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
                if (config.TryGetValue("VentMode", out value))
                {
                    if (value == "Auto")
                    {
                        cbVentMode.SelectedIndex = 0;
                    }
                    else if (value == "Manual")
                    {
                        cbVentMode.SelectedIndex = 1;
                    }
                    else
                    {
                        cbVentMode.SelectedIndex = 0;
                    }
                }
                else
                {
                    cbVentMode.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("VentDialog -> LoadConfig(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);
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

        private void InitText()
        {
            //cbVentMode.SelectedIndex = 0;
        }

        private void btnOk_Click(object sender, RoutedEventArgs e)
        {
            if (cbVentMode.SelectedIndex == 0)
            {
                Process.IsAutoVent = true;
                SaveConfig(true);
                this.DialogResult = true;
            }
            else
            {
                Process.IsAutoVent = false;
                SaveConfig(false);
                this.DialogResult = true;
            }
        }

        private void SaveConfig(bool auto)
        {
            FileStream fs = null;
            StreamWriter sw = null;

            try
            {
                fs = new FileStream(CONFIG_FILE, FileMode.Create);
                sw = new StreamWriter(fs);

                if (auto)
                {
                    sw.WriteLine("VentMode=Auto");
                }
                else
                {
                    sw.WriteLine("VentMode=Manual");
                }
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("VentDialog -> SaveConfig(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);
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

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            //
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
