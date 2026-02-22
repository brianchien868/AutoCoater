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
using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// EGunEditor.xaml 的互動邏輯
    /// </summary>
    public partial class EGunEditor : Window
    {
        private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "EGun.txt";
        private static readonly string CONFIG_DELIMITER = "=";
        //private static readonly string COMMENT_DELIMITER = "#";
        private static readonly string DATA_DELIMITER = " ";
		internal string[] MATERIAL_NAMES;
		internal string DataFileName;
        internal ObservableCollection<DataObject> DataList;
        private readonly string[] COLUMN_NAMES;
        private EditorAction CurrentAction;

        public class DataObject
        {
			public static ObservableCollection<string> MaterialNames { get; set; }
			public DataObject()
            {
            }
			public string Name { get; set; }
			public int TR1 { get; set; }	
            public int TS1 { get; set; }
            public int TR2 { get; set; }
            public int TS2 { get; set; }
            public int TR3 { get; set; }
            public int TS3 { get; set; }
            public double PW1 { get; set; }
            public double PW2 { get; set; }
            public double PW3 { get; set; }
            public int SC1 { get; set; }
            public int SC2 { get; set; }
            public int SC3 { get; set; }
            public int ShutterNo { get; set; }
            public int Masker { get; set; }
            public double Rate { get; set; }
            public double Density { get; set; }
            public double ZRatio { get; set; }
        }

        private MainWindow MainWin;

        public EGunEditor(MainWindow win = null)
        {
            InitializeComponent();

            this.MainWin = win;
            DataList = new ObservableCollection<DataObject>();
			ReadMaterials();
			COLUMN_NAMES = new string[] {
				this.FindResource("label_egun_material").ToString(),
				this.FindResource("label_egun_tr1").ToString(),
                this.FindResource("label_egun_ts1").ToString(),
                this.FindResource("label_egun_tr2").ToString(),
                this.FindResource("label_egun_ts2").ToString(),
                this.FindResource("label_egun_tr3").ToString(),
                this.FindResource("label_egun_ts3").ToString(),
                this.FindResource("label_egun_pw1").ToString(),
                this.FindResource("label_egun_pw2").ToString(),
                this.FindResource("label_egun_pw3").ToString(),
                this.FindResource("label_egun_sw1").ToString(),
                this.FindResource("label_egun_sw2").ToString(),
                this.FindResource("label_egun_sw3").ToString(),
                this.FindResource("label_egun_shutter_number").ToString(),
                this.FindResource("label_egun_masker").ToString(),
                this.FindResource("label_egun_rate").ToString(),
                this.FindResource("label_egun_density").ToString(),
                this.FindResource("label_egun_zfactor").ToString()
            };

            DataFileName = CONFIG_FILE;
            LoadDataFile();

            InitHeader();
            InitContent();
            InitFooter();

            CurrentAction = EditorAction.Finished;
            ToggleButtonState();
            RefreshCurrentPage();
            // 20251022 自動調整視窗大小 by Brian
            this.Loaded += (s, e) => AutoResizeWindow();
        }

        private void InitHeader()
        {
            //HeaderLayout.ShowGridLines = true;
        }

        private void InitContent()
		{
			DataObject.MaterialNames = new ObservableCollection<string>(MATERIAL_NAMES);
			//ContentLayout.ShowGridLines = true;
			AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Name"), 105);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[1], new Binding("TR1"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[2], new Binding("TS1"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[3], new Binding("TR2"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[4], new Binding("TS2"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[5], new Binding("TR3"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[6], new Binding("TS3"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[7], new Binding("PW1"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[8], new Binding("PW2"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[9], new Binding("PW3"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[10], new Binding("SC1"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[11], new Binding("SC2"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[12], new Binding("SC3"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[13], new Binding("ShutterNo"), 60);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[14], new Binding("Masker"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[15], new Binding("Rate"), 55);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[16], new Binding("Density"), 60);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[17], new Binding("ZRatio"), 65);

            ContentLayout.ItemsSource = DataList;
            ContentLayout.ItemContainerGenerator.ItemsChanged += ItemContainerGenerator_ItemsChanged;
        }

        private void ItemContainerGenerator_ItemsChanged(object sender, ItemsChangedEventArgs e)
        {
            if (ContentLayout.ItemsSource == null)
            {
                return;
            }

            DataGridRow row;
            foreach (var item in ContentLayout.ItemsSource)
            {
                row = (DataGridRow)ContentLayout.ItemContainerGenerator.ContainerFromItem(item);
                if (row != null)
                {
                    row.Header = (row.GetIndex() + 1).ToString();
                }
            }
        }
         // 20251022 新增: 根據 DataGrid 欄位和螢幕大小自動調整視窗尺寸 by Brian
        private void AutoResizeWindow()
        {
            this.UpdateLayout(); // 強制更新佈局

            // 計算 DataGrid 所有欄位的總寬度
            double totalColumnsWidth = 0;
            foreach (var column in ContentLayout.Columns)
            {
                totalColumnsWidth += column.ActualWidth;
            }

            // 額外空間:行號欄(50) + 捲軸(20) + 邊距(40)
            double windowWidth = totalColumnsWidth + 110;

            // 限制最小和最大寬度
            windowWidth = Math.Max(windowWidth, this.MinWidth);
            windowWidth = Math.Min(windowWidth, SystemParameters.WorkArea.Width * 0.95);

            this.Width = windowWidth;

            // 設定高度為螢幕工作區的85%(避免超出螢幕)
            double maxHeight = SystemParameters.WorkArea.Height * 0.85;
            this.MaxHeight = maxHeight;

            // 如果目前高度超過最大值,調整為最大值
            if (this.ActualHeight > maxHeight)
            {
                this.Height = maxHeight;
            }
        }

        private void AddCheckBoxColumn(DataGrid grid, string header, Binding binding)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(CheckBox));

            binding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            binding.Mode = BindingMode.TwoWay;
            factory.SetBinding(CheckBox.IsCheckedProperty, binding);
            factory.AddHandler(CheckBox.CheckedEvent, new RoutedEventHandler(CheckBoxCheckedChanged));
            factory.AddHandler(CheckBox.UncheckedEvent, new RoutedEventHandler(CheckBoxCheckedChanged));
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;

            grid.Columns.Add(column);
        }

        private void AddComboBoxColumn(DataGrid grid, string header, Binding source, Binding selected, double width)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(ComboBox));

            source.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            selected.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            source.Mode = BindingMode.TwoWay;
            selected.Mode = BindingMode.TwoWay;
            factory.SetBinding(ComboBox.ItemsSourceProperty, source);
            factory.SetBinding(ComboBox.SelectedValueProperty, selected);
            factory.AddHandler(ComboBox.SelectionChangedEvent, new SelectionChangedEventHandler(ComboBoxSelectedIndexChanged));
            factory.SetValue(ComboBox.StyleProperty, App.Current.TryFindResource("DataGridComboBoxStyle"));
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;
            column.Width = width;

            grid.Columns.Add(column);
        }

        private void AddTextBlockColumn(DataGrid grid, string header, Binding binding)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(TextBlock));

            binding.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
            binding.Mode = BindingMode.TwoWay;
            factory.SetBinding(TextBlock.TextProperty, binding);
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;

            grid.Columns.Add(column);
        }

        private void AddTextBoxColumn(DataGrid grid, string header, Binding binding, double width)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(TextBox));

            binding.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
            binding.Mode = BindingMode.TwoWay;
            binding.NotifyOnValidationError = true;
            factory.SetBinding(TextBox.TextProperty, binding);
            factory.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(TextBoxTextChanged));
            factory.AddHandler(Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>(TextBoxTextError));
            factory.SetValue(TextBox.StyleProperty, App.Current.TryFindResource("DataGridTextBoxStyle"));
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;
            column.Width = width;

            grid.Columns.Add(column);
        }

        private void InitFooter()
        {
            //FooterLayout.ShowGridLines = true;
            btnNewFile.Visibility = System.Windows.Visibility.Collapsed;
            btnOpenFile.Visibility = System.Windows.Visibility.Collapsed;
            btnSaveAs.Visibility = System.Windows.Visibility.Collapsed;
        }

        private void ToggleButtonState()
        {
            if (DataFileName == null)
            {
                btnNewFile.IsEnabled = false;
                btnSaveFile.IsEnabled = false;
                btnSaveAs.IsEnabled = false;
            }
            else if (DataFileName == string.Empty)
            {
                btnNewFile.IsEnabled = true;
                btnSaveFile.IsEnabled = false;
                btnSaveAs.IsEnabled = true;
            }
            else
            {
                btnNewFile.IsEnabled = true;
                btnSaveFile.IsEnabled = true;
                btnSaveAs.IsEnabled = true;
            }
        }

        internal void RefreshCurrentPage()
        {
            //ContentLayout.ItemsSource = null;
            ContentLayout.ItemsSource = DataList;

            lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
        }

        private void LoadDataFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(DataFileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataList = new ObservableCollection<DataObject>();
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("EGun"))
                    {
                        ReadData(line.Split(CONFIG_DELIMITER.ToCharArray())[1]);
                    }
                    else
                    {
                        ReadConfig(line);
                    }
                }
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
                lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("EGunEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void ReadConfig(string config)
        {
            //string[] tokens = config.Split(CONFIG_DELIMITER.ToCharArray());
            //if (tokens.Length != 2)
            //{
            //    return;
            //}

            //switch (tokens[0])
            //{
            //    case "TotalRatio":
            //        tbTotalRatio.Text = tokens[1];
            //        break;
            //    case "ChamberTemp":
            //        tbChamberTemp.Text = tokens[1];
            //        break;
            //    case "IonSrcDelay":
            //        tbIonSrcDelay.Text = tokens[1];
            //        break;
            //}
        }
		private void ReadMaterials()
		{
			FileStream fs = null;
			StreamReader sr = null;
			List<string> MaterialList = new List<string>();
			try
			{
				fs = new FileStream(VCUtils.CONFIG_DIR + "Material.txt", FileMode.Open);
				sr = new StreamReader(fs, Encoding.Default);
				string line;
				while ((line = sr.ReadLine()) != null && line != string.Empty)
				{
					MaterialList.Add(line);
				}
				MATERIAL_NAMES = MaterialList.ToArray();
			}
			catch (Exception ex)
			{
				VCUtils.Log("Xtc3Editor -> ReadMaterials(): " + ex.ToString(), DeviceType.AutoCoater);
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
		private void ReadData(string data)
        {
            string[] tokens = data.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            DataObject egun = new DataObject();
            int iValue;
            double dValue;

            if (tokens.Length < 2)
                return;

			// tokens[0] = 項次（序號）
			// 判斷是否有材料名稱欄位
			int d = 1; // 預設無材料名稱，資料從 index 1 開始
			if (tokens.Length > 1 && System.Array.IndexOf<string>(MATERIAL_NAMES, tokens[1]) != -1)
			{
				egun.Name = tokens[1];
				d = 2; // 有材料名稱，資料從 index 2 開始
			}
			else if (tokens.Length > 1 && !double.TryParse(tokens[1], out dValue))
			{
				// tokens[1] 不是數字，視為材料名稱
				d = 2;
			}

			if (tokens.Length > d && int.TryParse(tokens[d], out iValue))
                egun.TR1 = iValue;
            if (tokens.Length > d + 1 && int.TryParse(tokens[d + 1], out iValue))
                egun.TS1 = iValue;
            if (tokens.Length > d + 2 && int.TryParse(tokens[d + 2], out iValue))
                egun.TR2 = iValue;
            if (tokens.Length > d + 3 && int.TryParse(tokens[d + 3], out iValue))
                egun.TS2 = iValue;
            if (tokens.Length > d + 4 && int.TryParse(tokens[d + 4], out iValue))
                egun.TR3 = iValue;
            if (tokens.Length > d + 5 && int.TryParse(tokens[d + 5], out iValue))
                egun.TS3 = iValue;
            if (tokens.Length > d + 6 && double.TryParse(tokens[d + 6], out dValue))
                egun.PW1 = dValue;
            if (tokens.Length > d + 7 && double.TryParse(tokens[d + 7], out dValue))
                egun.PW2 = dValue;
            if (tokens.Length > d + 8 && double.TryParse(tokens[d + 8], out dValue))
                egun.PW3 = dValue;
            if (tokens.Length > d + 9 && int.TryParse(tokens[d + 9], out iValue))
                egun.SC1 = iValue;
            if (tokens.Length > d + 10 && int.TryParse(tokens[d + 10], out iValue))
                egun.SC2 = iValue;
            if (tokens.Length > d + 11 && int.TryParse(tokens[d + 11], out iValue))
                egun.SC3 = iValue;
            if (tokens.Length > d + 12 && int.TryParse(tokens[d + 12], out iValue))
                egun.ShutterNo = iValue;
            if (tokens.Length > d + 13 && int.TryParse(tokens[d + 13], out iValue))
                egun.Masker = iValue;
            if (tokens.Length > d + 14 && double.TryParse(tokens[d + 14], out dValue))
                egun.Rate = dValue;
            if (tokens.Length > d + 15 && double.TryParse(tokens[d + 15], out dValue))
                egun.Density = dValue;
            if (tokens.Length > d + 16 && double.TryParse(tokens[d + 16], out dValue))
                egun.ZRatio = dValue;

            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, egun);
            }
        }

        private string CheckData()
        {
            StringBuilder message = new StringBuilder();

            return message.ToString();
        }

        internal bool SaveDataFile()
        {
            bool success = false;
            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);
            try
            {
                sw.WriteLine("TotalEGun=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 0; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i].Replace("\r\n", ""));
                }
                sw.WriteLine(header);

                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject egun = DataList[i];
                    StringBuilder line = new StringBuilder("EGun" + (i + 1) + "=");
                    line.Append(i + 1)
						.Append(DATA_DELIMITER + egun.Name)
						.Append(DATA_DELIMITER + egun.TR1)
                        .Append(DATA_DELIMITER + egun.TS1)
                        .Append(DATA_DELIMITER + egun.TR2)
                        .Append(DATA_DELIMITER + egun.TS2)
                        .Append(DATA_DELIMITER + egun.TR3)
                        .Append(DATA_DELIMITER + egun.TS3)
                        .Append(DATA_DELIMITER + egun.PW1)
                        .Append(DATA_DELIMITER + egun.PW2)
                        .Append(DATA_DELIMITER + egun.PW3)
                        .Append(DATA_DELIMITER + egun.SC1)
                        .Append(DATA_DELIMITER + egun.SC2)
                        .Append(DATA_DELIMITER + egun.SC3)
                        .Append(DATA_DELIMITER + egun.ShutterNo)
                        .Append(DATA_DELIMITER + egun.Masker)
                        .Append(DATA_DELIMITER + egun.Rate)
                        .Append(DATA_DELIMITER + egun.Density)
                        .Append(DATA_DELIMITER + egun.ZRatio);
                    sw.WriteLine(line);
                    sw.Flush();
                    success = true;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("EGunEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            return success;
        }

        private void btnInsert_Click(object sender, RoutedEventArgs e)
        {
            if (DataFileName == null)
            {
                DataFileName = string.Empty;
            }

            int index = ContentLayout.SelectedIndex;
            if (index == -1)
            {
                DataList.Add(new DataObject());
            }
            else
            {
                DataList.Insert(index, new DataObject());
            }

            CurrentAction = EditorAction.Insert;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            if (index == -1)
            {
            }
            else
            {
                ContentLayout.SelectedIndex = index;
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            List<int> selectedIndexes = new List<int>();
            foreach (DataObject item in ContentLayout.SelectedItems)
            {
                selectedIndexes.Add(ContentLayout.Items.IndexOf(item));
            }

            selectedIndexes.Sort();
            for (int i = selectedIndexes.Count - 1; i >= 0; i--)
            {
                DataList.RemoveAt(selectedIndexes[i]);
            }

            CurrentAction = EditorAction.Delete;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnMoveUp_Click(object sender, RoutedEventArgs e)
        {
            int index = ContentLayout.SelectedIndex;
            if (index > 0)
            {
                var tmp = DataList[index];
                DataList[index] = DataList[index - 1];
                DataList[index - 1] = tmp;
            }
            else
            {
                return;
            }

            CurrentAction = EditorAction.MoveUp;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            ContentLayout.SelectedIndex = index - 1;
        }

        private void btnMoveDown_Click(object sender, RoutedEventArgs e)
        {
            int index = ContentLayout.SelectedIndex;
            if ((0 <= index) && (index < ContentLayout.Items.Count - 1))
            {
                var tmp = DataList[index];
                DataList[index] = DataList[index + 1];
                DataList[index + 1] = tmp;
            }
            else
            {
                return;
            }

            CurrentAction = EditorAction.MoveDown;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            ContentLayout.SelectedIndex = index + 1;
        }

        private void btnNewFile_Click(object sender, RoutedEventArgs e)
        {
            DataList = new ObservableCollection<DataObject>();
            DataFileName = string.Empty;
            lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString();
            lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString();

            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnOpenFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();
            openDialog.Filter = "txt files (*.txt) | *.txt";
            openDialog.InitialDirectory = Resource.CONFIG_DIR;
            openDialog.RestoreDirectory = true;
            if (openDialog.ShowDialog() == true)
            {
                DataFileName = openDialog.FileName;
                LoadDataFile();
            }

            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnSaveFile_Click(object sender, RoutedEventArgs e)
        {
            string message = CheckData();
            if (message != string.Empty)
            {
                MessageBox.Show(message, "", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (SaveDataFile())
            {
                MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            UpdateParameters();
        }

        private void btnSaveAs_Click(object sender, RoutedEventArgs e)
        {
            string message = CheckData();
            if (message != string.Empty)
            {
                MessageBox.Show(message, "", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "txt files (*.txt) | *.txt";
            saveDialog.InitialDirectory = Resource.CONFIG_DIR;
            saveDialog.RestoreDirectory = true;
            if (saveDialog.ShowDialog() == true)
            {
                DataFileName = saveDialog.FileName;
                if (SaveDataFile())
                {
                    FileInfo file = new FileInfo(DataFileName);
                    lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
                    MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void UpdateParameters()
        {
            if (MainWin != null && MainWin.Process != null)
            {
                MainWin.Process.IsEGunDataChanged = true;
            }

            if (MainWin != null && MainWin.Process != null
                && MainWin.Process.iEGunNo >= 1 && MainWin.Process.iEGunNo <= DataList.Count)
            {
                MainWin.Process.iTR1 = DataList[MainWin.Process.iEGunNo - 1].TR1;
                MainWin.Process.iTR2 = DataList[MainWin.Process.iEGunNo - 1].TR2;
                MainWin.Process.iTR3 = DataList[MainWin.Process.iEGunNo - 1].TR3;
                MainWin.Process.iTS1 = DataList[MainWin.Process.iEGunNo - 1].TS1;
                MainWin.Process.iTS2 = DataList[MainWin.Process.iEGunNo - 1].TS2;
                MainWin.Process.iTS3 = DataList[MainWin.Process.iEGunNo - 1].TS3;
                MainWin.Process.dPW1 = DataList[MainWin.Process.iEGunNo - 1].PW1;
                MainWin.Process.dPW2 = DataList[MainWin.Process.iEGunNo - 1].PW2;
                MainWin.Process.dPW3 = DataList[MainWin.Process.iEGunNo - 1].PW3;
                MainWin.Process.iSW1 = DataList[MainWin.Process.iEGunNo - 1].SC1;
                MainWin.Process.iSW2 = DataList[MainWin.Process.iEGunNo - 1].SC2;
                MainWin.Process.iSW3 = DataList[MainWin.Process.iEGunNo - 1].SC3;
                MainWin.Process.iEGunShutterNo = DataList[MainWin.Process.iEGunNo - 1].ShutterNo;
                MainWin.Process.iMasker = DataList[MainWin.Process.iEGunNo - 1].Masker;
                MainWin.Process.dRate = DataList[MainWin.Process.iEGunNo - 1].Rate;
                MainWin.Process.dDensity = DataList[MainWin.Process.iEGunNo - 1].Density;
                MainWin.Process.dZFactor = DataList[MainWin.Process.iEGunNo - 1].ZRatio;
            }
        }

        private void CheckBoxCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }
        }

        private void ComboBoxSelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }
        }

        private void TextBoxTextChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }
        }

        private void TextBoxTextError(object sender, ValidationErrorEventArgs e)
        {
            if (e.Action == ValidationErrorEventAction.Added)
            {
                MessageBox.Show(App.Current.TryFindResource("info_data_format_error").ToString());
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("egun_editor");
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (DataFileName != null)
            {
                e.Cancel = PromptSaveBeforeExit();
            }
        }

        private bool PromptSaveBeforeExit()
        {
            btnExit.Focus();

            MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_before_exit").ToString(),
                string.Empty, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (string.IsNullOrEmpty(DataFileName))
                {
                    btnSaveAs_Click(null, null);
                    return false;
                }
                else
                {
                    btnSaveFile_Click(null, null);
                    return false;
                }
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

        private void ContentLayout_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

		private void btnConvertFormat_Egun_Click(object sender, RoutedEventArgs e)
		{
			OpenFileDialog openDialog = new OpenFileDialog();
			openDialog.Filter = "DEF files (*.DEF) | *.DEF";
			openDialog.RestoreDirectory = true;
			openDialog.Multiselect = true;  // 啟用多選 - 20250106 by Brian

			if (openDialog.ShowDialog() == true)
			{
				string[] selectedFiles = openDialog.FileNames;

				if (selectedFiles.Length == 1)
				{
					// 單檔模式：保持原有行為
					string convertedFile = FileConvertManager.ConvertEGunDefFile(selectedFiles[0], @"D:\LP\config");

					if (convertedFile != null)
					{
						DataFileName = convertedFile;
						LoadDataFile();
						RefreshCurrentPage();
						MessageBox.Show("轉換成功", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
					}
				}
				else
				{
					// 批量模式 - 20250106 by Brian
					var result = FileConvertManager.ConvertEGunDefFile(selectedFiles, @"D:\LP\config");

					if (result.HasSuccess)
					{
						DataFileName = result.FirstSuccessFile;
						LoadDataFile();
						RefreshCurrentPage();

						MessageBox.Show(
							$"批量轉換完成\n成功: {result.SuccessCount}/{result.TotalFiles}",
							"完成",
							MessageBoxButton.OK,
							MessageBoxImage.Information
						);
					}
					else
					{
						MessageBox.Show(
							"所有檔案轉換失敗，請檢查 Log",
							"錯誤",
							MessageBoxButton.OK,
							MessageBoxImage.Error
						);
					}
				}
			}
        }
    }
}
