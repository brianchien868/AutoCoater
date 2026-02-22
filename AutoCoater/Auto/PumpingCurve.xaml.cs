using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
    /// PumpingCurve.xaml 的互動邏輯
    /// </summary>
    public partial class PumpingCurve : Window
    {
        private const int MAX_DATA_POINT = 10000;

        //private string[] FileList;
        private double[] DataX;
        private double[] DataY1, DataY2;
        private int SubsetIndex = 0;
        private int TotalPoints;


        public PumpingCurve()
        {
            InitializeComponent();
            DataX = new double[MAX_DATA_POINT];
            DataY1 = new double[MAX_DATA_POINT];
            DataY2 = new double[MAX_DATA_POINT];
            InitPlot();
            ReadTextFile(Resource.CONFIG_DIR + "PumpingData.txt");
            InitPumpData();
        }
        private void InitPlot()
        {
            SubsetIndex=0;

            PumpCurve.SetTitles(this.FindResource("plot_label_pumping_curve").ToString(), string.Empty);
            PumpCurve.SetXAxisLabel(string.Empty);
            //PumpCurve.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
            PumpCurve.ClearGraphs();
            PumpCurve.SetDataPoints(MAX_DATA_POINT);
            PumpCurve.AddGraph(false, true, true);

            PumpCurve.Graph(0).SetLegendColor(Colors.Green);
            PumpCurve.Graph(0).SetYAxisColor(Colors.Green);
            PumpCurve.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_vacuum").ToString());
            PumpCurve.Graph(0).SetYAxisRange(Math.Pow(10, -7), Math.Pow(10, -4));
            //PumpCurve.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
            PumpCurve.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            PumpCurve.RePlot();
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
            }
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
                
            }catch(Exception ex)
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
        private void InitPumpData()
        {
            for (int i = 0; i < TotalPoints; i++)
            {
                PumpCurve.Graph(0).AddData(DataX[i], DataY1[i]);
            }
            PumpCurve.Graph(0).SetYAxisRange(Math.Pow(10, -7), Math.Pow(10, -5));
            PumpCurve.RePlot();
        }
        private void AddPumpData()
        {
            SubsetIndex++;
            PumpCurve.AddGraph();
            for (int i = 0; i < TotalPoints; i++)
            {

                PumpCurve.Graph(SubsetIndex).AddData(DataX[i], DataY1[i]);
            }
            PumpCurve.RePlot();
        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            MainWindow.WindowMap.Remove("pumping_curve_test");
        }


        private void btnImport_Click(object sender, RoutedEventArgs e)
        {
            InitPlot();
            InitPumpData();
            OpenFile();
            AddPumpData();

        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            InitPlot();
            ReadTextFile(Resource.CONFIG_DIR + "PumpingData.txt");
            InitPumpData();
        }

        private void Window_Closed(object sender, EventArgs e)
        {

        }
    }
}
