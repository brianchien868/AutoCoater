using CoaterLib;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Auto
{
	/// <summary>
	/// IonSrcEditor.xaml 的互動邏輯
	/// </summary>
	public partial class IonSrcEditor : Window
	{
		private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "IonSrc.txt";
		private static readonly string CONFIG_DELIMITER = "=";
		//private static readonly string COMMENT_DELIMITER = "#";
		private static readonly string DATA_DELIMITER = " ";

		internal string DataFileName;
		internal ObservableCollection<DataObject> DataList;
		internal string[] MATERIAL_NAMES;
		private readonly string[] COLUMN_NAMES;
		private EditorAction CurrentAction;

		public class DataObject
		{
			public static ObservableCollection<string> MaterialNames { get; set; }

			public DataObject()
			{
			}

			public string Name { get; set; }
			public double Gas1Flow { get; set; }
			public double Gas2Flow { get; set; }
			public double NeutralizerCurrent { get; set; }
			public double AnodeVoltage { get; set; }
			public double AnodeCurrent { get; set; }
			public int AdjustTime { get; set; }
			public int MasterChannel { get; set; }
			public int OpenIonSrcShutter { get; set; }
			public int CloseIonSrcShutter { get; set; }
			public int BeamOff { get; set; }
			public int PreDepositAdvance { get; set; }
			public int PostDepositDelay { get; set; }
			public double BiasVoltage { get; set; } //20241009 added by chiao
			public double BiasCurrent { get; set; } //20241009 added by chiao
			public double BiasPower { get; set; } //20241119 added by chiao

		}

		private MainWindow MainWin;

		public IonSrcEditor(MainWindow win = null)
		{
			InitializeComponent();

			this.MainWin = win;
			DataList = new ObservableCollection<DataObject>();

			ReadMaterials();

			COLUMN_NAMES = new string[] {
				this.FindResource("label_ionsrc_name").ToString(),
				this.FindResource("label_ionsrc_gas1").ToString(),
				this.FindResource("label_ionsrc_gas2").ToString(),
				this.FindResource("label_ionsrc_neutralizer_current").ToString(),
				this.FindResource("label_ionsrc_anode_voltage").ToString(),
				this.FindResource("label_ionsrc_anode_current").ToString(),
				this.FindResource("label_ionsrc_adjust_time").ToString(),
				this.FindResource("label_ionsrc_master_channel").ToString(),
				this.FindResource("label_ionsrc_open_shutter").ToString(),
				this.FindResource("label_ionsrc_close_shutter").ToString(),
				this.FindResource("label_ionsrc_beam_off").ToString(),
				this.FindResource("label_ionsrc_pre_deposit_advance").ToString(),
				this.FindResource("label_ionsrc_post_deposit_delay").ToString(),
                //this.FindResource("label_bias_voltage").ToString(), //20241009 added by chiao
                //this.FindResource("label_bias_current").ToString(), //20241119 added by chiao
                //this.FindResource("label_bias_power").ToString() //20241119 added by chiao
            };

			DataFileName = CONFIG_FILE;
			LoadDataFile();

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
			AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Name"), 105);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[1], new Binding("Gas1Flow"), 80);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[2], new Binding("Gas2Flow"), 80);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[3], new Binding("NeutralizerCurrent"), 90);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[4], new Binding("AnodeVoltage"), 90);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[5], new Binding("AnodeCurrent"), 90);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[6], new Binding("AdjustTime"), 90);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[7], new Binding("MasterChannel"), 70);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[8], new Binding("OpenIonSrcShutter"), 60);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[9], new Binding("CloseIonSrcShutter"), 60);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[10], new Binding("BeamOff"), 80);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[11], new Binding("PreDepositAdvance"), 90);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[12], new Binding("PostDepositDelay"), 90);
			//AddTextBoxColumn(ContentLayout, COLUMN_NAMES[11], new Binding("BiasVoltage"), 80); //20241009 added by chiao
			//AddTextBoxColumn(ContentLayout, COLUMN_NAMES[12], new Binding("BiasCurrent"), 80);
			//AddTextBoxColumn(ContentLayout, COLUMN_NAMES[13], new Binding("BiasPower"), 80);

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
			btnOpenFile.Visibility = System.Windows.Visibility.Collapsed;
			btnNewFile.Visibility = System.Windows.Visibility.Collapsed;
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
					if (line.StartsWith("IonSrc"))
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
				VCUtils.Log("IonSrcEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
				VCUtils.Log("IonSrcEditor -> ReadMaterials(): " + ex.ToString(), DeviceType.AutoCoater);
				MATERIAL_NAMES = new string[] { "SiO2", "TiO2", "Ta2O5", "Nb2O5", "Al2O3", "HfO2", "ZrO2" };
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

		private void ReadData(string data)
		{
			string[] tokens = data.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (tokens.Length < 2)
			{
				VCUtils.Log("IonSrcEditor -> ReadData(): token count insufficient (" + tokens.Length + ")", DeviceType.AutoCoater);
				return;
			}
			DataObject ionsrc = new DataObject();
			int iValue;
			double dValue;

			// tokens[0] = 項次（序號）
			// 判斷是否有材料名稱欄位
			int d = 1; // 預設無材料名稱，資料從 index 1 開始
			if (tokens.Length > 1 && System.Array.IndexOf<string>(MATERIAL_NAMES, tokens[1]) != -1)
			{
				ionsrc.Name = tokens[1];
				d = 2; // 有材料名稱，資料從 index 2 開始
			}
			else if (tokens.Length > 1 && !double.TryParse(tokens[1], out dValue))
			{
				// tokens[1] 不是數字，視為材料名稱
				ionsrc.Name = tokens[1];
				d = 2;
			}

			if (tokens.Length > d && double.TryParse(tokens[d], out dValue))
				ionsrc.Gas1Flow = dValue;
			if (tokens.Length > d + 1 && double.TryParse(tokens[d + 1], out dValue))
				ionsrc.Gas2Flow = dValue;
			if (tokens.Length > d + 2 && double.TryParse(tokens[d + 2], out dValue))
				ionsrc.NeutralizerCurrent = dValue;
			if (tokens.Length > d + 3 && double.TryParse(tokens[d + 3], out dValue))
				ionsrc.AnodeVoltage = dValue;
			if (tokens.Length > d + 4 && double.TryParse(tokens[d + 4], out dValue))
				ionsrc.AnodeCurrent = dValue;
			if (tokens.Length > d + 5 && int.TryParse(tokens[d + 5], out iValue))
				ionsrc.AdjustTime = iValue;
			if (tokens.Length > d + 6 && int.TryParse(tokens[d + 6], out iValue))
				ionsrc.MasterChannel = iValue;
			if (tokens.Length > d + 7 && int.TryParse(tokens[d + 7], out iValue))
				ionsrc.OpenIonSrcShutter = iValue;
			if (tokens.Length > d + 8 && int.TryParse(tokens[d + 8], out iValue))
				ionsrc.CloseIonSrcShutter = iValue;
			if (tokens.Length > d + 9 && int.TryParse(tokens[d + 9], out iValue))
				ionsrc.BeamOff = iValue;
			if (tokens.Length > d + 10 && int.TryParse(tokens[d + 10], out iValue))
				ionsrc.PreDepositAdvance = iValue;
			if (tokens.Length > d + 11 && int.TryParse(tokens[d + 11], out iValue))
				ionsrc.PostDepositDelay = iValue;
			//if (tokens.Length > d + 12 && double.TryParse(tokens[d + 12], out dValue)) //20241009 added by chiao
			//    ionsrc.BiasVoltage = dValue;
			//if (tokens.Length > d + 13 && double.TryParse(tokens[d + 13], out dValue)) //20241119 added by chiao
			//    ionsrc.BiasCurrent = dValue;
			//if (tokens.Length > d + 14 && double.TryParse(tokens[d + 14], out dValue)) //20241119 added by chiao
			//    ionsrc.BiasPower = dValue;

			int index = 0;
			if (int.TryParse(tokens[0], out index) && index > 0)
			{
				DataList.Insert(index - 1, ionsrc);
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
				sw.WriteLine("TotalIonSrc=" + DataList.Count);
				StringBuilder header = new StringBuilder("#");
				for (int i = 0; i < COLUMN_NAMES.Length; i++)
				{
					header.Append(" " + COLUMN_NAMES[i].Replace("\r\n", ""));
				}
				sw.WriteLine(header);

				for (int i = 0; i < DataList.Count; i++)
				{
					DataObject ionsrc = DataList[i];
					StringBuilder line = new StringBuilder("IonSrc" + (i + 1) + "=");
					line.Append(i + 1)
						.Append(DATA_DELIMITER + (ionsrc.Name ?? ""))
						.Append(DATA_DELIMITER + ionsrc.Gas1Flow)
						.Append(DATA_DELIMITER + ionsrc.Gas2Flow)
						.Append(DATA_DELIMITER + ionsrc.NeutralizerCurrent)
						.Append(DATA_DELIMITER + ionsrc.AnodeVoltage)
						.Append(DATA_DELIMITER + ionsrc.AnodeCurrent)
						.Append(DATA_DELIMITER + ionsrc.AdjustTime)
						.Append(DATA_DELIMITER + ionsrc.MasterChannel)
						.Append(DATA_DELIMITER + ionsrc.OpenIonSrcShutter)
						.Append(DATA_DELIMITER + ionsrc.CloseIonSrcShutter)
						.Append(DATA_DELIMITER + ionsrc.BeamOff)
						.Append(DATA_DELIMITER + ionsrc.PreDepositAdvance)
						.Append(DATA_DELIMITER + ionsrc.PostDepositDelay)
						//.Append(DATA_DELIMITER + ionsrc.BiasVoltage)
						//.Append(DATA_DELIMITER + ionsrc.BiasCurrent)
						//.Append(DATA_DELIMITER + ionsrc.BiasPower)

						;
					sw.WriteLine(line);
					sw.Flush();
					success = true;
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("IonSrcEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
					MessageBox.Show(this.FindResource("label_save_data_success").ToString(), string.Empty,
					MessageBoxButton.OK, MessageBoxImage.Information);
				}
				else
				{
					MessageBox.Show(this.FindResource("label_save_data_fail").ToString(), string.Empty,
					MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
		}

		private void UpdateParameters()
		{
			if (MainWin != null && MainWin.Process != null)
			{
				MainWin.Process.IsIonSrcDataChanged = true;
			}

			if (MainWin != null && MainWin.Process != null
				&& MainWin.Process.iIonSrcNo >= 1 && MainWin.Process.iIonSrcNo <= DataList.Count)
			{
				MainWin.Process.dArFlow = DataList[MainWin.Process.iIonSrcNo - 1].Gas1Flow;
				MainWin.Process.dO2Flow = DataList[MainWin.Process.iIonSrcNo - 1].Gas2Flow;
				MainWin.Process.dNeutralizerCurrent = DataList[MainWin.Process.iIonSrcNo - 1].NeutralizerCurrent;
				MainWin.Process.dAnodeVoltage = DataList[MainWin.Process.iIonSrcNo - 1].AnodeVoltage;
				MainWin.Process.dAnodeCurrent = DataList[MainWin.Process.iIonSrcNo - 1].AnodeCurrent;
				MainWin.Process.iAdjustTime = DataList[MainWin.Process.iIonSrcNo - 1].AdjustTime;
				MainWin.Process.iMasterChannel = DataList[MainWin.Process.iIonSrcNo - 1].MasterChannel;
				MainWin.Process.iOpenIonSrcShutter = DataList[MainWin.Process.iIonSrcNo - 1].OpenIonSrcShutter;
				MainWin.Process.iCloseIonSrcShutter = DataList[MainWin.Process.iIonSrcNo - 1].CloseIonSrcShutter;
				MainWin.Process.iBeamOff = DataList[MainWin.Process.iIonSrcNo - 1].BeamOff;
				MainWin.Process.iIonSrcAdvance = DataList[MainWin.Process.iIonSrcNo - 1].PreDepositAdvance;
				MainWin.Process.iIonSrcDelay = DataList[MainWin.Process.iIonSrcNo - 1].PostDepositDelay;
				//MainWin.Process.dBiasVoltage = DataList[MainWin.Process.iIonSrcNo - 1].BiasVoltage; //20241009 added by chiao
				//MainWin.Process.dBiasCurrent = DataList[MainWin.Process.iIonSrcNo - 1].BiasCurrent; //20241119 added by chiao
				//MainWin.Process.dBiasPower = DataList[MainWin.Process.iIonSrcNo - 1].BiasPower; //20241119 added by chiao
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
			MainWindow.WindowMap.Remove("ionsrc_editor");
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

		private void btnConvertFormat_IonSrc_Click(object sender, RoutedEventArgs e)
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
					string convertedFile = FileConvertManager.ConvertIonSrcDefFile(selectedFiles[0], @"D:\LP\config");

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
					var result = FileConvertManager.ConvertIonSrcDefFile(selectedFiles, @"D:\LP\config");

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
