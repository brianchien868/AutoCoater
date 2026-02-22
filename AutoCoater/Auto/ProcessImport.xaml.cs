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

using Microsoft.Win32;
using System.IO;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// Interaction logic for ProcessImport.xaml
    /// </summary>
    public partial class ProcessImport : Window
    {
        private class DataSourceObject
        {
            internal string material;
            internal double finalThickness;
        }

        private ProcessEditor Editor;
        private List<DataSourceObject> DataSourceList;

        public ProcessImport(ProcessEditor editor)
        {
            InitializeComponent();
            
            this.Editor = editor;
        }

        private void btnDataSource_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();
            openDialog.Filter = "tfd files (*.tfd) | *.tfd";
            openDialog.InitialDirectory = Resource.DATA_DIR;
            openDialog.RestoreDirectory = true;
            if (openDialog.ShowDialog() == true)
            {
                LoadDataSourceFile(openDialog.FileName);
            }
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            UpdateData();
        }

        private void LoadDataSourceFile(string fileName)
        {
            if (Editor.DataList.Count == 0)
            {
                return;
            }

            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(fileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataSourceList = new List<DataSourceObject>();
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.Split('*')[0] == "LAYER")
                    {
                        ReadDataSource(line);
                    }
                }
                FileInfo file = new FileInfo(fileName);
                lblDataSource.Content = this.FindResource("label_editor_data_source").ToString() + file.Name;
                lblTotalLayers.Content = this.FindResource("label_editor_total_layers").ToString() + DataSourceList.Count;
                int from = 0;
                for (int i = 0; i < Editor.DataList.Count; i++)
                {
                    ProcessEditor.DataObject data = Editor.DataList[i];
                    if (data.LayerMethod == "SOAK" || data.LayerMethod == "CLEAN" || data.LayerMethod == "TIME")
                    {
                        continue;
                    }
                    else
                    {
                        from = i + 1;
                        break;
                    }
                }
                tbFrom.Text = from.ToString();
                tbTo.Text = (from + DataSourceList.Count - 1).ToString();
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessImport -> LoadDataSourceFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void ReadDataSource(string data)
        {
            string[] tokens = data.Split('*');
            DataSourceObject layer = new DataSourceObject();
            double dValue;

            if (System.Array.IndexOf<string>(Editor.MATERIAL_NAMES, tokens[2]) != -1)
            {
                layer.material = tokens[2];
            }
            if (double.TryParse(tokens[4], out dValue))
            {
                dValue /= 100;
                dValue = Math.Round(dValue, 4);
                layer.finalThickness = dValue;
            }

            int index = 0;
            if (int.TryParse(tokens[1], out index) && index > 0)
            {
                DataSourceList.Insert(index - 1, layer);
            }
        }

        private void UpdateData()
        {
            int from = -1;
            int to = -1;

            if (!int.TryParse(tbFrom.Text, out from) || from <= 0 || from > Editor.DataList.Count)
            {
                MessageBox.Show("起始膜層錯誤");
                return;
            }
            if (!int.TryParse(tbTo.Text, out to) || to <= 0 || to > Editor.DataList.Count)
            {
                MessageBox.Show("最終膜層錯誤");
                return;
            }
            if (from > to)
            {
                MessageBox.Show("起始膜層大於最終膜層");
                return;
            }

            for (int i = from, j = 0; i <= to && j < DataSourceList.Count; i++, j++)
            {
                if (DataSourceList[j].material != null)
                {
                    Editor.DataList[i - 1].Material = DataSourceList[j].material;
                }
                Editor.DataList[i - 1].FinalThickness = DataSourceList[j].finalThickness;
            }

            Editor.ContentLayout.ItemsSource = null;
            Editor.ContentLayout.ItemsSource = Editor.DataList;
        }
    }
}
