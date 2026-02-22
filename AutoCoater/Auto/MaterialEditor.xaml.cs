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
using WinForms = System.Windows.Forms;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// MaterialEditor.xaml 的互動邏輯
    /// </summary>
    public partial class MaterialEditor : Window, Language
    {
        private string CONFIG_FILE = Resource.CONFIG_DIR + "Material.txt";
        private bool Modified;

        public MaterialEditor()
        {
            InitializeComponent();
            Modified = false;
            
            InitText();
            ReadConfig();
        }

        private void InitText()
        {
            //
        }

        private void ReadConfig()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(CONFIG_FILE, FileMode.Open);
                sr = new StreamReader(fs);
                string line = null;
                while ((line = sr.ReadLine()) != null && line != string.Empty)
                {
                    MaterialList.Items.Add(line);
                }
                lblMaterialCount.Content = this.FindResource("label_editor_total_rows").ToString()
                    + MaterialList.Items.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MaterialEditor -> ReadConfig(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void MaterialList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MaterialList.SelectedIndex != -1)
            {
                tbMaterialName.Text = MaterialList.SelectedItem.ToString();
            }
        }

        private int NameExists(string name)
        {
            int index = -1;
            foreach (object item in MaterialList.Items)
            {
                if (name.ToUpper() == item.ToString().ToUpper())
                {
                    index = MaterialList.Items.IndexOf(item);
                    break;
                }
            }

            return index;
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            string name = tbMaterialName.Text;

            if (name == null || name == string.Empty)
            {
                MessageBox.Show(this.FindResource("info_material_name_empty").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }
            else if (NameExists(name) >= 0)
            {
                MessageBox.Show(this.FindResource("info_material_name_repeat").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Exclamation);
            }
            else
            {
                MaterialList.Items.Add(name);
                Modified = true;
                lblMaterialCount.Content = this.FindResource("label_editor_total_rows").ToString() + MaterialList.Items.Count;
            }
        }

        //private void btnModify_Click(object sender, RoutedEventArgs e)
        //{
        //    string name = tbMaterialName.Text;
        //    int index = NameExists(name);

        //    if (MaterialList.SelectedIndex < 0)
        //    {
        //        return;
        //    }
        //    else if (name == null || name == string.Empty)
        //    {
        //        MessageBox.Show(this.FindResource("info_material_name_empty").ToString(), string.Empty,
        //            MessageBoxButton.OK, MessageBoxImage.Exclamation);
        //    }
        //    else if (index != MaterialList.SelectedIndex)
        //    {
        //        MessageBox.Show(this.FindResource("info_material_name_repeat").ToString(), string.Empty,
        //            MessageBoxButton.OK, MessageBoxImage.Exclamation);
        //    }
        //    else
        //    {
        //        MaterialList.Items.Remove(MaterialList.SelectedItem);
        //        MaterialList.Items.Add(name);
        //    }
        //}

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var selected = new System.Collections.ArrayList(MaterialList.SelectedItems);
            foreach (var item in selected)
            {
                MaterialList.Items.Remove(item);
                Modified = true;
            }

            lblMaterialCount.Content = this.FindResource("label_editor_total_rows").ToString() + MaterialList.Items.Count;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            int total = WriteConfig();
            if (total >= 0)
            {
                MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Modified = false;
            }
            else
            {
                MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int WriteConfig()
        {
            FileStream fs = null;
            StreamWriter sw = null;
            int count = 0;
            try
            {
                fs = new FileStream(CONFIG_FILE, FileMode.Truncate);
                sw = new StreamWriter(fs);
                foreach (object item in MaterialList.Items)
                {
                    if (item != null && item.ToString() != string.Empty)
                    {
                        sw.WriteLine(item);
                        count++;
                    }
                }
            }
            catch (Exception ex)
            {
                count = -1;
                VCUtils.Log("MaterialEditor -> WriteConfig(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (sw != null)
                {
                    sw.Close();
                    sw = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }

            return count;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("material_editor");
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (Modified)
            {
                e.Cancel = PromptSaveFile();
            }
        }

        private bool PromptSaveFile()
        {
            MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_config").ToString(),
                string.Empty, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                int total = WriteConfig();
                if (total >= 0)
                {
                    MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    Modified = false;
                }
                else
                {
                    MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }

                return false;
            }
            else if (result == MessageBoxResult.No)
            {
                return false;
            }
            else if (result == MessageBoxResult.Cancel)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        public void SetLanguage()
        {
            InitText();
        }

		private void btnConvertFormat_Materia_Click(object sender, RoutedEventArgs e)
		{
			WinForms.FolderBrowserDialog folderDialog = new WinForms.FolderBrowserDialog();
			folderDialog.Description = "請選擇材料檔案資料夾";
			folderDialog.ShowNewFolderButton = false;

			if (folderDialog.ShowDialog() == WinForms.DialogResult.OK)
			{
				string outputFile = @"D:\LP\config\Material.txt";

				if (FileConvertManager.ConvertMaterialFolderToTxt(folderDialog.SelectedPath, outputFile))
				{
					// 清空現有清單
					MaterialList.Items.Clear();

					// 重新載入材料清單
					ReadConfig();

					MessageBox.Show("轉換成功", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
				}
				else
				{
					MessageBox.Show("轉換失敗，請檢查資料夾是否包含檔案", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
		}
	}
}
