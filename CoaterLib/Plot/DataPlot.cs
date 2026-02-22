using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Gigasoft.ProEssentials.Enums;
using Gigasoft.ProEssentials.EventArg;

namespace CoaterLib
{
    public class DataPlot : Gigasoft.ProEssentials.PesgoWpf
    {
        public int GridLines = 5;

        private const double NULL_DATA_X = double.NegativeInfinity;
        private const double NULL_DATA_Y = double.NegativeInfinity;
        private List<DataGraph> GraphList;
        private List<int> ExponentialAxes;

        public DataPlot()
        {
            PeData.UsingXDataii = true;
            PeData.UsingYDataii = true;
            PeData.Subsets = 0;
            PeData.NullDataValueX = NULL_DATA_X;
            PeData.NullDataValue = NULL_DATA_Y;
            PeConfigure.RenderEngine = RenderEngine.GdiPlus;
            PeConfigure.AntiAliasGraphics = true;
            PeConfigure.AntiAliasText = true;
            PeFont.FontSize = Gigasoft.ProEssentials.Enums.FontSize.Medium;
            PeGrid.LineControl = GridLineControl.XAxis;
            PeGrid.Style = GridStyle.OnePixel;
            //PeGrid.Configure.AutoMinMaxPaddingY = 200;
            //PeGrid.Configure.AutoMinMaxPaddingRY = 200;
            PeColor.Desk = System.Windows.Media.Colors.WhiteSmoke;
            PeColor.GridBands = true;
            //PeColor.GridBandsColor = System.Drawing.Color.Silver;
            PeColor.GridBandsAlpha = 20;
            //PeColor.GridLineColor = System.Drawing.Color.Silver;
            PeColor.GridLineAlpha = 20;
            SetXAxisRange(0.0, 60.0);
            SetXAxisTickAndLine(5.0, 30.0);
            PeGrid.Option.CustomGridNumbersX = true;
            PeGrid.Option.CustomGridNumbersY = true;
            PeGrid.Option.CustomGridNumbersRY = true;
            PeCustomGridNumber += VCCustomGridNumberEventHandler;
            PeUserInterface.Allow.Customization = false;
            PeUserInterface.Allow.Popup = false;
            
            GraphList = new List<DataGraph>();
            ExponentialAxes = new List<int>();
        }

        private void VCCustomGridNumberEventHandler(object sender, CustomGridNumberEventArgs e)
        {
            if ((e.AxisType == 0 || e.AxisType == 1) && ExponentialAxes.Contains(e.AxisIndex))   // y-axis
            {
                if (0 < e.NumberValue && e.NumberValue < 0.01)
                {
                    e.NumberString = e.NumberValue.ToString("0.0E+0");
                }
            }
            else if (e.AxisType == 2)   // x-axis
            {
                int min = (int)(e.NumberValue / 60.0);
                int sec = (int)e.NumberValue % 60;
                e.NumberString = min.ToString("00") + ":" + sec.ToString("00");
            }
        }

        public void SetDataPoints(int points)
        {
            PeData.Points = points;
        }

        public void SetTitles(string main, string sub)
        {
            PeString.MainTitle = main;
            PeString.SubTitle = sub;
        }

        public void SetXAxisColor(System.Windows.Media.Color color)
        {
            PeColor.XAxis = color;
        }

        public void SetXAxisLabel(string label)
        {
            PeString.XAxisLabel = label;
        }

        public void SetXAxisRange(double min, double max)
        {
            PeGrid.Configure.ManualScaleControlX = ManualScaleControl.MinMax;
            PeGrid.Configure.ManualMinX = min;
            PeGrid.Configure.ManualMaxX = max;
        }

        public void SetXAxisTickAndLine(double tick, double line)
        {
            PeGrid.Configure.ManualXAxisTick = tick;
            PeGrid.Configure.ManualXAxisLine = line;
            PeGrid.Configure.ManualXAxisTicknLine = true;
        }

        //public int AddGraph()
        //{
        //    return AddGraph(false);
        //}

        //public int AddGraph(bool isRYAxis)
        //{
        //    return AddGraph(isRYAxis, true);
        //}

        //public int AddGraph(bool isRYAxis, bool isManualScale)
        //{
        //    PeData.Subsets = GraphList.Count + 1;
        //    if (isRYAxis)
        //    {
        //        PeGrid.WorkingAxis = GraphList.Count;
        //        PePlot.RYAxisComparisonSubsets = 1;
        //    }
        //    GraphList.Add(new DataGraph(this, GraphList.Count, isRYAxis, isManualScale));
        //    PeGrid.OverlapMultiAxes[0] = GraphList.Count;

        //    return GraphList.Count - 1;
        //}

        public int AddGraph(bool isRYAxis = false, bool isManualScale = false,
            bool isExponential = false, int padding = 20, int axis = 0)
        {
            PeData.Subsets = GraphList.Count + 1;
            PeGrid.WorkingAxis = axis;
            if (isRYAxis)
            {
                PePlot.RYAxisComparisonSubsets = 1;
                PeGrid.Configure.AutoMinMaxPaddingRY = padding;
                PeConfigure.ImageAdjustLeft = 80; 
                //PeGrid.Configure.AutoPadBeyondZeroRY = true;
            }
            else
            {
                PeGrid.Configure.AutoMinMaxPaddingY = padding;
                PeConfigure.ImageAdjustLeft = 80;

                //PeGrid.Configure.AutoPadBeyondZeroY = true;
            }

            if (isExponential)
            {
                ExponentialAxes.Add(GraphList.Count);
            }

            GraphList.Add(new DataGraph(this, GraphList.Count, isRYAxis, isManualScale, isExponential));
            //PeGrid.OverlapMultiAxes[0] = GraphList.Count;
            PeGrid.MultiAxesSubsets[axis] += 1;
            PeGrid.Option.MultiAxisStyle = MultiAxisStyle.SeparateAxes;

            return GraphList.Count - 1;
        }

        public DataGraph Graph(int index)
        {
            return GraphList[index];
        }

        public DataGraph Graph()
        {
            return GraphList[GraphList.Count - 1];
        }

        public int GraphCount()
        {
            return GraphList.Count;
        }

        public int ClearGraphs()
        {
            for (int i = 0; i < PeData.Subsets; i++)
            {
                for (int j = 0; j < PeData.Points; j++)
                {
                    PeData.Xii[i, j] = PeData.NullDataValueX;
                    PeData.Yii[i, j] = PeData.NullDataValue;
                }
            }
            PeData.Subsets = 0;
            PeData.Points = 0;

            int count = GraphList.Count;
            GraphList.Clear();
            RePlot();

            return count;
        }

        public void RePlot()
        {
            PeFunction.ReinitializeResetImage();
            Invalidate();
        }
    }
}
