using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Gigasoft.ProEssentials.Enums;

namespace CoaterLib
{
    public class DataGraph
    {
        private DataPlot BasePlot;
        //private int AxisIndex;
        private int GraphIndex;
        private int PointsPlotted = 0;
        private bool IsRYAxis;
        private double YIncrement;
        private double RYIncrement;
        private bool IsManualScale;
        private bool IsExponential;

        public DataGraph(DataPlot plot, int index, bool isRYAxis)
            : this(plot, index, isRYAxis, false,false)
        {
        }

        public DataGraph(DataPlot plot, int index, bool isRYAxis, bool isManualScale, bool isExponential)
        {
            BasePlot = plot;
            //AxisIndex = axis;
            GraphIndex = index;
            this.IsRYAxis = isRYAxis;
            this.IsManualScale = isManualScale;
            this.IsExponential = isExponential;

            BasePlot.SetXAxisRange(0, 60);
            if (IsManualScale)
            {
                if (isRYAxis)
                {
                    SetRYAxisRange(0.0, BasePlot.GridLines * 5.0 * 0.1);
                }
                else
                {
                    SetYAxisRange(0.0, BasePlot.GridLines * 5.0 * 0.1);
                }
            }

            for (int i = 0; i < BasePlot.PeData.Points; i++)
            {
                BasePlot.PeData.Xii[GraphIndex, i] = BasePlot.PeData.NullDataValueX;
                BasePlot.PeData.Yii[GraphIndex, i] = BasePlot.PeData.NullDataValue;
            }

            BasePlot.PeLegend.SubsetLineTypes[GraphIndex] = LineType.MediumThinSolid;
            BasePlot.PeGrid.MultiAxesSubsets[GraphIndex] = 1;
        }

        public void AddData(double x, double y)
        {
            if (PointsPlotted >= BasePlot.PeData.Points)
            {
                CompressData();
            }

            BasePlot.PeData.Xii[GraphIndex, PointsPlotted] = x;
            BasePlot.PeData.Yii[GraphIndex, PointsPlotted] = y;
            if (y == 0)
            {
                BasePlot.PeAnnotation.Graph.Text[GraphIndex] = y.ToString("0"); //20241128 adde by chiao

            }
            else if (y < 0.001)
            {
                BasePlot.PeAnnotation.Graph.Text[GraphIndex] = y.ToString("E2"); //20241128 adde by chiao
            }
            else
            {
                BasePlot.PeAnnotation.Graph.Text[GraphIndex] = y.ToString("0.00"); //20241128 adde by chiao
            }
            PointsPlotted++;

            double xMax = BasePlot.PeGrid.Configure.ManualMaxX;
            double xMin = BasePlot.PeGrid.Configure.ManualMinX;
            while (x >= xMax)
            {
                xMax += 60;
            }
            BasePlot.PeGrid.Configure.ManualMaxX = xMax;
            while (x < xMin)
            {
                xMin -= 60;
            }
            BasePlot.PeGrid.Configure.ManualMinX = xMin;

            double xTick = GetXTickInterval(xMax - xMin);
            BasePlot.SetXAxisTickAndLine(xTick, xTick * 6);

            BasePlot.PeGrid.WorkingAxis = GraphIndex;
            if (IsManualScale)
            {
                if (IsRYAxis)
                {
                    double ryMax = BasePlot.PeGrid.Configure.ManualMaxRY;
                    double ryMin = BasePlot.PeGrid.Configure.ManualMinRY;
                    while (y >= ryMax)
                    {
                        ryMax += RYIncrement;
                    }
                    BasePlot.PeGrid.Configure.ManualMaxRY = ryMax;
                    while (y < ryMin)
                    {
                        ryMin -= RYIncrement;
                    }
                    BasePlot.PeGrid.Configure.ManualMinRY = ryMin;

                    double ryTick = GetYTickInterval(ryMax - ryMin);
                    SetRYAxisTickAndLine(ryTick, ryTick * 5);
                }
                else
                {
                    double yMax = BasePlot.PeGrid.Configure.ManualMaxY;
                    double yMin = BasePlot.PeGrid.Configure.ManualMinY;
                    while (y >= yMax)
                    {
                        yMax += YIncrement;
                    }
                    BasePlot.PeGrid.Configure.ManualMaxY = yMax;
                    while (y < yMin)
                    {
                        yMin -= YIncrement;
                    }
                    BasePlot.PeGrid.Configure.ManualMinY = yMin;

                    double yTick = GetYTickInterval(yMax - yMin);
                    SetYAxisTickAndLine(yTick, yTick * 5);
                }
            }
        }

