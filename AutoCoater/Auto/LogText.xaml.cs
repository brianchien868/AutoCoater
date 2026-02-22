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
    /// LogText.xaml 的互動邏輯
    /// </summary>
    public partial class LogText : Window
    {
        private string TextFile;

        public LogText(string file)
        {
            InitializeComponent();
            
            TextFile = file;
            InitText();
        }

        private void InitText()
        {
            FileStream fs = null;
            StreamReader sr = null;

            try
            {
                fs = new FileStream(TextFile, FileMode.Open);
                sr = new StreamReader(fs);
                string line = null;
                while ((line = sr.ReadLine()) != null)
                {
                    LogParagraph.Inlines.Add(line + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                CoaterLib.VCUtils.Log("LogText -> InitText(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);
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
    }
}
