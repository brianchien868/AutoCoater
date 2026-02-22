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

namespace AutoCoater
{
    public partial class DataLog : Form
    {
        private static readonly int MAX_DATA_POINT = 5000;

        private static readonly string MAIN_CHART_TITLE = "厚度, 速率, 功率對時間曲線";
        private static readonly string MAIN_CHART_XAXIS_LABEL = "Time (mm:ss)";
        private static readonly string MAIN_CHART_YAXIS_LABEL = "Thickness (kÅ)";
        private static readonly string MAIN_CHART_RYAXIS_LABEL = "Rate (Å/s)";
        private static readonly string MAIN_CHART_RYAXIS2_LABEL = "Power";
        private static readonly string MAIN_CHART_SUBSET_LABEL0 = "厚度";
        private static readonly string MAIN_CHART_SUBSET_LABEL1 = "速率";
        private static readonly string MAIN_CHART_SUBSET_LABEL2 = "功率";

        private static readonly string SUB_CHART_TITLE = "真空度, 離子源, MFC, 溫度";
        private static readonly string SUB_CHART_XAXIS_LABEL = "Time (mm:ss)";
        private static readonly string SUB_CHART_YAXIS_LABEL = "真空度 (Torr)";
        private static readonly string SUB_CHART_RYAXIS_LABEL = "氣體流量 (sccm)";
        private static readonly string SUB_CHART_RYAXIS2_LABEL = "氣體流量 (sccm)";
        private static readonly string SUB_CHART_RYAXIS3_LABEL = "溫度 (°C)";
        private static readonly string SUB_CHART_SUBSET_LABEL0 = "真空度";
        private static readonly string SUB_CHART_SUBSET_LABEL1 = "離子源";
        private static readonly string SUB_CHART_SUBSET_LABEL2 = "MFC";
        private static readonly string SUB_CHART_SUBSET_LABEL3 = "溫度";

        private string DataLogDir = string.Empty;
        private string[] DataLogFiles;
        private int FileIndex = 0;
        private FileStream LogFileFS;
        private StreamReader LogFileSR;

        public DataLog()
        {
            InitializeComponent();

            InitializeChart();
            SetUpLogFiles();
            if (DataLogFiles != null)
            {
                UpdateChart(DataLogFiles[FileIndex]);
            }
        }

        private void InitializeChart()
        {
            // Main chart.
            MainChart.SetTitles(MAIN_CHART_TITLE, string.Empty);
            MainChart.SetXAxisLabel(MAIN_CHART_XAXIS_LABEL);
            MainChart.SetXAxisRange(0.0, 300.0);

            MainChart.ClearGraphs();
            MainChart.SetDataPoints(MAX_DATA_POINT);
            MainChart.AddGraph();
            MainChart.AddGraph(true);
            MainChart.AddGraph(true);

            MainChart.Graph(0).SetLegendColor(Color.Red);
            MainChart.Graph(0).SetLegendLabel(MAIN_CHART_SUBSET_LABEL0);
            MainChart.Graph(0).SetYAxisColor(Color.Red);
            MainChart.Graph(0).SetYAxisLabel(MAIN_CHART_YAXIS_LABEL);
            MainChart.Graph(0).SetYAxisRange(0.0, 3.0);

            MainChart.Graph(1).SetLegendColor(Color.Green);
            MainChart.Graph(1).SetLegendLabel(MAIN_CHART_SUBSET_LABEL1);
            MainChart.Graph(1).SetRYAxisColor(Color.Green);
            MainChart.Graph(1).SetRYAxisLabel(MAIN_CHART_RYAXIS_LABEL);
            MainChart.Graph(1).SetRYAxisRange(0.0, 5.0);

            MainChart.Graph(2).SetLegendColor(Color.Blue);
            MainChart.Graph(2).SetLegendLabel(MAIN_CHART_SUBSET_LABEL2);
            MainChart.Graph(2).SetRYAxisColor(Color.Blue);
            MainChart.Graph(2).SetRYAxisLabel(MAIN_CHART_RYAXIS2_LABEL);
            MainChart.Graph(2).SetRYAxisRange(0.0, 5.0);

            MainChart.RePlot();

            // Sub chart.
            SubChart.SetTitles(SUB_CHART_TITLE, string.Empty);
            SubChart.SetXAxisLabel(SUB_CHART_XAXIS_LABEL);
            SubChart.SetXAxisRange(0.0, 300.0);

            SubChart.ClearGraphs();
            SubChart.SetDataPoints(MAX_DATA_POINT);
            SubChart.AddGraph();
            SubChart.AddGraph(true);
            SubChart.AddGraph(true);
            SubChart.AddGraph();

            SubChart.Graph(0).SetLegendColor(Color.Red);
            SubChart.Graph(0).SetLegendLabel(SUB_CHART_SUBSET_LABEL0);
            SubChart.Graph(0).SetYAxisColor(Color.Red);
            SubChart.Graph(0).SetYAxisLabel(SUB_CHART_YAXIS_LABEL);
            SubChart.Graph(0).SetYAxisRange(0.0, 10.0);

            SubChart.Graph(1).SetLegendColor(Color.Green);
            SubChart.Graph(1).SetLegendLabel(SUB_CHART_SUBSET_LABEL1);
            SubChart.Graph(1).SetRYAxisColor(Color.Green);
            SubChart.Graph(1).SetRYAxisLabel(SUB_CHART_RYAXIS_LABEL);
            SubChart.Graph(1).SetRYAxisRange(0.0, 100.0);

            SubChart.Graph(2).SetLegendColor(Color.Blue);
            SubChart.Graph(2).SetLegendLabel(SUB_CHART_SUBSET_LABEL2);
            SubChart.Graph(2).SetRYAxisColor(Color.Blue);
            SubChart.Graph(2).SetRYAxisLabel(SUB_CHART_RYAXIS2_LABEL);
            SubChart.Graph(2).SetRYAxisRange(0.0, 100.0);

            SubChart.Graph(3).SetLegendColor(Color.Orange);
            SubChart.Graph(3).SetLegendLabel(SUB_CHART_SUBSET_LABEL3);
            SubChart.Graph(3).SetYAxisColor(Color.Orange);
            SubChart.Graph(3).SetYAxisLabel(SUB_CHART_RYAXIS3_LABEL);
            SubChart.Graph(3).SetYAxisRange(0.0, 200.0);

            SubChart.RePlot();
        }