        private void CompressData()
        {
            int totalPoints = 0;
            for (int i = 0; i < PointsPlotted; i++)
            {
                if (i == 0 || i == PointsPlotted - 1 || i % 2 != 0)
                {
                    BasePlot.PeData.Xii[GraphIndex, totalPoints] = BasePlot.PeData.Xii[GraphIndex, i];
                    BasePlot.PeData.Yii[GraphIndex, totalPoints] = BasePlot.PeData.Yii[GraphIndex, i];
                    totalPoints++;
                }
                else
                {
                    if (BasePlot.PeData.Yii[GraphIndex, i - 1] <= BasePlot.PeData.Yii[GraphIndex, i]
                        && BasePlot.PeData.Yii[GraphIndex, i] <= BasePlot.PeData.Yii[GraphIndex, i + 1])
                    {
                        // Drop this point.
                    }
                    else
                    {
                        BasePlot.PeData.Xii[GraphIndex, totalPoints] = BasePlot.PeData.Xii[GraphIndex, i];
                        BasePlot.PeData.Yii[GraphIndex, totalPoints] = BasePlot.PeData.Yii[GraphIndex, i];
                        totalPoints++;
                    }
                }
            }

            for (int j = totalPoints; j < PointsPlotted; j++)
            {
                BasePlot.PeData.Xii[GraphIndex, j] = BasePlot.PeData.NullDataValueX;
                BasePlot.PeData.Yii[GraphIndex, j] = BasePlot.PeData.NullDataValue;
            }

            PointsPlotted = totalPoints;
        }

        public double XData()
        {
            return BasePlot.PeData.Xii[GraphIndex, PointsPlotted - 1];
        }

        public double YData()
        {
            return BasePlot.PeData.Yii[GraphIndex, PointsPlotted - 1];
        }

        public void SetLegendColor(System.Windows.Media.Color color)
        {
            BasePlot.PeLegend.SubsetColors[GraphIndex] = color;
        }

        public void SetLegendLabel(string label)
        {
            BasePlot.PeString.SubsetLabels[GraphIndex] = label;
        }

        public void SetYAxisColor(System.Windows.Media.Color color)
        {
            BasePlot.PeGrid.WorkingAxis = GraphIndex;
            BasePlot.PeColor.YAxis = color;
        }

        public void SetRYAxisColor(System.Windows.Media.Color color)
        {
            BasePlot.PeGrid.WorkingAxis = GraphIndex;
            BasePlot.PeColor.RYAxis = color;
        }

        public void SetYAxisLabel(string label)
        {
            BasePlot.PeGrid.WorkingAxis = GraphIndex;
            BasePlot.PeString.YAxisLabel = label;
        }

        public void SetRYAxisLabel(string label)
        {
            BasePlot.PeGrid.WorkingAxis = GraphIndex;
            BasePlot.PeString.RYAxisLabel = label;
        }

        public void SetYAxisRange(double min, double max)
        {
            if (min >= max)
            {
                return;
            }

            if (IsManualScale)
            {
                BasePlot.PeGrid.WorkingAxis = GraphIndex;
                BasePlot.PeGrid.Configure.ManualScaleControlY = ManualScaleControl.MinMax;
                BasePlot.PeGrid.Configure.ManualMinY = min;
                BasePlot.PeGrid.Configure.ManualMaxY = max;

                double tick = GetYTickInterval(Math.Max(Math.Abs(min), Math.Abs(max)));
                SetYAxisTickAndLine(tick, tick * 5);
                YIncrement = tick * 5;
            }
        }

        public void SetRYAxisRange(double min, double max)
        {
            if (min >= max)
            {
                return;
            }

            if (IsManualScale)
            {
                BasePlot.PeGrid.WorkingAxis = GraphIndex;
                BasePlot.PeGrid.Configure.ManualScaleControlRY = ManualScaleControl.MinMax;
                BasePlot.PeGrid.Configure.ManualMinRY = min;
                BasePlot.PeGrid.Configure.ManualMaxRY = max;

                double tick = GetYTickInterval(Math.Max(Math.Abs(min), Math.Abs(max)));
                SetRYAxisTickAndLine(tick, tick * 5);
                RYIncrement = tick * 5;
            }
        }

