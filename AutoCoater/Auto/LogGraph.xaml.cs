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
    /// LogGraph.xaml 的互動邏輯
    /// </summary>
    public partial class LogGraph : Window, Language
    {
        private const int MAX_DATA_POINT = 10000;

        private string[] FileList;
        private double[] DataX;
        private double[] DataY1, DataY2, DataY3, DataY4, DataY5, DataY6;
        //private double[] DataY5;  // thickness
        private int TotalLayers;
        private int TotalPoints;
        private double ThicknessSP;
        private double RateSP;
        private double PowerSP;
        private double dMinRate = double.NegativeInfinity;
        private double dMaxRate = double.NegativeInfinity;
        private double dMinVacuum = double.NegativeInfinity;
        private double dMaxVacuum = double.NegativeInfinity;

        public LogGraph()
        {
            InitializeComponent();

            DataX = new double[MAX_DATA_POINT];
            DataY1 = new double[MAX_DATA_POINT];
            DataY2 = new double[MAX_DATA_POINT];
            DataY3 = new double[MAX_DATA_POINT];
            DataY4 = new double[MAX_DATA_POINT];
            DataY5 = new double[MAX_DATA_POINT];
            DataY6 = new double[MAX_DATA_POINT];
            InitText();
            InitPlot();
            LogDate.SelectedDate = DateTime.Now;
            UpdateLayerInfo();
        }

        private void InitText()
        {
            //
        }

        private void InitPlot()
        {
            ThickPlot.SetTitles(this.FindResource("plot_title_thick").ToString(), string.Empty);
            ThickPlot.SetXAxisLabel(string.Empty);
            ThickPlot.PeLegend.SubsetsToLegend[0] = -1;
            ThickPlot.ClearGraphs();
            ThickPlot.SetDataPoints(MAX_DATA_POINT);
            ThickPlot.AddGraph(false, true);
            ThickPlot.AddGraph(false, true);

            ThickPlot.Graph(0).SetLegendColor(Colors.Red);
            ThickPlot.Graph(1).SetLegendColor(Colors.Orange);
            ThickPlot.Graph(0).SetYAxisColor(Colors.Red);
            ThickPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_deposit_thick").ToString());
            if (ThicknessSP > 0)
            {
                ThickPlot.Graph(0).SetYAxisRange(0, ThicknessSP * 1.1);
            }
            //ThickPlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            ThickPlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            ThickPlot.PeFont.GraphAnnotationTextSize = 130;
            ThickPlot.RePlot();

            RatePlot.SetTitles(this.FindResource("plot_title_rate").ToString(), string.Empty);
            RatePlot.SetXAxisLabel(string.Empty);
            RatePlot.PeLegend.SubsetsToLegend[0] = -1;
            RatePlot.ClearGraphs();
            RatePlot.SetDataPoints(MAX_DATA_POINT);
            RatePlot.AddGraph(false, true);
            RatePlot.AddGraph(false, true);

            RatePlot.Graph(0).SetLegendColor(Colors.Red);
            RatePlot.Graph(1).SetLegendColor(Colors.Orange);
            RatePlot.Graph(0).SetYAxisColor(Colors.Red);
            RatePlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_deposit_rate").ToString());
            if (RateSP > 0)
            {
                RatePlot.Graph(0).SetYAxisRange(0, RateSP * 2);
            }
            //RatePlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            RatePlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            RatePlot.PeFont.GraphAnnotationTextSize = 130;
            RatePlot.RePlot();

            VacuumPlot.SetTitles(this.FindResource("plot_title_vacuum").ToString(), string.Empty);
            VacuumPlot.SetXAxisLabel(string.Empty);
            //VacuumPlot.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
            VacuumPlot.ClearGraphs();
            VacuumPlot.SetDataPoints(MAX_DATA_POINT);
            VacuumPlot.AddGraph(false, true, true);

            VacuumPlot.Graph(0).SetLegendColor(Colors.Green);
            VacuumPlot.Graph(0).SetYAxisColor(Colors.Green);
            VacuumPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_chamber_vacuum").ToString());
            VacuumPlot.Graph(0).SetYAxisRange(Math.Pow(10, -6), Math.Pow(10, -4));
            VacuumPlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            VacuumPlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            VacuumPlot.PeFont.GraphAnnotationTextSize = 130;
            VacuumPlot.RePlot();

            GasPlot.SetTitles(this.FindResource("plot_title_gas").ToString(), string.Empty);
            GasPlot.SetXAxisLabel(string.Empty);
            GasPlot.ClearGraphs();
            GasPlot.SetDataPoints(MAX_DATA_POINT);
            GasPlot.AddGraph(false, true);

            GasPlot.Graph(0).SetLegendColor(Colors.Green);
            GasPlot.Graph(0).SetYAxisColor(Colors.Green);
            GasPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_chamber_gas_flow").ToString());
            GasPlot.Graph(0).SetYAxisRange(0, 200);
            //GasPlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            GasPlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            GasPlot.PeFont.GraphAnnotationTextSize = 130;
            GasPlot.RePlot();

            PowerPlot.SetTitles(this.FindResource("plot_title_power").ToString(), string.Empty);
            PowerPlot.SetXAxisLabel(string.Empty);
            PowerPlot.ClearGraphs();
            PowerPlot.SetDataPoints(MAX_DATA_POINT);
            PowerPlot.AddGraph(false, true);

            PowerPlot.Graph(0).SetLegendColor(Colors.Blue);
            PowerPlot.Graph(0).SetYAxisColor(Colors.Blue);
            PowerPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_egun_power").ToString());
            if (PowerSP > 0)
            {
                PowerPlot.Graph(0).SetYAxisRange(0, PowerSP * 2);
            }
            //PowerPlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            PowerPlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            PowerPlot.PeFont.GraphAnnotationTextSize = 130;
            PowerPlot.RePlot();

            TempPlot.SetTitles(this.FindResource("plot_title_temp").ToString(), string.Empty);
            TempPlot.SetXAxisLabel(string.Empty);
            TempPlot.ClearGraphs();
            TempPlot.SetDataPoints(MAX_DATA_POINT);
            TempPlot.AddGraph(false, true);

            TempPlot.Graph(0).SetLegendColor(Colors.Blue);
            TempPlot.Graph(0).SetYAxisColor(Colors.Blue);
            TempPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_chamber_temp").ToString());
            TempPlot.Graph(0).SetYAxisRange(0, 200);
            TempPlot.PeAnnotation.Show = true; //20241128 added by chiao: add annotation
            TempPlot.PeFont.GraphAnnotationTextSize = 130;  //20241128 added by chiao: add annotation   
            //TempPlot.PeUserInterface.Allow.Zooming = Gigasoft.ProEssentials.Enums.AllowZooming.HorzAndVert;
            TempPlot.RePlot();

            dMinRate = dMaxRate = double.NegativeInfinity;
            dMinVacuum = dMaxVacuum = double.NegativeInfinity;
        }

        private void ReadFileList()
        {
            DateTime selected;
            if (LogDate.SelectedDate == null)
            {
                return;
            }
            else
            {
                selected = (DateTime)LogDate.SelectedDate;
            }

            string path = VCUtils.LOG_DIR + selected.ToString("yyyyMMdd") + "\\";
            if (Directory.Exists(path))
            {
                FileList = Directory.GetFiles(path);
            }
            else
            {
                FileList = null;
            }

            LogList.Items.Clear();
            if (FileList != null)
            {
                for (int i = 0; i < FileList.Length; i++)
                {
                    LogList.Items.Add(FileList[i].Remove(0, path.Length));
                }
            }

            if (LogList.Items.Count > 0)
            {
                LogList.SelectedIndex = LogList.Items.Count - 1;
            }
        }

        private void ReadFile()
        {
            string fileName = string.Empty;
            if (LogList.SelectedIndex >= 0)
            {
                fileName = FileList[LogList.SelectedIndex];
            }
            else
            {
                LayerList.Items.Clear();
                return;
            }

            FileStream fs = null;
            StreamReader sr = null;
            List<string> layers = new List<string>();
            try
            {
                fs = new FileStream(fileName, FileMode.Open);
                sr = new StreamReader(fs);
                string line = string.Empty;

                // Update layer list.
                //LayerList.Items.Clear();
                int layerNo = 0;
                string strLayerNo = this.FindResource("log_layer_number").ToString();
                //string layerCh = this.FindResource("log_ch_layer_number").ToString();
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith(strLayerNo))
                    {
                        string[] tokens = line.Split(":：".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        //LayerList.Items.Add(int.Parse(line.Split(' ')[2]));
                        if (tokens != null && tokens.Length == 2 && int.TryParse(tokens[1], out layerNo))
                        {
                            while ((line = sr.ReadLine()) != null)
                            {
                                if (line.StartsWith("START"))
                                {
                                    layers.Add(layerNo.ToString());
                                    break;
                                }
                                else if (line.StartsWith("END"))
                                {
                                    break;
                                }
                            }
                        }
                    }
                }
                //if (LayerList.Items.Count > 0)
                //{
                //    LayerList.SelectedIndex = 0;
                //}
                //else
                //{
                //    LayerList.SelectedIndex = -1;
                //}
            }
            catch (Exception ex)
            {
                VCUtils.Log("LogGraph -> ReadFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

                LayerList.Items.Clear();
                foreach (object item in layers)
                {
                    LayerList.Items.Add(item);
                }

                if (LayerList.Items.Count > 0)
                {
                    LayerList.SelectedIndex = 0;
                }
                else
                {
                    LayerList.SelectedIndex = -1;
                }
            }
        }

        private void ReadDataPoints()
        {
            string fileName = string.Empty;
            //int column = -1;
            int layer = -1;
            if (LogList.SelectedIndex >= 0 && LayerList.SelectedIndex >= 0 && VCUtils.IsValidInteger(LayerList.SelectedItem.ToString(), 1, int.MaxValue))
            {
                fileName = FileList[LogList.SelectedIndex];
                //column = ColumnList.SelectedIndex + 1;
                layer = int.Parse(LayerList.SelectedItem.ToString());
            }
            else
            {
                TotalPoints = 0;
                for (int i = TotalPoints; i < MAX_DATA_POINT; i++)
                {
                    DataX[i] = double.NegativeInfinity;
                    DataY1[i] = double.NegativeInfinity;
                    DataY2[i] = double.NegativeInfinity;
                    DataY3[i] = double.NegativeInfinity;
                    DataY4[i] = double.NegativeInfinity;
                    DataY5[i] = double.NegativeInfinity;
                }
                UpdatePlot();
                return;
            }

            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(fileName, FileMode.Open);
                sr = new StreamReader(fs);
                string line = string.Empty;
                string[] tokens = null;

                //Skip to selected layer.
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith(this.FindResource("log_read_layer").ToString() + layer))
                    {
                        break;
                    }
                }

                while ((line = sr.ReadLine()) != null)
                {
                    string thick = this.FindResource("log_thickness_setpoint").ToString();
                    if (line.StartsWith(thick))
                    {
                        double.TryParse(line.Replace(thick, string.Empty), out ThicknessSP);
                        break;
                    }
                }

                while ((line = sr.ReadLine()) != null)
                {
                    string rate = this.FindResource("log_rate_setpoint").ToString();
                    if (line.StartsWith(rate))
                    {
                        double.TryParse(line.Replace(rate, string.Empty), out RateSP);
                        break;
                    }
                }

                while ((line = sr.ReadLine()) != null)
                {
                    string power = this.FindResource("log_power_setpoint").ToString();
                    if (line.StartsWith(power))
                    {
                        double.TryParse(line.Replace(power, string.Empty), out PowerSP);
                        break;
                    }
                }

                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("START"))
                    {
                        break;
                    }
                }

                // End of file.
                if (line == null)
                {
                    TotalPoints = 0;
                    for (int i = TotalPoints; i < MAX_DATA_POINT; i++)
                    {
                        DataX[i] = double.NegativeInfinity;
                        DataY1[i] = double.NegativeInfinity;
                        DataY2[i] = double.NegativeInfinity;
                        DataY3[i] = double.NegativeInfinity;
                        DataY4[i] = double.NegativeInfinity;
                        DataY5[i] = double.NegativeInfinity;
                    }
                    UpdatePlot();
                    return;
                }

                // Read data points.
                TotalPoints = 0;
                while ((line = sr.ReadLine()) != null && !line.StartsWith("END") && TotalPoints < MAX_DATA_POINT)
                {
                    string newline = line.Replace("\t\t", "\t");
                    tokens = newline.Split('\t');
                    double value = double.NegativeInfinity;
                    if (tokens.Length >= 6)
                    {
                        DataX[TotalPoints] = double.TryParse(tokens[0], out value) ? value : double.NegativeInfinity;
                        DataY1[TotalPoints] = double.TryParse(tokens[1], out value) ? value : double.NegativeInfinity;
                        DataY2[TotalPoints] = double.TryParse(tokens[2], out value) ? value : double.NegativeInfinity;
                        DataY3[TotalPoints] = double.TryParse(tokens[3], out value) ? value : double.NegativeInfinity;
                        DataY4[TotalPoints] = double.TryParse(tokens[4], out value) ? value : double.NegativeInfinity;
                        DataY5[TotalPoints] = double.TryParse(tokens[5], out value) ? value : double.NegativeInfinity;
                        DataY6[TotalPoints] = double.TryParse(tokens[6], out value) ? value : double.NegativeInfinity;
                        TotalPoints++;
                    }
                }
                for (int i = TotalPoints; i < MAX_DATA_POINT; i++)
                {
                    DataX[i] = double.NegativeInfinity;
                    DataY1[i] = double.NegativeInfinity;
                    DataY2[i] = double.NegativeInfinity;
                    DataY3[i] = double.NegativeInfinity;
                    DataY4[i] = double.NegativeInfinity;
                    DataY5[i] = double.NegativeInfinity;
                }
                UpdatePlot();
            }
            catch (Exception ex)
            {
                VCUtils.Log("LogGraph -> ReadDataPoints(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void UpdatePlot()
        {
            InitPlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                ThickPlot.Graph(0).AddData(DataX[i], DataY1[i] >= 0 ? DataY1[i] : 0);
                ThickPlot.Graph(1).AddData(DataX[i], ThicknessSP);

                ThickPlot.PeAnnotation.Graph.X[0] = DataX[i];  //20241128 added by chiao: add annotation
                ThickPlot.PeAnnotation.Graph.Y[0] = DataY1[i];
            }
            ThickPlot.PeAnnotation.Graph.Color[0] = Colors.Red;
            ThickPlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            ThickPlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            ThickPlot.PeAnnotation.Graph.Shadow[0] = true;
            ThickPlot.PeAnnotation.Graph.Bold[0] = true;
            ThickPlot.RePlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                RatePlot.Graph(1).AddData(DataX[i], RateSP);
            }

            for (int i = 0; i < TotalPoints; i++)
            {
                if (i >= 5)
                {
                    if (double.IsNegativeInfinity(dMinRate) || dMinRate > DataY2[i])
                    {
                        dMinRate = DataY2[i];
                    }
                    if (double.IsNegativeInfinity(dMaxRate) || dMaxRate < DataY2[i])
                    {
                        dMaxRate = DataY2[i];
                    }

                    if (dMinRate == dMaxRate)
                    {
                        if (dMaxRate > 0)
                        {
                            RatePlot.PeGrid.Configure.ManualMaxY = dMaxRate * 2;
                        }
                    }
                    else
                    {
                        //double max = Math.Max((dMaxRate - dMinRate) * 2, dMaxRate * 2);
                        //RatePlot.PeGrid.Configure.ManualMaxY = max <= 50 ? max : 50;
                        double max = dMaxRate + (dMaxRate - dMinRate) * 3;
                        //double min = dMinRate - (dMaxRate - dMinRate) * 3;
                        RatePlot.PeGrid.Configure.ManualMaxY = Math.Max(max, RateSP * 2);
                        //RatePlot.PeGrid.Configure.ManualMinY = Math.Min(min, 0);
                    }
                }
                RatePlot.Graph(0).AddData(DataX[i], DataY2[i]);
                RatePlot.PeAnnotation.Graph.X[0] = DataX[i];  //20241128 added by chiao: add annotation
                RatePlot.PeAnnotation.Graph.Y[0] = DataY2[i];
            }
            RatePlot.PeAnnotation.Graph.Color[0] = Colors.Red;
            RatePlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            RatePlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            RatePlot.PeAnnotation.Graph.Shadow[0] = true;
            RatePlot.PeAnnotation.Graph.Bold[0] = true;
            RatePlot.RePlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                if (i >= 5)
                {
                    if (double.IsNegativeInfinity(dMinVacuum) || dMinVacuum > DataY3[i])
                    {
                        dMinVacuum = DataY3[i];
                    }
                    if (double.IsNegativeInfinity(dMaxVacuum) || dMaxVacuum < DataY3[i])
                    {
                        dMaxVacuum = DataY3[i];
                    }

                    if (dMinVacuum == dMaxVacuum)
                    {
                        if (dMaxVacuum > 0)
                        {
                            VacuumPlot.PeGrid.Configure.ManualMaxY = dMaxVacuum * 2;
                        }
                    }
                    else
                    {
                        double max = Math.Max((dMaxVacuum - dMinVacuum) * 5, dMaxVacuum * 2);
                        VacuumPlot.PeGrid.Configure.ManualMaxY = max <= (5 * Math.Pow(10, -4)) ? max : (5 * Math.Pow(10, -4));
                    }
                }
                VacuumPlot.Graph(0).AddData(DataX[i], DataY3[i]);
                VacuumPlot.PeAnnotation.Graph.X[0] = DataX[i];  //20241128 added by chiao: add annotation
                VacuumPlot.PeAnnotation.Graph.Y[0] = DataY3[i];
            }
            //20241128 added by chiao: add annotation
            VacuumPlot.PeAnnotation.Graph.Color[0] = Colors.ForestGreen;
            VacuumPlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            VacuumPlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            VacuumPlot.PeAnnotation.Graph.Shadow[0] = true;
            VacuumPlot.PeAnnotation.Graph.Bold[0] = true;
            VacuumPlot.RePlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                GasPlot.Graph(0).AddData(DataX[i], DataY4[i] >= 0 ? DataY4[i] : 0);
                GasPlot.PeAnnotation.Graph.X[0] = DataX[i];  //20241128 added by chiao: add annotation
                GasPlot.PeAnnotation.Graph.Y[0] = DataY4[i];
            }
            //20241128 added by chiao: add annotation
            GasPlot.PeAnnotation.Graph.Color[0] = Colors.ForestGreen;
            GasPlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            GasPlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            GasPlot.PeAnnotation.Graph.Shadow[0] = true;
            GasPlot.PeAnnotation.Graph.Bold[0] = true;
            GasPlot.RePlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                //if (PowerPlot.PeGrid.Configure.ManualMaxY < DataY5[i] * 2)
                //{
                //    PowerPlot.PeGrid.Configure.ManualMaxY = DataY5[i] * 2;
                //}
                PowerPlot.Graph(0).AddData(DataX[i], DataY5[i]);
                PowerPlot.PeAnnotation.Graph.X[0] = DataX[i];
                PowerPlot.PeAnnotation.Graph.Y[0] = DataY5[i];
            }
            PowerPlot.PeAnnotation.Graph.Color[0] = Colors.DarkBlue;
            PowerPlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            PowerPlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            PowerPlot.PeAnnotation.Graph.Shadow[0] = true;
            PowerPlot.PeAnnotation.Graph.Bold[0] = true;
            PowerPlot.RePlot();

            for (int i = 0; i < TotalPoints; i++)
            {
                TempPlot.Graph(0).AddData(DataX[i], DataY6[i]);
                TempPlot.PeAnnotation.Graph.X[0] = DataX[i];
                TempPlot.PeAnnotation.Graph.Y[0] = DataY6[i];
            }
            int iLastPoint = TotalPoints - 1;
            TempPlot.PeAnnotation.Graph.Color[0] = Colors.DarkBlue;
            TempPlot.PeAnnotation.Graph.Type[0] = (int)Gigasoft.ProEssentials.Enums.GraphAnnotationType.SmallDot;
            //TempPlot.PeAnnotation.Graph.Text[0] = DataY6[0].ToString();
            TempPlot.PeAnnotation.Graph.GradientStyle[0] = (int)Gigasoft.ProEssentials.Enums.PlotGradientStyle.RadialTopLeft;
            TempPlot.PeAnnotation.Graph.Shadow[0] = true;
            TempPlot.PeAnnotation.Graph.Bold[0] = true;
            TempPlot.RePlot();

            if (TotalPoints >= 1)
            {
                lblFinalThickness.Content = this.FindResource("label_final_thickness").ToString()
                    + DataY1[TotalPoints - 1];
            }
            else
            {
                lblFinalThickness.Content = this.FindResource("label_final_thickness").ToString();
            }
        }

        private void UpdateLayerInfo()
        {
            TotalLayers = LayerList.Items.Count;
            //if (0 <= LayerList.SelectedIndex && LayerList.SelectedIndex <= TotalLayers - 1)
            //{
            //    CurrentLayer = int.Parse(LayerList.SelectedItem.ToString());
            //}
            //else
            //{
            //    CurrentLayer = 0;
            //}
            ToggleButtons();
        }

        private void ToggleButtons()
        {
            if (LayerList.SelectedIndex <= 0)
            {
                btnPrevLayer.IsEnabled = false;
            }
            else
            {
                btnPrevLayer.IsEnabled = true;
            }

            if (LayerList.SelectedIndex >= TotalLayers - 1)
            {
                btnNextLayer.IsEnabled = false;
            }
            else
            {
                btnNextLayer.IsEnabled = true;
            }
        }

        private void LogDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ReadFileList();
        }

        private void LogList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ReadFile();
        }

        private void ColumnList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ReadDataPoints();
        }

        private void btnPrevLayer_Click(object sender, RoutedEventArgs e)
        {
            LayerList.SelectedIndex--;
        }

        private void btnNextLayer_Click(object sender, RoutedEventArgs e)
        {
            LayerList.SelectedIndex++;
        }

        private void LayerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ReadDataPoints();
            UpdateLayerInfo();
        }

        private void btnOpenFile_Click(object sender, RoutedEventArgs e)
        {
            DateTime selected;
            if (LogDate.SelectedDate == null)
            {
                return;
            }
            else
            {
                selected = (DateTime)LogDate.SelectedDate;
            }

            string path = VCUtils.LOG_DIR + selected.ToString("yyyyMMdd") + "\\";
            if (Directory.Exists(path) && File.Exists(path + LogList.SelectedItem.ToString()))
            {
                LogText viewer = new LogText(path + LogList.SelectedItem.ToString());
                viewer.Show();
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("log_graph");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