        private void UpdateChart(string file)
        {
            InitializeChart();

            LogFileFS = new FileStream(file, FileMode.Open);
            LogFileSR = new StreamReader(LogFileFS);
            double[] thickness = new double[MAX_DATA_POINT];
            string line;
            while ((line = LogFileSR.ReadLine()) != null)
            {
                string[] words = line.Split('\t');
                double xValue, yValue;
                if (words.Length < 4 || !double.TryParse(words[0], out xValue))
                {
                    continue;
                }

                string[] xtalStatus = words[1].Split(',');
                string[] plcStatus = words[2].Split(',');
                string[] ionsrcStatus = words[3].Split(',');
                if (xtalStatus.Length < 3)
                {
                    continue;
                }
                if (double.TryParse(xtalStatus[1], out yValue))
                {
                    MainChart.Graph(0).AddData(xValue, yValue);
                }
                if (double.TryParse(xtalStatus[0], out yValue))
                {
                    MainChart.Graph(1).AddData(xValue, yValue);
                }

                if (plcStatus.Length < 3)
                {
                    continue;
                }
                if (double.TryParse(plcStatus[0], out yValue))
                {
                    SubChart.Graph(0).AddData(xValue, yValue);
                }
                if (double.TryParse(plcStatus[2], out yValue))
                {
                    SubChart.Graph(2).AddData(xValue, yValue);
                }
                if (double.TryParse(plcStatus[1], out yValue))
                {
                    SubChart.Graph(3).AddData(xValue, yValue);
                }
            }
            MainChart.Refresh();
            SubChart.Refresh();

            LogFileSR.Close();
            LogFileSR = null;
            LogFileFS.Close();
            LogFileFS = null;
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            SetUpLogFiles();
            if (DataLogFiles != null)
            {
                UpdateChart(DataLogFiles[FileIndex]);
            }
            else
            {
                InitializeChart();
            }
        }

        private void SetUpLogFiles()
        {
            DataLogDir = "DataLog\\" + dateTimePicker1.Value.ToString("yyyyMMdd");
            if (Directory.Exists(DataLogDir))
            {
                DataLogFiles = Directory.GetFiles(DataLogDir);
                FileIndex = 0;
                btnPrevious.Enabled = false;
                btnNext.Enabled = (DataLogFiles.Length > 1) ? true : false;
            }
            else
            {
                DataLogFiles = null;
                btnPrevious.Enabled = btnNext.Enabled = false;
            }
        }

        private void btnPrevious_Click(object sender, EventArgs e)
        {
            FileIndex--;
            btnNext.Enabled = true;
            if (FileIndex == 0)
            {
                btnPrevious.Enabled = false;
            }
            UpdateChart(DataLogFiles[FileIndex]);
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            FileIndex++;
            btnPrevious.Enabled = true;
            if (FileIndex == DataLogFiles.Length - 1)
            {
                btnNext.Enabled = false;
            }
            UpdateChart(DataLogFiles[FileIndex]);
        }
    }
}
