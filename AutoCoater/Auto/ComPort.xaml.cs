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
    /// ComPort.xaml 的互動邏輯
    /// </summary>
    public partial class ComPort : Window, Language
    {
        private readonly string PLC_CONFIG_FILE = Resource.CONFIG_DIR + "PLCConfig.txt";
        private readonly string XTAL_CONFIG_FILE = Resource.CONFIG_DIR + "XtalConfig.txt";
        private readonly string IONSRC_CONFIG_FILE = Resource.CONFIG_DIR + "IonSrcConfig.txt";
        private readonly string CONFIG_DELIMITER = "=";
        private FileStream PLCFS, XtalFS, IonSrcFS;
        private StreamReader ConfigReader;
        private StreamWriter ConfigWriter;
        private List<string> PLCConfig, XtalConfig, IonSrcConfig;

        public ComPort()
        {
            InitializeComponent();
            InitText();

            PLCConfig = new List<string>();
            XtalConfig = new List<string>();
            IonSrcConfig = new List<string>();
            try
            {
                PLCFS = new FileStream(PLC_CONFIG_FILE, FileMode.Open);
                ConfigReader = new StreamReader(PLCFS);
                string line = null;
                while ((line = ConfigReader.ReadLine()) != null)
                {
                    if (line.Split(CONFIG_DELIMITER.ToCharArray()).Length == 2)
                    {
                        if (line.StartsWith("PortName="))
                        {
                            cbPLCPort.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        else if (line.StartsWith("BaudRate="))
                        {
                            cbPLCBaudRate.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        PLCConfig.Add(line);
                    }
                }
                ConfigReader.Close();
                ConfigReader = null;
                PLCFS.Close();
                PLCFS = null;

                XtalFS = new FileStream(XTAL_CONFIG_FILE, FileMode.Open);
                ConfigReader = new StreamReader(XtalFS);
                line = null;
                while ((line = ConfigReader.ReadLine()) != null)
                {
                    if (line.Split(CONFIG_DELIMITER.ToCharArray()).Length == 2)
                    {
                        if (line.StartsWith("PortName="))
                        {
                            cbXtalPort.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        else if (line.StartsWith("BaudRate="))
                        {
                            cbXtalBaudRate.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        XtalConfig.Add(line);
                    }
                }
                ConfigReader.Close();
                ConfigReader = null;
                XtalFS.Close();
                XtalFS = null;

                IonSrcFS = new FileStream(IONSRC_CONFIG_FILE, FileMode.Open);
                ConfigReader = new StreamReader(IonSrcFS);
                line = null;
                while ((line = ConfigReader.ReadLine()) != null)
                {
                    if (line.Split(CONFIG_DELIMITER.ToCharArray()).Length == 2)
                    {
                        if (line.StartsWith("PortName="))
                        {
                            cbIonSrcPort.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        else if (line.StartsWith("BaudRate="))
                        {
                            cbIonSrcBaudRate.SelectedItem = line.Split(CONFIG_DELIMITER.ToCharArray())[1];
                        }
                        IonSrcConfig.Add(line);
                    }
                }
                ConfigReader.Close();
                ConfigReader = null;
                IonSrcFS.Close();
                IonSrcFS = null;
            }
            catch (Exception ex)
            {
                VCUtils.Log("ComPort -> ComPort(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (ConfigReader != null)
                {
                    ConfigReader.Close();
                    ConfigReader = null;
                }
                if (PLCFS != null)
                {
                    PLCFS.Close();
                    PLCFS = null;
                }
                if (XtalFS != null)
                {
                    XtalFS.Close();
                    XtalFS = null;
                }
                if (IonSrcFS != null)
                {
                    IonSrcFS.Close();
                    IonSrcFS = null;
                }
            }
        }

        private void InitText()
        {
            string[] ports = System.IO.Ports.SerialPort.GetPortNames();
            foreach (string s in ports)
            {
                cbPLCPort.Items.Add(s);
                cbXtalPort.Items.Add(s);
                cbIonSrcPort.Items.Add(s);
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            SaveConfig();
        }

        private void SaveConfig()
        {
            try
            {
                PLCFS = new FileStream(PLC_CONFIG_FILE, FileMode.Open);
                ConfigWriter = new StreamWriter(PLCFS);
                foreach (string s in PLCConfig)
                {
                    if (s.StartsWith("PortName="))
                    {
                        ConfigWriter.WriteLine("PortName=" + cbPLCPort.SelectedItem.ToString());
                    }
                    else if (s.StartsWith("BaudRate="))
                    {
                        ConfigWriter.WriteLine("BaudRate=" + cbPLCBaudRate.SelectedItem.ToString());
                    }
                    else
                    {
                        ConfigWriter.WriteLine(s);
                    }
                }
                ConfigWriter.Close();
                ConfigWriter = null;
                PLCFS.Close();
                PLCFS = null;

                XtalFS = new FileStream(XTAL_CONFIG_FILE, FileMode.Open);
                ConfigWriter = new StreamWriter(XtalFS);
                foreach (string s in XtalConfig)
                {
                    if (s.StartsWith("PortName="))
                    {
                        ConfigWriter.WriteLine("PortName=" + cbXtalPort.SelectedItem.ToString());
                    }
                    else if (s.StartsWith("BaudRate="))
                    {
                        ConfigWriter.WriteLine("BaudRate=" + cbXtalBaudRate.SelectedItem.ToString());
                    }
                    else
                    {
                        ConfigWriter.WriteLine(s);
                    }
                }
                ConfigWriter.Close();
                ConfigWriter = null;
                XtalFS.Close();
                XtalFS = null;

                IonSrcFS = new FileStream(IONSRC_CONFIG_FILE, FileMode.Open);
                ConfigWriter = new StreamWriter(IonSrcFS);
                foreach (string s in IonSrcConfig)
                {
                    if (s.StartsWith("PortName="))
                    {
                        ConfigWriter.WriteLine("PortName=" + cbIonSrcPort.SelectedItem.ToString());
                    }
                    else if (s.StartsWith("BaudRate="))
                    {
                        ConfigWriter.WriteLine("BaudRate=" + cbIonSrcBaudRate.SelectedItem.ToString());
                    }
                    else
                    {
                        ConfigWriter.WriteLine(s);
                    }
                }
                ConfigWriter.Close();
                ConfigWriter = null;
                IonSrcFS.Close();
                IonSrcFS = null;

                MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                VCUtils.Log("ComPort -> SaveConfig(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (ConfigWriter != null)
                {
                    ConfigWriter.Close();
                    ConfigWriter = null;
                }
                if (PLCFS != null)
                {
                    PLCFS.Close();
                    PLCFS = null;
                }
                if (XtalFS != null)
                {
                    XtalFS.Close();
                    XtalFS = null;
                }
                if (IonSrcFS != null)
                {
                    IonSrcFS.Close();
                    IonSrcFS = null;
                }
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("comport_setting");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
