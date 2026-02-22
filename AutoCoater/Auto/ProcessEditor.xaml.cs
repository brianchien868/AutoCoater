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
using System.ComponentModel;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// ProcessEditor.xaml 的互動邏輯
    /// </summary>
    public partial class ProcessEditor : Window
    {
        private static readonly string CONFIG_DELIMITER = "=";
        //private static readonly string COMMENT_DELIMITER = "#";
        private static readonly string DATA_DELIMITER = " ";

        internal string DataFileName;
        internal ObservableCollection<DataObject> DataList;
        internal string[] MATERIAL_NAMES;
        private readonly string[] COLUMN_NAMES;
        private readonly string[] LAYER_METHOD_NAMES;
        private EditorAction CurrentAction;

        public class DataObject : INotifyPropertyChanged
        {
            public static ObservableCollection<string> MaterialNames { get; set; }
            public static ObservableCollection<string> LayerMethodNames { get; set; }

            public DataObject()
            {
            }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }

            public string Material { get; set; }
            public double FinalThickness { get; set; }
            public double Tooling { get; set; }
            public string LayerMethod { get; set; }
            public double ThicknessTolerance { get; set; }
            public int MonitorPosition { get; set; }
            public int CruciblePosition { get; set; }

            private int _eGunNo;
            public int EGunNo
            {
                get { return _eGunNo; }
                set
                {
                    if (_eGunNo != value)
                    {
                        _eGunNo = value;
                        OnPropertyChanged("EGunNo");
                    }
                }
            }

            public int O2Method { get; set; }
            public double VacuumSet { get; set; }
            public double VacuumWait { get; set; }
            public int MaxDepositTime { get; set; }
            public int IonSrcNo { get; set; }
        }

        private MainWindow MainWin;

        public ProcessEditor(MainWindow win = null)
        {
            InitializeComponent();

            this.MainWin = win;
            DataList = new ObservableCollection<DataObject>();

            ReadMaterials();
            COLUMN_NAMES = new string[] {
                this.FindResource("label_process_material").ToString(),
                this.FindResource("label_process_thickness").ToString(),
                this.FindResource("label_process_tooling").ToString(),
                this.FindResource("label_process_method").ToString(),
                this.FindResource("label_process_thickness_tolerance").ToString(),
                this.FindResource("label_process_monitor").ToString(),
                this.FindResource("label_process_crucible").ToString(),
                this.FindResource("label_process_soak_number").ToString(),
                this.FindResource("label_process_gas_method").ToString(),
                this.FindResource("label_process_vacuum_flow").ToString(),
                this.FindResource("label_process_vacuum_wait").ToString(),
                this.FindResource("label_process_deposit_time_max").ToString(),
                this.FindResource("label_process_ionsrc_number").ToString(),
            };
            LAYER_METHOD_NAMES = (string[])this.FindResource("list_layer_method");

            if (MainWin != null)
            {
                DataFileName = MainWin.DepositFileName;
                if (!string.IsNullOrWhiteSpace(DataFileName))
                {
                    LoadDataFile();
                }
            }

            InitHeader();
            InitContent();
            InitFooter();

            CurrentAction = EditorAction.Finished;
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void InitHeader()
        {
            //HeaderLayout.ShowGridLines = true;
        }

        private void InitContent()
        {
            //ContentLayout.ShowGridLines = true;

            DataObject.MaterialNames = new ObservableCollection<string>(MATERIAL_NAMES);
            DataObject.LayerMethodNames = new ObservableCollection<string>(LAYER_METHOD_NAMES);

            // Material ComboBox 使用專用的事件處理器來自動更新 EGunNo（停用：融藥組別不再自動偵測調整）
            //AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Material"), 100,
            //    new SelectionChangedEventHandler(ComboBoxMaterialSelectedIndexChanged), "MaterialComboBox");
            AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Material"), 100);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[1], new Binding("FinalThickness"), 80);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[2], new Binding("Tooling"), 70);
            AddComboBoxColumn(ContentLayout, COLUMN_NAMES[3], new Binding("LayerMethodNames"), new Binding("LayerMethod"), 100);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[4], new Binding("ThicknessTolerance"), 80);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[5], new Binding("MonitorPosition"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[6], new Binding("CruciblePosition"), 80);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[7], new Binding("EGunNo"), 80);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[8], new Binding("O2Method"), 60);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[9], new Binding("VacuumSet"), 90);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[10], new Binding("VacuumWait"), 90);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[11], new Binding("MaxDepositTime"), 80);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[12], new Binding("IonSrcNo"), 90);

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
            AddComboBoxColumn(grid, header, source, selected, width, ComboBoxSelectedIndexChanged, null);
        }

        private void AddComboBoxColumn(DataGrid grid, string header, Binding source, Binding selected, double width,
            SelectionChangedEventHandler handler, string comboBoxName = null)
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
            factory.AddHandler(ComboBox.SelectionChangedEvent, handler);
            factory.SetValue(ComboBox.StyleProperty, App.Current.TryFindResource("DataGridComboBoxStyle"));

            // 如果有指定名稱，設定 ComboBox 的名稱
            if (!string.IsNullOrWhiteSpace(comboBoxName))
            {
                factory.SetValue(ComboBox.NameProperty, comboBoxName);
            }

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
                VCUtils.Log("ProcessEditor -> ReadMaterials(): " + ex.ToString(), DeviceType.AutoCoater);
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
            bool pumpTimeFound = false;
            try
            {
                fs = new FileStream(DataFileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataList = new ObservableCollection<DataObject>();
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("Layer"))
                    {
                        ReadData(line.Split(CONFIG_DELIMITER.ToCharArray())[1]);
                    }
                    else
                    {
                        if (line.StartsWith("PumpTime="))
                        {
                            pumpTimeFound = true;
                        }
                        ReadConfig(line);
                    }
                }
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
                lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            // 如果製程檔沒有PumpTime，從Config.txt載入預設值
            if (!pumpTimeFound)
            {
                LoadDefaultPumpTime();
            }

            // 自動套用材料名稱到 EGunNo 的映射（停用：載入檔案時應保留原始融藥組別值）
            //ApplyAutoEGunMapping();
        }

        internal void LoadOldDataFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(DataFileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataList = new ObservableCollection<DataObject>();
                string line;

                // Load config.
                tbTotalRatio.Text = "1";
                line = sr.ReadLine();
                if (line != null && line != string.Empty)
                {
                    tbChamberTemp.Text = line;
                }
                else
                {
                    MessageBox.Show("檔案格式錯誤", string.Empty, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);
                }
                line = sr.ReadLine();
                if (line != null && line != string.Empty)
                {
                    //tbIonSrcDelay.Text = line;
                }
                else
                {
                    MessageBox.Show("檔案格式錯誤", string.Empty, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);
                }
                string title = sr.ReadLine();
                string total = sr.ReadLine();

                // Load data.
                while ((line = sr.ReadLine()) != null)
                {
                    ReadData(line);
                }
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
                lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            // 自動套用材料名稱到 EGunNo 的映射（停用：載入檔案時應保留原始融藥組別值）
            //ApplyAutoEGunMapping();
        }

        private void ReadConfig(string config)
        {
            string[] tokens = config.Split(CONFIG_DELIMITER.ToCharArray());
            if (tokens.Length != 2)
            {
                return;
            }

            switch (tokens[0])
            {
                case "TotalRatio":
                    tbTotalRatio.Text = tokens[1];
                    break;
                case "PumpTime":
                    tbPumpTime.Text = tokens[1];
                    // 同步更新ConfigEditor的PumpTime顯示
                    SyncPumpTimeToConfigEditor(tokens[1]);
                    break;
                case "ChamberTemp":
                    tbChamberTemp.Text = tokens[1];
                    break;
                //case "IonSrcDelay":
                //    tbIonSrcDelay.Text = tokens[1];
                //    break;
            }
        }

        private void ReadData(string data)
        {
            string[] tokens = data.Split(DATA_DELIMITER.ToCharArray());
            DataObject layer = new DataObject();
            int iValue;
            double dValue;

            if (System.Array.IndexOf<string>(MATERIAL_NAMES, tokens[1]) != -1)
            {
                layer.Material = tokens[1];
            }
            else
            {
                MessageBox.Show("模材錯誤：" + tokens[1], string.Empty, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);
            }
            if (double.TryParse(tokens[2], out dValue))
            {
                layer.FinalThickness = dValue;
            }
            if (double.TryParse(tokens[3], out dValue))
            {
                layer.Tooling = dValue;
            }
            if (System.Array.IndexOf<string>(LAYER_METHOD_NAMES, tokens[4]) != -1)
            {
                layer.LayerMethod = tokens[4];
            }
            else if (tokens[4] == "S1-BOAT")
            {
                layer.LayerMethod = "S1BOAT";
            }
            else if (tokens[4] == "S2-BOAT")
            {
                layer.LayerMethod = "S2BOAT";
            }
            //else if (tokens[4] == "S3-BOAT")
            //{
            //    layer.LayerMethod = "S3BOAT";
            //}
            else
            {
                MessageBox.Show("方法錯誤：" + tokens[4], string.Empty, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);
            }
            if (double.TryParse(tokens[5], out dValue))
            {
                layer.ThicknessTolerance = dValue;
            }
            if (int.TryParse(tokens[6], out iValue))
            {
                layer.MonitorPosition = iValue;
            }
            if (int.TryParse(tokens[7], out iValue))
            {
                layer.CruciblePosition = iValue;
            }
            if (int.TryParse(tokens[8], out iValue))
            {
                layer.EGunNo = iValue;
            }
            if (int.TryParse(tokens[9], out iValue))
            {
                layer.O2Method = iValue;
            }
            if (double.TryParse(tokens[10], out dValue))
            {
                layer.VacuumSet = dValue;
            }
            if (double.TryParse(tokens[11], out dValue))
            {
                layer.VacuumWait = dValue;
            }
            if (int.TryParse(tokens[12], out iValue))
            {
                layer.MaxDepositTime = iValue;
            }
            if (int.TryParse(tokens[13], out iValue))
            {
                layer.IonSrcNo = iValue;
            }

            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, layer);
            }
        }

        private string CheckData()
        {
            StringBuilder message = new StringBuilder();
            for (int i = 0; i < DataList.Count; i++)
            {
                if (System.Array.IndexOf(MATERIAL_NAMES, DataList[i].Material) == -1)
                {
                    message.AppendLine((i + 1) + ": " + this.FindResource("info_material_input_error").ToString());
                }
                if (System.Array.IndexOf(LAYER_METHOD_NAMES, DataList[i].LayerMethod) == -1)
                {
                    message.AppendLine((i + 1) + ": " + this.FindResource("info_method_input_error").ToString());
                }
            }

            return message.ToString();
        }

        internal bool SaveDataFile()
        {
            bool success = false;
            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);
            try
            {
                sw.WriteLine("TotalRatio=" + tbTotalRatio.Text);
				sw.WriteLine("PumpTime=" + tbPumpTime.Text);
				sw.WriteLine("ChamberTemp=" + tbChamberTemp.Text);
                //sw.WriteLine("IonSrcDelay=" + tbIonSrcDelay.Text);
                sw.WriteLine("TotalLayers=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 1; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i].Replace("\r\n", ""));
                }
                sw.WriteLine(header);

                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject layer = DataList[i];
                    StringBuilder line = new StringBuilder("Layer" + (i + 1) + "=");
                    line.Append(i + 1)
                        .Append(DATA_DELIMITER + layer.Material)
                        .Append(DATA_DELIMITER + layer.FinalThickness)
                        .Append(DATA_DELIMITER + layer.Tooling)
                        .Append(DATA_DELIMITER + layer.LayerMethod)
                        .Append(DATA_DELIMITER + layer.ThicknessTolerance)
                        .Append(DATA_DELIMITER + layer.MonitorPosition)
                        .Append(DATA_DELIMITER + layer.CruciblePosition)
                        .Append(DATA_DELIMITER + layer.EGunNo)
                        .Append(DATA_DELIMITER + layer.O2Method)
                        .Append(DATA_DELIMITER + layer.VacuumSet)
                        .Append(DATA_DELIMITER + layer.VacuumWait)
                        .Append(DATA_DELIMITER + layer.MaxDepositTime)
                        .Append(DATA_DELIMITER + layer.IonSrcNo);
                    sw.WriteLine(line);
                    sw.Flush();
                    success = true;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            // 自動套用材料名稱到 EGunNo 的映射
            ApplyAutoEGunMapping();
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
			// 20250908 從Config.txt讀取預設排氣時間值 by Brian
			LoadDefaultPumpTime();
			ToggleButtonState();
            RefreshCurrentPage();
        }
		// 20250908 從Config.txt讀取預設排氣時間值 by Brian
		private void LoadDefaultPumpTime()
		{
			try
			{
				string configFile = VCUtils.CONFIG_DIR + "Config.txt";
				if (File.Exists(configFile))
				{
					Dictionary<string, string> config = new Dictionary<string, string>();
					using (StreamReader sr = new StreamReader(configFile))
					{
						string line;
						while ((line = sr.ReadLine()) != null)
						{
							if (line.Contains("="))
							{
								string[] parts = line.Split('=');
								if (parts.Length == 2)
								{
									config[parts[0].Trim()] = parts[1].Trim();
								}
							}
						}
					}

					if (config.TryGetValue("PumpTime", out string pumpTimeValue))
					{
						tbPumpTime.Text = pumpTimeValue;
						SyncPumpTimeToConfigEditor(pumpTimeValue);
					}
					else
					{
						tbPumpTime.Text = "0"; // 預設值
						SyncPumpTimeToConfigEditor("0");
					}
				}
				else
				{
					tbPumpTime.Text = "0"; // 預設值
					SyncPumpTimeToConfigEditor("0");
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("ProcessEditor -> LoadDefaultPumpTime(): " + ex.ToString(), DeviceType.AutoCoater);
				tbPumpTime.Text = "0"; // 錯誤時使用預設值
				SyncPumpTimeToConfigEditor("0");
			}
		}

		// 同步PumpTime到ConfigEditor顯示 by Brian
		private void SyncPumpTimeToConfigEditor(string pumpTimeValue)
		{
			try
			{
				// 如果ConfigEditor已開啟，同步更新其顯示值
				if (MainWindow.WindowMap.ContainsKey("config_editor"))
				{
					ConfigEditor configEditor = (ConfigEditor)MainWindow.WindowMap["config_editor"];
					configEditor.tbPumpTime.Text = pumpTimeValue;
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("ProcessEditor -> SyncPumpTimeToConfigEditor(): " + ex.ToString(), DeviceType.AutoCoater);
			}
		}

		// 20250923 更新PumpTime到Config.txt和ConfigEditor，製程檔案設定作為新預設值 by Brian
		private void SavePumpTimeToConfig()
		{
			try
			{
				string configFile = VCUtils.CONFIG_DIR + "Config.txt";
				Dictionary<string, string> config = new Dictionary<string, string>();

				// 讀取現有的Config.txt內容
				if (File.Exists(configFile))
				{
					using (StreamReader sr = new StreamReader(configFile))
					{
						string line;
						while ((line = sr.ReadLine()) != null)
						{
							if (line.Contains("="))
							{
								string[] parts = line.Split('=');
								if (parts.Length == 2)
								{
									config[parts[0].Trim()] = parts[1].Trim();
								}
							}
						}
					}
				}

				// 更新PumpTime值
				config["PumpTime"] = tbPumpTime.Text;

				// 寫回Config.txt
				using (StreamWriter sw = new StreamWriter(configFile))
				{
					foreach (var kvp in config)
					{
						sw.WriteLine(kvp.Key + "=" + kvp.Value);
					}
				}

				// 如果ConfigEditor已開啟，同步更新其顯示值
				if (MainWindow.WindowMap.ContainsKey("config_editor"))
				{
					ConfigEditor configEditor = (ConfigEditor)MainWindow.WindowMap["config_editor"];
					configEditor.tbPumpTime.Text = tbPumpTime.Text;
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("ProcessEditor -> SavePumpTimeToConfig(): " + ex.ToString(), DeviceType.AutoCoater);
			}
		}
		private void btnOpenFile_Click(object sender, RoutedEventArgs e)
		{
			// 開啟製程檔，支援 .txt 和 .tfc 檔案格式 - 20250105 by Brian
			OpenFileDialog openDialog = new OpenFileDialog();
			openDialog.Filter = "製程檔 (*.txt;*.tfc)|*.txt;*.tfc|txt files (*.txt)|*.txt|tfc files (*.tfc)|*.tfc";
			openDialog.InitialDirectory = Resource.PROCESS_DIR;
			openDialog.RestoreDirectory = true;
			openDialog.Multiselect = true;  // 啟用多選 - 20250106 by Brian

			if (openDialog.ShowDialog() == true)
			{
				string[] selectedFiles = openDialog.FileNames;

				if (selectedFiles.Length == 1)
				{
					// 單檔模式：保持原有行為 - 20250105 by Brian
					string selectedFile = selectedFiles[0];
					string fileExtension = System.IO.Path.GetExtension(selectedFile);

					if (fileExtension.Equals(".tfc", StringComparison.OrdinalIgnoreCase))
					{
						string processedFilePath = FileConvertManager.OpenAndConvertProcessFile(selectedFile);

						if (!string.IsNullOrEmpty(processedFilePath))
						{
							DataFileName = processedFilePath;
							LoadDataFile();
						}
					}
					else
					{
						DataFileName = selectedFile;
						LoadDataFile();
					}
				}
				else
				{
					// 批量模式：只轉換 .tfc 檔案 - 20250106 by Brian
					var tfcFiles = selectedFiles
						.Where(f => System.IO.Path.GetExtension(f).Equals(".tfc", StringComparison.OrdinalIgnoreCase))
						.ToArray();

					if (tfcFiles.Length > 0)
					{
						var result = FileConvertManager.OpenAndConvertProcessFile(tfcFiles);

						if (result.HasSuccess)
						{
							DataFileName = result.FirstSuccessFile;
							LoadDataFile();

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
					else
					{
						// 只選擇了 .txt 檔案，載入第一個 - 20250106 by Brian
						var txtFile = selectedFiles.FirstOrDefault(f => f.EndsWith(".txt"));
						if (txtFile != null)
						{
							DataFileName = txtFile;
							LoadDataFile();
						}
					}
				}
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
            saveDialog.InitialDirectory = Resource.PROCESS_DIR;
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

            ToggleButtonState();
        }

        private void UpdateParameters()
        {
            if (MainWin != null && MainWin.Process != null && MainWin.Process.ProcessFile == DataFileName)
            {
                MainWin.Process.IsProcessDataChanged = true;
            }
            else
            {
                return;
            }

            if (MainWin != null && MainWin.Process != null)
            {
                if (MainWin.Process.Xtal.IsXtalOpen && MainWin.Process.ProcessCurrentAction == ProcessAction.InDeposit)
                {
                    //MainWin.Process.Material = DataList[MainWin.Process.iLastLayer - 1].material;
                    MainWin.Process.dFinalThickness = DataList[MainWin.Process.iLastLayer - 1].FinalThickness;
                    MainWin.Process.dTooling = DataList[MainWin.Process.iLastLayer - 1].Tooling;
                    //MainWin.Process.LayerMethod = DataList[MainWin.Process.iLastLayer - 1].layerMethod;
                    MainWin.Process.dThicknessTolerance = DataList[MainWin.Process.iLastLayer - 1].ThicknessTolerance;
                    //MainWin.Process.iMonitorPosition = DataList[MainWin.Process.iLastLayer - 1].monitorPosition;
                    //MainWin.Process.iCruciblePosition = DataList[MainWin.Process.iLastLayer - 1].cruciblePosition;
                    //MainWin.Process.iEGunNo = DataList[MainWin.Process.iLastLayer - 1].egunNo;
                    //MainWin.Process.iO2Method = DataList[MainWin.Process.iLastLayer - 1].o2Method;
                    //MainWin.Process.dVacuumSet = DataList[MainWin.Process.iLastLayer - 1].vacuumSet;
                    //MainWin.Process.dVacuumWait = DataList[MainWin.Process.iLastLayer - 1].vacuumWait;
                    //MainWin.Process.iMaxDepositTime = DataList[MainWin.Process.iLastLayer - 1].maxDepositTime;
                    //MainWin.Process.iIonSrcNo = DataList[MainWin.Process.iLastLayer - 1].ionsrcNo;

                    double[] parameters = new double[5];
                    parameters[0] = MainWin.Process.dRate;
                    parameters[1] = MainWin.Process.dDensity;
                    parameters[2] = MainWin.Process.dZFactor;
                    parameters[3] = MainWin.Process.dTooling * 100;
                    if (MainWin.Process.LayerMethod == "XTL" || MainWin.Process.LayerMethod == "TIME")
                    {
                        MainWin.Process.dFinalThickness *= (MainWin.Process.dTooling * MainWin.Process.dTotalRatio);
                    }
                    else if (MainWin.Process.LayerMethod == "S1BOAT" || MainWin.Process.LayerMethod == "S2BOAT" || MainWin.Process.LayerMethod == "S3BOAT" || MainWin.Process.LayerMethod == "S4BOAT")
                    {
                        MainWin.Process.dFinalThickness *= (MainWin.Process.dTooling);
                    }
                    parameters[4] = MainWin.Process.dFinalThickness - MainWin.Process.dThicknessTolerance;
                    MainWin.Process.Xtal.SetupXtal(1, parameters);
                }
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
            MainWindow.WindowMap.Remove("process_editor");
        }

        private void btnImport_Click(object sender, RoutedEventArgs e)
        {
            ProcessImport import = new ProcessImport(this);
            import.Owner = Window.GetWindow(this);
            import.ShowDialog();
        }

		private void btnConvertFormat_Process_Click(object sender, RoutedEventArgs e)
		{
			OpenFileDialog openDialog = new OpenFileDialog();
			openDialog.Filter = "tfc files (*.tfc)|*.tfc";
			openDialog.InitialDirectory = Resource.PROCESS_DIR;
			openDialog.RestoreDirectory = true;
			openDialog.Multiselect = true;

			if (openDialog.ShowDialog() == true)
			{
				string[] selectedFiles = openDialog.FileNames;

				if (selectedFiles.Length == 1)
				{
					string convertedFile = FileConvertManager.OpenAndConvertProcessFile(selectedFiles[0]);

					if (!string.IsNullOrEmpty(convertedFile))
					{
						DataFileName = convertedFile;
						LoadDataFile();
						ToggleButtonState();
						RefreshCurrentPage();
						MessageBox.Show("轉換成功", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
					}
				}
				else
				{
					var result = FileConvertManager.OpenAndConvertProcessFile(selectedFiles);

					if (result.HasSuccess)
					{
						DataFileName = result.FirstSuccessFile;
						LoadDataFile();
						ToggleButtonState();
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

		private void btnTooling_Click(object sender, RoutedEventArgs e)
        {
            ProcessTooling tooling = new ProcessTooling(this);
            tooling.Owner = Window.GetWindow(this);
            tooling.ShowDialog();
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

        #region Material to EGunNo Mapping

        /// <summary>
        /// Material ComboBox 選擇改變時自動更新 EGunNo（停用：融藥組別不再自動偵測調整）
        /// </summary>
        //private void ComboBoxMaterialSelectedIndexChanged(object sender, RoutedEventArgs e)
        //{
        //    if (CurrentAction != EditorAction.Finished)
        //        return;
        //
        //    var comboBox = sender as ComboBox;
        //    if (comboBox != null && comboBox.SelectedValue != null)
        //    {
        //        var selectedMaterial = comboBox.SelectedValue.ToString();
        //        var dataGridRow = FindVisualParent<DataGridRow>(comboBox);
        //
        //        if (dataGridRow != null)
        //        {
        //            var dataItem = dataGridRow.Item as DataObject;
        //            if (dataItem != null)
        //            {
        //                int egunGroup = GetEGunGroupByMaterial(selectedMaterial);
        //                dataItem.EGunNo = egunGroup;
        //
        //                VCUtils.Log($"ProcessEditor -> Material '{selectedMaterial}' mapped to EGun Group {egunGroup} (from EGun.txt)", DeviceType.AutoCoater);
        //            }
        //        }
        //    }
        //}

        /// <summary>
        /// 根據材料名稱從 EGun.txt 檔案中找到對應的融藥組別（項次）
        /// </summary>
        private int GetEGunGroupByMaterial(string materialName)
        {
            if (string.IsNullOrWhiteSpace(materialName))
                return 0;

            FileStream fs = null;
            StreamReader sr = null;

            try
            {
                string egunFilePath = "D:\\LP\\config\\EGun.txt";
                if (!File.Exists(egunFilePath))
                {
                    VCUtils.Log($"ProcessEditor -> GetEGunGroupByMaterial: EGun.txt not found at {egunFilePath}", DeviceType.AutoCoater);
                    return 0;
                }

                fs = new FileStream(egunFilePath, FileMode.Open);
                sr = new StreamReader(fs);
                string line;

                while ((line = sr.ReadLine()) != null)
                {
                    // 只處理 EGun 開頭的資料行
                    if (line.StartsWith("EGun"))
                    {
                        // 以 '=' 分割取得資料部分
                        string[] parts = line.Split(CONFIG_DELIMITER.ToCharArray());
                        if (parts.Length >= 2)
                        {
                            // 以空格分割各欄位
                            string[] tokens = parts[1].Split(DATA_DELIMITER.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            if (tokens.Length >= 2)
                            {
                                // tokens[0] = 項次, tokens[1] = 材料名稱
                                string itemNo = tokens[0];
                                string name = tokens[1];

                                // 不區分大小寫的完全比對
                                if (string.Equals(name, materialName, StringComparison.OrdinalIgnoreCase))
                                {
                                    if (int.TryParse(itemNo, out int egunNo))
                                    {
                                        return egunNo; // 回傳項次
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log($"ProcessEditor -> GetEGunGroupByMaterial({materialName}): {ex}", DeviceType.AutoCoater);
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

            return 0; // 找不到匹配項目時回傳 0
        }

        /// <summary>
        /// 自動套用材料到 EGunNo 的映射（在檔案載入或插入新列時呼叫）
        /// </summary>
        private void ApplyAutoEGunMapping()
        {
            if (DataList == null || DataList.Count == 0)
                return;

            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                for (int i = 0; i < DataList.Count; i++)
                {
                    var layer = DataList[i];
                    if (!string.IsNullOrWhiteSpace(layer.Material))
                    {
                        var row = ContentLayout.ItemContainerGenerator.ContainerFromIndex(i) as DataGridRow;
                        if (row != null)
                        {
                            var comboBox = FindVisualChild<ComboBox>(row);
                            if (comboBox != null && comboBox.Name == "MaterialComboBox")
                            {
                                string originalMaterial = layer.Material;
                                comboBox.SelectedValue = originalMaterial;

                                var args = new RoutedEventArgs(ComboBox.SelectionChangedEvent);
                                ComboBoxSelectedIndexChanged(comboBox, args);
                            }
                        }
                    }
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        /// <summary>
        /// 在視覺樹中向上尋找指定型別的父元素
        /// </summary>
        private T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = VisualTreeHelper.GetParent(child);
            if (parentObject == null)
                return null;

            T parent = parentObject as T;
            if (parent != null)
                return parent;
            else
                return FindVisualParent<T>(parentObject);
        }

        /// <summary>
        /// 在視覺樹中向下尋找指定型別的子元素
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child != null && child is T)
                    return (T)child;
                else
                {
                    T childOfChild = FindVisualChild<T>(child);
                    if (childOfChild != null)
                        return childOfChild;
                }
            }
            return null;
        }

        #endregion


	}
}
