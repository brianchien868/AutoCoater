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

namespace Auto
{
    /// <summary>
    /// Interaction logic for ProcessTooling.xaml
    /// </summary>
    public partial class ProcessTooling : Window
    {
        private ProcessEditor Editor;

        public ProcessTooling(ProcessEditor editor)
        {
            InitializeComponent();

            this.Editor = editor;
            cbMaterial.ItemsSource = Editor.MATERIAL_NAMES;
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            UpdateData();
        }

        private void UpdateData()
        {
            double tooling = -1;

            if (cbMaterial.SelectedIndex >= 0 && tbTooling.Text != string.Empty && !double.TryParse(tbTooling.Text, out tooling))
            {
                MessageBox.Show("比例錯誤");
                return;
            }

            if (cbMaterial.SelectedIndex >= 0 && tooling > 0)
            {
                string material = cbMaterial.SelectedItem.ToString();
                for (int i = 1; i <= Editor.DataList.Count; i++)
                {
                    if (Editor.DataList[i - 1].Material == material)
                    {
                        Editor.DataList[i - 1].Tooling = tooling;
                    }
                }
            }

            Editor.ContentLayout.ItemsSource = null;
            Editor.ContentLayout.ItemsSource = Editor.DataList;
        }
    }
}
