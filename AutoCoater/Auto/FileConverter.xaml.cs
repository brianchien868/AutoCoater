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
    /// Interaction logic for FileConverter.xaml
    /// </summary>
    public partial class FileConverter : Window
    {
        private readonly string PROCESS_DIR;
        private readonly string CONFIG_DIR;

        public FileConverter()
        {
            InitializeComponent();

            PROCESS_DIR = "D:\\LPX601\\system\\process";
            CONFIG_DIR = "D:\\LPX601\\system";

            cbEditor.Items.Add(this.TryFindResource("menu_edit_process").ToString());
            cbEditor.Items.Add(this.TryFindResource("menu_edit_egun").ToString());
            cbEditor.Items.Add(this.TryFindResource("menu_edit_ionsrc").ToString());
            cbEditor.SelectedIndex = 0;
            LoadFileList();
        }

        private void LoadFileList()
        {
            FileList.Items.Clear();

            if (cbEditor.SelectedIndex == 0)
            {
                string[] fileNames = Directory.GetFiles(PROCESS_DIR, "*.*", SearchOption.AllDirectories);
                for (int i = 0; i < fileNames.Length; i++)
                {
                    FileList.Items.Add(fileNames[i]);
                }
            }
            else if (cbEditor.SelectedIndex == 1)
            {
                string fileName = System.IO.Path.Combine(CONFIG_DIR, "EGun_Config.txt");
                if (File.Exists(fileName))
                {
                    FileList.Items.Add(fileName);
                }
                else
                {
                    FileList.Items.Add("File not found!");
                }
            }
            else if (cbEditor.SelectedIndex == 2)
            {
                string fileName = System.IO.Path.Combine(CONFIG_DIR, "KRI_Config.txt");
                if (File.Exists(fileName))
                {
                    FileList.Items.Add(fileName);
                }
                else
                {
                    FileList.Items.Add("File not found!");
                }
            }
            lblTotalFiles.Content = this.TryFindResource("label_editor_total_rows").ToString()
                + FileList.Items.Count;
        }

        private void btnModify_Click(object sender, RoutedEventArgs e)
        {
            if (cbEditor.SelectedIndex == 0)
            {
                ProcessEditor editor = new ProcessEditor();

                for (int i = 0; i < FileList.Items.Count; i++)
                {
                    editor.DataFileName = FileList.Items[i].ToString();
                    editor.LoadOldDataFile();
                    editor.SaveDataFile();
                }

                editor.Close();
            }
            else if (cbEditor.SelectedIndex == 1)
            {
                //EGunEditor editor = new EGunEditor();

                //for (int i = 0; i < FileList.Items.Count; i++)
                //{
                //    editor.DataFileName = FileList.Items[i].ToString();
                //    editor.LoadOldDataFile();
                //    editor.SaveDataFile();
                //}

                //editor.Close();
            }
            else if (cbEditor.SelectedIndex == 2)
            {
                //IonSrcEditor editor = new IonSrcEditor();

                //for (int i = 0; i < FileList.Items.Count; i++)
                //{
                //    editor.DataFileName = FileList.Items[i].ToString();
                //    editor.LoadOldDataFile();
                //    editor.SaveDataFile();
                //}

                //editor.Close();
            }
            LoadFileList();
        }

        private void cbEditor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadFileList();
        }
    }
}