        public void SetYAxisTickAndLine(double tick, double line)
        {
            if (IsManualScale)
            {
                BasePlot.PeGrid.WorkingAxis = GraphIndex;
                BasePlot.PeGrid.Configure.ManualYAxisTick = tick;
                BasePlot.PeGrid.Configure.ManualYAxisLine = line;
                BasePlot.PeGrid.Configure.ManualYAxisTicknLine = true;
            }
        }

        public void SetRYAxisTickAndLine(double tick, double line)
        {
            if (IsManualScale)
            {
                BasePlot.PeGrid.WorkingAxis = GraphIndex;
                BasePlot.PeGrid.Configure.ManualRYAxisTick = tick;
                BasePlot.PeGrid.Configure.ManualRYAxisLine = line;
                BasePlot.PeGrid.Configure.ManualRYAxisTicknLine = true;
            }
        }

        private double GetXTickInterval(double width)
        {
            //double interval = 0;
            //if (width <= 300)
            //{
            //    interval = 5;
            //}
            //else if (width <= 600)
            //{
            //    interval = 10;
            //}
            //else if (width <= 1200)
            //{
            //    interval = 20;
            //}
            //else if (width <= 1800)
            //{
            //    interval = 30;
            //}
            //else
            //{
            //    interval = 60;
            //}

            //return interval;

            int interval = 5;
            int index = 0;
            int[] ratios = { 2, 3, 2 };
            while ((width / interval) > 30)
            {
                interval *= ratios[index++];
                if (index > ratios.Length - 1)
                {
                    index = 0;
                }
            }

            return interval;
        }

        private double GetYTickInterval(double height)
        {
            //double interval = 0;
            //if (IsExponential)
            //{
            //    if (height < 0.000001)
            //    {
            //        interval = 0.00000002;
            //    }
            //    else if (height < 0.000002)
            //    {
            //        interval = 0.00000005;
            //    }
            //    else if (height < 0.000005)
            //    {
            //        interval = 0.0000001;
            //    }
            //    else if (height < 0.00001)
            //    {
            //        interval = 0.0000002;
            //    }
            //    else if (height < 0.00002)
            //    {
            //        interval = 0.0000005;
            //    }
            //    else if (height < 0.00005)
            //    {
            //        interval = 0.000001;
            //    }
            //    else if (height < 0.0001)
            //    {
            //        interval = 0.000002;
            //    }
            //    else if (height < 0.0002)
            //    {
            //        interval = 0.000005;
            //    }
            //    else if (height < 0.0005)
            //    {
            //        interval = 0.00001;
            //    }
            //    else if (height < 0.001)
            //    {
            //        interval = 0.00002;
            //    }
            //    else
            //    {
            //        interval = 0.00005;
            //    }
            //}
            //else
            //{
            //    if (height < 0.01)
            //    {
            //        interval = 0.0002;
            //    }
            //    else if (height < 0.05)
            //    {
            //        interval = 0.001;
            //    }
            //    else if (height < 0.1)
            //    {
            //        interval = 0.002;
            //    }
            //    else if (height < 0.5)
            //    {
            //        interval = 0.01;
            //    }
            //    else if (height < 1)
            //    {
            //        interval = 0.02;
            //    }
            //    else if (height < 5)
            //    {
            //        interval = 0.1;
            //    }
            //    else if (height < 10)
            //    {
            //        interval = 0.2;
            //    }
            //    else if (height < 50)
            //    {
            //        interval = 1;
            //    }
            //    else if (height < 100)
            //    {
            //        interval = 2;
            //    }
            //    else if (height < 200)
            //    {
            //        interval = 5;
            //    }
            //    else
            //    {
            //        interval = 10;
            //    }
            //}

            //return interval;

            double interval = Math.Pow(10, -8);
            int index = 0;
            double[] ratios = { 2, 2.5, 2 };
            while ((height / interval) > 40)
            {
                interval *= ratios[index++];
                if (index > ratios.Length - 1)
                {
                    index = 0;
                }
            }

            return interval;
        }
    }
}
