using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoCoater
{
    public partial class PEChart : Form
    {
        public PEChart()
        {
            InitializeComponent();

            InitializeChart();
        }

        private void InitializeChart()
        {
            vcPlot.SetDataPoints(100);
            vcPlot.SetTitles("PEChart", "VCPlot");
            int index1 = vcPlot.AddGraph();
            int index2 = vcPlot.AddGraph();
            int index3 = vcPlot.AddGraph();

            vcPlot.Graph(index1).SetLegendColor(Color.Red);
            vcPlot.Graph(index1).SetYAxisColor(Color.Red);
            vcPlot.Graph(index1).SetYAxisLabel("Line " + index1);
            vcPlot.Graph(index1).SetLegendLabel("Line " + index1);
            vcPlot.Graph(index1).AddData(1, 1);
            vcPlot.Graph(index1).AddData(2, 2);
            vcPlot.Graph(index1).AddData(3, 3);
            vcPlot.Graph(index1).AddData(4, 4);

            vcPlot.Graph(index2).SetLegendColor(Color.Green);
            //vcPlot.Graph(index2).SetRYAxis();
            vcPlot.Graph(index2).SetRYAxisColor(Color.Green);
            vcPlot.Graph(index2).SetRYAxisLabel("Line " + index2);
            vcPlot.Graph(index2).SetLegendLabel("Line " + index2);
            vcPlot.Graph(index2).AddData(1, 4);
            vcPlot.Graph(index2).AddData(2, 3);
            vcPlot.Graph(index2).AddData(3, 2);
            vcPlot.Graph(index2).AddData(4, 1);

            vcPlot.Graph(index3).SetLegendColor(Color.Blue);
            //vcPlot.Graph(index3).SetRYAxis();
            vcPlot.Graph(index3).SetRYAxisColor(Color.Blue);
            vcPlot.Graph(index3).SetRYAxisLabel("Line " + index3);
            vcPlot.Graph(index3).SetLegendLabel("Line " + index3);
            vcPlot.Graph(index3).AddData(1, 2.5);
            vcPlot.Graph(index3).AddData(2, 2.5);
            vcPlot.Graph(index3).AddData(3, 2.5);
            vcPlot.Graph(index3).AddData(4, 2.5);

            vcPlot.RePlot();
        }
    }
}
