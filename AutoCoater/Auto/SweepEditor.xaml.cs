using CoaterLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Globalization;

namespace Auto
{
	// Float 轉 F1 格式的轉換器（避免 StringFormat 在 FrameworkElementFactory 中的 CLR 錯誤）
	public class FloatToF1Converter : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			try
			{
				if (value is float floatValue)
				{
					return floatValue.ToString("F1", CultureInfo.InvariantCulture);
				}
				if (value is double doubleValue)
				{
					return doubleValue.ToString("F1", CultureInfo.InvariantCulture);
				}
				if (value is int intValue)
				{
					return intValue.ToString();
				}
				return value?.ToString() ?? string.Empty;
			}
			catch
			{
				return value?.ToString() ?? string.Empty;
			}
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(value?.ToString()))
				{
					return 0f;
				}

				string strValue = value.ToString().Trim();

				if (targetType == typeof(float))
				{
					if (float.TryParse(strValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
					{
						return result;
					}
					throw new FormatException("無法轉換為數值");
				}

				if (targetType == typeof(int))
				{
					if (int.TryParse(strValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intResult))
					{
						return intResult;
					}
					throw new FormatException("無法轉換為整數");
				}

				return value;
			}
			catch (Exception ex)
			{
				throw new FormatException("輸入格式錯誤: " + ex.Message);
			}
		}
	}

	// 調整參數列舉
	public enum AdjustParam
	{
		XP,
		YP,
		XS,
		YS,
		R
	}

	/// <summary>
	/// SweepEditor.xaml 的互動邏輯
	/// </summary>
	public partial class SweepEditor : Window
	{
		private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "Sweep.txt";
		private static readonly string CONFIG_DELIMITER = "=";
		private static readonly string DATA_DELIMITER = " ";

		private List<string> ParamNames;
		internal string[] MATERIAL_NAMES;
		private readonly string[] COLUMN_NAMES;
		private EditorAction CurrentAction;
		private string DataFileName;
		private bool InAction;
		internal ObservableCollection<DataObject> DataList;
		private DataObject CopyObject;

		public class DataObject
		{
			public static ObservableCollection<string> MaterialNames { get; set; }

			public DataObject()
			{
			}

			public DataObject(DataObject obj)
			{
				if (obj != null)
				{
					this.Name = obj.Name;
					this.XP = obj.XP;
					this.YP = obj.YP;
					this.XS = obj.XS;
					this.YS = obj.YS;
					this.R = obj.R;
					this.T = obj.T;
					this.N = obj.N;
				}
			}

			public string Name { get; set; }
			//public string Module { get; set; }
			public float XP { get; set; }
			public float YP { get; set; }
			public float XS { get; set; }
			public float YS { get; set; }
			public float R { get; set; }
			public float T { get; set; }
			public int N { get; set; }
		}
		private MainWindow MainWin;

		// 掃描預覽相關成員
		private Ellipse SweepEllipse;
		private int CurrentSweepPoint = 0;
		private bool IsPreviewRunning = false;
		private List<Ellipse> SweepTrailPoints = new List<Ellipse>();
		private DateTime LastUpdateTime;
		private double AccumulatedTime = 0;
		
		// 新增成員：透明度控制
		private double currentSweepOpacity = 0.7;

		// 當前調整參數（預設從 XP 開始）
		private AdjustParam currentAdjustParam = AdjustParam.XP;

		// 彈出視窗相關成員
		private Popup parameterPopup;
		private TextBlock popupTextBlock;
		private DispatcherTimer popupFadeTimer;

		public SweepEditor(MainWindow win = null)
		{
			InitializeComponent();

			this.MainWin = win;
			DataList = new ObservableCollection<DataObject>();

			InitText();
			ReadMaterials();

			COLUMN_NAMES = new string[] {
				 this.FindResource("label_sweep_material").ToString(),
				 this.FindResource("label_sweep_xp").ToString(),
				 this.FindResource("label_sweep_xs").ToString(),
				 this.FindResource("label_sweep_yp").ToString(),
				 this.FindResource("label_sweep_ys").ToString(),
				 this.FindResource("label_sweep_r").ToString(),
				 this.FindResource("label_sweep_t").ToString(),
				 this.FindResource("label_sweep_n").ToString()
			};
			DataFileName = CONFIG_FILE;

			LoadDataFile();

			InitContent();

			CurrentAction = EditorAction.Finished;

			InAction = false;
			ToggleButtonState();

			// 初始化彈出視窗
			InitializePopup();
			RefreshCurrentPage();

			// 20251022 自動調整視窗大小 by Brian
			this.Loaded += (s, e) => {
				AutoResizeWindow();
				// 確保在窗口加載完成後初始化邊界顯示
				if (DataList.Count > 0)
				{
					UpdateSweepBoundaries(DataList[0]);
				}
			};
			
			// 初始化掃描預覽
			InitSweepPreview();
			InitSweepSelection();
			
			// 初始化新功能
			InitializeNewFeatures();
		}


		private void InitSweepPreview()
		{
			// 使用 CompositionTarget.Rendering 替代 DispatcherTimer (60fps)
			CompositionTarget.Rendering += OnSweepRendering;

			// 初始化掃描橢圓
			SweepEllipse = new Ellipse();
			SweepEllipse.Stroke = Brushes.Red;
			SweepEllipse.Fill = Brushes.Yellow;
			SweepEllipse.StrokeThickness = 1;

			// 添加光暈效果
			SweepEllipse.Effect = new System.Windows.Media.Effects.DropShadowEffect
			{
				Color = Colors.Orange,
				BlurRadius = 15,
				ShadowDepth = 0,
				Opacity = 0.7
			};
		}

		private void InitSweepSelection()
		{
			// 初始化掃描選擇下拉選單
			cbbSweepSelection.Items.Clear();
			for (int i = 0; i < DataList.Count; i++)
			{
				string displayName = $"{i + 1}: {DataList[i].Name}";
				cbbSweepSelection.Items.Add(displayName);
			}
			
			// 如果有數據，默認選擇第一個
			if (cbbSweepSelection.Items.Count > 0)
			{
				cbbSweepSelection.SelectedIndex = 0;
				// 初始化參數顯示
				UpdateParameterDisplay(DataList[0]);
			}
			
			// 初始化邊界顯示
			if (DataList.Count > 0)
			{
				UpdateSweepBoundaries(DataList[0]);
			}
			
			// 訂閱選擇變更事件
			cbbSweepSelection.SelectionChanged += CbbSweepSelection_SelectionChanged;
		}

		private void CbbSweepSelection_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (cbbSweepSelection.SelectedIndex >= 0 && cbbSweepSelection.SelectedIndex < DataList.Count)
			{
				ContentLayout.SelectedIndex = cbbSweepSelection.SelectedIndex;
				DataObject sweep = DataList[cbbSweepSelection.SelectedIndex];
				
				// 更新參數顯示
				UpdateParameterDisplay(sweep);
				
				// 立即顯示掃描橢圓（即使未開始預覽）
				UpdateSweepEllipse(sweep);
				
				// 如果正在預覽，重置動畫
				if (IsPreviewRunning)
				{
					CurrentSweepPoint = 0;
					AccumulatedTime = 0;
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

		// 額外空間:行號欄(50) + 捲軸(20) + 邊距(40) + 預覽圖區域額外空間(190)
		double windowWidth = totalColumnsWidth + 300;

		// 限制最小和最大寬度
		windowWidth = Math.Max(windowWidth, this.MinWidth);
		windowWidth = Math.Min(windowWidth, SystemParameters.WorkArea.Width * 0.95);

		this.Width = windowWidth;

		// 設定高度為螢幕工作區的85%(避免超出螢幕)
		double maxHeight = SystemParameters.WorkArea.Height * 0.85;
		this.MaxHeight = maxHeight;

		// 計算所需高度：DataGrid高度 + 預覽圖區域高度 + 邊距
		double requiredHeight = ContentLayout.ActualHeight + 600 + 20; // 600是調整後預覽圖區域高度，20是底部邊距
		
		// 如果目前高度超過最大值,調整為最大值
		if (requiredHeight > maxHeight)
		{
			this.Height = maxHeight;
		}
		else
		{
			this.Height = requiredHeight;
		}
	}

		private void InitText()
		{
			this.Title = this.FindResource("title_sweep_editor").ToString();

			lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString();
			lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString();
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
				VCUtils.Log("SweepEditor -> ReadMaterials(): " + ex.ToString(), DeviceType.AutoCoater);
				// If file doesn't exist, create default list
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

		private void InitContent()
		{
			
			DataObject.MaterialNames = new ObservableCollection<string>(MATERIAL_NAMES);

			AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Name"), 105);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[1], new Binding("XP"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[2], new Binding("XS"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[3], new Binding("YP"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[4], new Binding("YS"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[5], new Binding("R"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[6], new Binding("T"), 55);
			AddTextBoxColumn(ContentLayout, COLUMN_NAMES[7], new Binding("N"), 55);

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
		private void AddTextBoxColumn(DataGrid grid, string header, Binding binding, double width)
		{
			var column = new DataGridTemplateColumn();
			var template = new DataTemplate();
			var factory = new FrameworkElementFactory(typeof(TextBox));

			binding.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
			binding.Mode = BindingMode.TwoWay;
			binding.NotifyOnValidationError = true;
			binding.ValidatesOnExceptions = true;  // 啟用異常驗證
			binding.ValidatesOnDataErrors = true;  // 啟用資料錯誤驗證
			// 注意：不使用 StringFormat，因為在 FrameworkElementFactory 中可能導致 CLR 錯誤
			// 改用 IValueConverter 來格式化數值
			binding.Converter = new FloatToF1Converter();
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

		private void ComboBoxSelectedIndexChanged(object sender, SelectionChangedEventArgs e)
		{
			if (InAction)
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

			// 取得編輯的 TextBox
			TextBox textBox = sender as TextBox;
			if (textBox == null)
				return;

			// 取得當前編輯的資料物件
			DataObject dataObject = textBox.DataContext as DataObject;
			if (dataObject == null)
				return;

			// 即時驗證範圍並更新預覽（文字變更時立即更新，不需等待失去焦點）
			try
			{
				// 解析輸入值並檢查範圍限制
				if (float.TryParse(textBox.Text, out float inputValue))
				{
					bool valueChanged = false;
					float correctedValue = inputValue;

					// 根據綁定路徑確定是哪個參數
					BindingExpression binding = textBox.GetBindingExpression(TextBox.TextProperty);
					if (binding != null && binding.ParentBinding != null)
					{
						string bindingPath = binding.ParentBinding.Path.Path;
						
						switch (bindingPath)
						{
							case "XP":
							case "YP":
								// XP/YP 限制範圍：-10.0 到 +10.0
								if (inputValue > 10.0f)
								{
									correctedValue = 10.0f;
									valueChanged = true;
								}
								else if (inputValue < -10.0f)
								{
									correctedValue = -10.0f;
									valueChanged = true;
								}
								break;
								
							case "XS":
							case "YS":
								// XS/YS 限制範圍：0.0 到 +10.0
								if (inputValue > 10.0f)
								{
									correctedValue = 10.0f;
									valueChanged = true;
								}
								else if (inputValue < 0.0f)
								{
									correctedValue = 0.0f;
									valueChanged = true;
								}
								break;

							case "R":
								// R 限制範圍：0.0 到 +10.0（與滾輪調整一致）
								if (inputValue > 10.0f)
								{
									correctedValue = 10.0f;
									valueChanged = true;
								}
								else if (inputValue < 0.0f)
								{
									correctedValue = 0.0f;
									valueChanged = true;
								}
								break;

							case "T":
								// T 限制範圍：1.0 到 999.9（DepositProcess 限制 fT >= 1，用作除數）
								if (inputValue > 999.9f)
								{
									correctedValue = 999.9f;
									valueChanged = true;
								}
								else if (inputValue < 1.0f)
								{
									correctedValue = 1.0f;
									valueChanged = true;
								}
								break;

							case "N":
								// N 限制範圍：1 到 9999（DepositProcess 限制 iN >= 1，用作除數）
								int intValue = (int)Math.Round(inputValue);
								if (intValue > 9999)
								{
									intValue = 9999;
									valueChanged = true;
								}
								else if (intValue < 1)
								{
									intValue = 1;
									valueChanged = true;
								}
								correctedValue = intValue;
								break;
						}
					}

					// 如果值被修正，更新 TextBox 顯示
					if (valueChanged)
					{
						// 移除臨時事件處理器以避免遞迴調用
						textBox.TextChanged -= TextBoxTextChanged;
						
						// 更新 TextBox 顯示值
						textBox.Text = correctedValue.ToString("F1");
						
						// 重新添加事件處理器
						textBox.TextChanged += TextBoxTextChanged;
						
						// 更新資料物件屬性
						switch (binding.ParentBinding.Path.Path)
						{
							case "XP":
								dataObject.XP = correctedValue;
								break;
							case "YP":
								dataObject.YP = correctedValue;
								break;
							case "XS":
								dataObject.XS = correctedValue;
								break;
							case "YS":
								dataObject.YS = correctedValue;
								break;
							case "R":
								dataObject.R = correctedValue;
								break;
							case "T":
								dataObject.T = correctedValue;
								break;
							case "N":
								dataObject.N = (int)correctedValue;
								break;
						}
					}
				}

				// 強制更新綁定源
				BindingExpression bindingExpr = textBox.GetBindingExpression(TextBox.TextProperty);
				if (bindingExpr != null)
				{
					bindingExpr.UpdateSource();
				}

				// 僅當編輯的是當前選中的掃描項目時，更新預覽顯示
				if (cbbSweepSelection.SelectedIndex >= 0
					&& cbbSweepSelection.SelectedIndex < DataList.Count
					&& DataList[cbbSweepSelection.SelectedIndex] == dataObject)
				{
					UpdateParameterDisplay(dataObject);
					UpdateSweepEllipse(dataObject);
					UpdateSweepBoundaries(dataObject);
				}
			}
			catch (FormatException)
			{
				// 忽略格式錯誤（使用者可能正在輸入）
			}
			catch (OverflowException)
			{
				// 數值超出範圍，顯示警告
				MessageBox.Show("數值超出有效範圍，請輸入合理的數值", "輸入錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
			catch (Exception ex)
			{
				// 捕獲其他所有異常，防止程式崩潰
				MessageBox.Show("數值設定錯誤: " + ex.Message, "輸入錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
		private void TextBoxTextError(object sender, ValidationErrorEventArgs e)
		{
			if (e.Action == ValidationErrorEventAction.Added)
			{
				// 捕獲驗證錯誤並顯示友善訊息
				string errorMessage = App.Current.TryFindResource("info_data_format_error")?.ToString() ?? "資料格式錯誤，請輸入有效的數值";

				// 如果有具體錯誤訊息，附加顯示
				if (e.Error?.ErrorContent != null)
				{
					string detailMessage = e.Error.ErrorContent.ToString();
					if (!string.IsNullOrEmpty(detailMessage))
					{
						errorMessage += "\n詳細訊息: " + detailMessage;
					}
				}

				MessageBox.Show(errorMessage, "輸入錯誤", MessageBoxButton.OK, MessageBoxImage.Warning);

				// 標記事件已處理，防止異常繼續傳播
				e.Handled = true;
			}
		}


		private void ToggleButtonState()
		{
			if (DataFileName == null)
			{
				btnSaveFile.IsEnabled = false;
			}
			else if (DataFileName == string.Empty)
			{
				btnSaveFile.IsEnabled = false;
			}
			else
			{
				btnSaveFile.IsEnabled = true;
			}
		}
		private void RefreshCurrentPage()
		{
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
					if (line.StartsWith("Sweep"))
					{
						ReadData(line.Split(CONFIG_DELIMITER.ToCharArray())[1]);
					}
					else
					{

					}
				}
				FileInfo file = new FileInfo(DataFileName);
				lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
				lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
				
				// 更新掃描選擇下拉選單
				UpdateSweepSelection();
			}
			catch (Exception ex)
			{
				VCUtils.Log("SweepEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
			string[] tokens = data.Split(DATA_DELIMITER.ToCharArray());
			DataObject sweep = new DataObject();
			int iValue;
			float fValue;

			sweep.Name = tokens[1];
			if (float.TryParse(tokens[2], out fValue))
			{
				sweep.XP = fValue;
			}
			if (float.TryParse(tokens[3], out fValue))
			{
				sweep.XS = fValue;
			}
			if (float.TryParse(tokens[4], out fValue))
			{
				sweep.YP = fValue;
			}
			if (float.TryParse(tokens[5], out fValue))
			{
				sweep.YS = fValue;
			}
			if (float.TryParse(tokens[6], out fValue))
			{
				sweep.R = fValue;
			}
			if (float.TryParse(tokens[7], out fValue))
			{
				sweep.T = fValue;
			}
			if (int.TryParse(tokens[8], out iValue))
			{
				sweep.N = iValue;
			}
			int index = 0;
			if (int.TryParse(tokens[0], out index) && index > 0)
			{
				DataList.Insert(index - 1, sweep);
			}
		}
		private string CheckData()
		{
			StringBuilder message = new StringBuilder();

			for (int i = 0; i < DataList.Count; i++)
			{
				DataObject sweep = DataList[i];
				int rowNum = i + 1;

				if (string.IsNullOrWhiteSpace(sweep.Name))
					message.AppendLine("Sweep " + rowNum + ": Material name is empty.");

				if (sweep.XP < -10.0f || sweep.XP > 10.0f)
					message.AppendLine("Sweep " + rowNum + ": XP (" + sweep.XP.ToString("F1") + ") out of range [-10.0, +10.0].");

				if (sweep.YP < -10.0f || sweep.YP > 10.0f)
					message.AppendLine("Sweep " + rowNum + ": YP (" + sweep.YP.ToString("F1") + ") out of range [-10.0, +10.0].");

				if (sweep.XS < 0.0f || sweep.XS > 10.0f)
					message.AppendLine("Sweep " + rowNum + ": XS (" + sweep.XS.ToString("F1") + ") out of range [0.0, +10.0].");

				if (sweep.YS < 0.0f || sweep.YS > 10.0f)
					message.AppendLine("Sweep " + rowNum + ": YS (" + sweep.YS.ToString("F1") + ") out of range [0.0, +10.0].");

				if (sweep.R < 0.0f || sweep.R > 10.0f)
					message.AppendLine("Sweep " + rowNum + ": R (" + sweep.R.ToString("F1") + ") out of range [0.0, +10.0].");

				if (sweep.T < 1.0f || sweep.T > 999.9f)
					message.AppendLine("Sweep " + rowNum + ": T (" + sweep.T.ToString("F1") + ") out of range [1.0, 999.9].");

				if (sweep.N < 1 || sweep.N > 9999)
					message.AppendLine("Sweep " + rowNum + ": N (" + sweep.N + ") out of range [1, 9999].");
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
					sw.WriteLine("TotalSweep=" + DataList.Count);
					StringBuilder header = new StringBuilder("#");
					for (int i = 0; i < COLUMN_NAMES.Length; i++)
					{
						header.Append(" " + COLUMN_NAMES[i].Replace("\r\n", ""));
					}
					sw.WriteLine(header);

					for (int i = 0; i < DataList.Count; i++)
					{
						DataObject sweep = DataList[i];
						StringBuilder line = new StringBuilder("Sweep" + (i + 1) + "=");
						line.Append(i + 1)
							.Append(DATA_DELIMITER + (sweep.Name ?? ""))
							.Append(DATA_DELIMITER + sweep.XP)
							.Append(DATA_DELIMITER + sweep.XS)
							.Append(DATA_DELIMITER + sweep.YP)
							.Append(DATA_DELIMITER + sweep.YS)
							.Append(DATA_DELIMITER + sweep.R)
							.Append(DATA_DELIMITER + sweep.T)
							.Append(DATA_DELIMITER + sweep.N);
						sw.WriteLine(line);
						sw.Flush();
						success = true;
					}
				}
				catch (Exception ex)
				{
					VCUtils.Log("Xtc3Editor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

			private void SaveFile()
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
		private void UpdateParameters()
		{
			// 20250916 恢復IsSweepDataChanged設定，配合智能重新載入機制 by Brian
			if (MainWin != null && MainWin.Process != null)
			{
				MainWin.Process.IsSweepDataChanged = true;
			}
			if (MainWin != null && MainWin.Process != null
				&& MainWin.Process.iSweep >= 1 && MainWin.Process.iSweep <= DataList.Count)
			{
				MainWin.Process.fXP = DataList[MainWin.Process.iSweep - 1].XP;
				MainWin.Process.fYP = DataList[MainWin.Process.iSweep - 1].YP;
				MainWin.Process.fXS = DataList[MainWin.Process.iSweep - 1].XS;
				MainWin.Process.fYS = DataList[MainWin.Process.iSweep - 1].YS;
				MainWin.Process.fR = DataList[MainWin.Process.iSweep - 1].R;
				MainWin.Process.fT = DataList[MainWin.Process.iSweep - 1].T;
				MainWin.Process.iN = DataList[MainWin.Process.iSweep - 1].N;
			}
		}
		private void Insert()
		{
			if (DataFileName == null)
			{
				DataFileName = string.Empty;
			}
			if (DataList.Count >= 60) //20241227 added by chiao
			{
				MessageBox.Show("Max data count: 60", string.Empty, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK);
				return;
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

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;

			if (index == -1)
			{
			}
			else
			{
				ContentLayout.SelectedIndex = index;
			}
		}

		// 更新掃描選擇下拉選單
		private void UpdateSweepSelection()
		{
			if (cbbSweepSelection != null)
			{
				cbbSweepSelection.Items.Clear();
				for (int i = 0; i < DataList.Count; i++)
				{
					string displayName = $"{i + 1}: {DataList[i].Name}";
					cbbSweepSelection.Items.Add(displayName);
				}
				
				// 保持當前選擇
				if (cbbSweepSelection.Items.Count > 0 && ContentLayout.SelectedIndex >= 0)
				{
					cbbSweepSelection.SelectedIndex = ContentLayout.SelectedIndex;
				}
				else if (cbbSweepSelection.Items.Count > 0)
				{
					cbbSweepSelection.SelectedIndex = 0;
				}
				
				// 更新參數顯示
				if (cbbSweepSelection.SelectedIndex >= 0 && cbbSweepSelection.SelectedIndex < DataList.Count)
				{
					UpdateParameterDisplay(DataList[cbbSweepSelection.SelectedIndex]);
				}
			}
		}

		private void Delete()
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

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;
		}

		private void MoveUp()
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

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;

			ContentLayout.SelectedIndex = index - 1;
		}

		private void MoveDown()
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

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;

			ContentLayout.SelectedIndex = index + 1;
		}

		private void Copy()
		{
			int index = ContentLayout.SelectedIndex;
			if (DataList != null && (0 <= index) && (index <= DataList.Count - 1))
			{
				CopyObject = new DataObject(DataList[index]);
			}

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;
		}

		private void Paste()
		{
			int index = ContentLayout.SelectedIndex;
			if (DataList != null && (0 <= index) && (index <= DataList.Count - 1))
			{
				DataList[index] = new DataObject(CopyObject);
			}

			InAction = true;
			ToggleButtonState();
			RefreshCurrentPage();
			UpdateSweepSelection(); // 更新掃描選擇下拉選單
			InAction = false;
		}

		private void ConfirmDataError(string message)
		{
			MessageBox.Show(message, string.Empty, MessageBoxButton.OK, MessageBoxImage.Error);
		}

		private void ConfirmSaveResult(bool success, string message)
		{
			if (success)
			{
				MessageBox.Show(message, string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
			}
			else
			{
				MessageBox.Show(message, string.Empty, MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}


		private void btnSaveFile_Click(object sender, RoutedEventArgs e)
		{
			SaveFile();
		}

		private void btnInsert_Click(object sender, RoutedEventArgs e)
		{
			Insert();
		}

		private void btnDelete_Click(object sender, RoutedEventArgs e)
		{
			Delete();
		}

		private void btnMoveUp_Click(object sender, RoutedEventArgs e)
		{
			MoveUp();
		}

		private void btnMoveDown_Click(object sender, RoutedEventArgs e)
		{
			MoveDown();
		}

		private void btnCopy_Click(object sender, RoutedEventArgs e)
		{
			Copy();
		}

		private void btnPaste_Click(object sender, RoutedEventArgs e)
		{
			Paste();
		}
		private bool ConfirmSaveBeforeExit()
		{
			btnExit.Focus();

			MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_before_exit").ToString(), string.Empty,
				MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
			if (result == MessageBoxResult.Yes)
			{
				if (btnSaveFile.IsEnabled)
				{
					SaveFile();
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
		private void Window_Closed(object sender, EventArgs e)
		{
			if (this != null)
			{
				this.Close();
				MainWindow.WindowMap.Remove("sweep_editor");
			}
		}

		private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
		{
			// 20250908 修改: 使用統一的關閉確認邏輯，儲存所有編輯器並關閉所有視窗 by Brian
			if (DataFileName != null)
			{
				//if (MainWin != null)
				//{
				//	//e.Cancel = MainWin.PromptSaveBeforeCloseAllEditors();
				//}
				//else
				//{
					// 20250908 備用邏輯: 如果 MainWin 為 null，使用原有的個別確認邏輯 by Brian
					e.Cancel = PromptSaveBeforeExit();
				//}
			}
		}

		private bool PromptSaveBeforeExit()
		{
			btnExit.Focus();

			MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_before_exit").ToString(),
				string.Empty, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
			if (result == MessageBoxResult.Yes)
			{
				SaveFile(); // 20250908 修正: 直接調用 SaveFile 方法 by Brian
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

		private void ContentLayout_LoadingRow(object sender, DataGridRowEventArgs e)
		{
			e.Row.Header = (e.Row.GetIndex() + 1).ToString();
		}

		// 掃描預覽渲染方法 - 使用 CompositionTarget.Rendering (60fps)
		private void OnSweepRendering(object sender, EventArgs e)
		{
			if (!IsPreviewRunning || DataList.Count == 0)
				return;

			// 計算幀間隔時間
			DateTime now = DateTime.Now;
			double deltaTime = 0;
			if (LastUpdateTime != DateTime.MinValue)
			{
				deltaTime = (now - LastUpdateTime).TotalSeconds;
			}
			LastUpdateTime = now;

			// 獲取當前選中的掃描參數
			int selectedIndex = cbbSweepSelection.SelectedIndex;
			if (selectedIndex < 0 || selectedIndex >= DataList.Count)
				return;

			DataObject sweep = DataList[selectedIndex];

			// 計算根據 T 參數的更新間隔：每個點的時間 = T / N (秒)
			double pointInterval = sweep.N > 0 ? (sweep.T / sweep.N) : 0.1;

			// 累積時間，只有超過更新間隔才執行邏輯更新
			AccumulatedTime += deltaTime;
			if (AccumulatedTime < pointInterval)
				return; // 未到更新時間，直接返回（保持 60fps 渲染）

			AccumulatedTime -= pointInterval; // 重置累積時間

			// 計算掃描位置 - 完全保持原有邏輯，不插值
			if (sweep.N > 0)
			{
				// 模擬 DepositProcess.cs 第 4180-4184 行的邏輯
				CurrentSweepPoint++;
				if (CurrentSweepPoint > sweep.N)
				{
					CurrentSweepPoint = 0;
				}

				// 使用與 DepositProcess.cs 相同的角度計算方法
				double angle = GetNewAngle(sweep.N, CurrentSweepPoint);

				// 計算新的 XP, YP 位置 - 模擬 DepositProcess.cs 的 GetNewXP, GetNewYP
				double newXP = GetNewXP(sweep.XP, sweep.R, angle);
				double newYP = GetNewYP(sweep.YP, sweep.R, angle);

				// 計算橢圓大小 - 調整以適應放大80%的坩堝邊界
				double ellipseHeight = 198 * (sweep.XS / 10) * 2;
				double ellipseWidth = 198 * (sweep.YS / 10) * 2;

				// 計算橢圓位置 - 調整座標轉換以適應新的坩堝邊界
				double centerX = 220 + (newXP / 10) * 198;
				double centerY = 220 + (newYP / 10) * 198;

				// 確保坐標在畫布範圍內
				centerX = Math.Max(ellipseWidth / 2, Math.Min(440 - ellipseWidth / 2, centerX));
				centerY = Math.Max(ellipseHeight / 2, Math.Min(440 - ellipseHeight / 2, centerY));

				// 更新橢圓屬性
				SweepEllipse.Height = ellipseHeight;
				SweepEllipse.Width = ellipseWidth;
				Canvas.SetTop(SweepEllipse, centerY - ellipseHeight / 2);
				Canvas.SetLeft(SweepEllipse, centerX - ellipseWidth / 2);

				// 確保橢圓在 DrawBox 中
				if (!SweepDrawBox.Children.Contains(SweepEllipse))
				{
					SweepDrawBox.Children.Add(SweepEllipse);
				}

				// 添加掃描軌跡點
				AddSweepTrailPoint(centerX, centerY);

				// 更新參數顯示 - 傳遞即時座標
				UpdateParameterDisplay(sweep, newXP, newYP);
			}
		}
		
		// 模擬 DepositProcess.cs 中的角度計算方法 (第 4166 行)
		private double GetNewAngle(int n, int point)
		{
			return ((2 * Math.PI) / n) * point;
		}
		
		// 模擬 DepositProcess.cs 中的 XP 計算方法 (第 4171 行)
		private double GetNewXP(float xp, float r, double angle)
		{
			return xp + r * (float)Math.Cos(angle);
		}
		
		// 模擬 DepositProcess.cs 中的 YP 計算方法 (第 4176 行)
		private double GetNewYP(float yp, float r, double angle)
		{
			return yp + r * (float)Math.Sin(angle);
		}

		private void AddSweepTrailPoint(double x, double y)
		{
			Ellipse point = new Ellipse();
			point.Width = 4 * 1.8;
			point.Height = 4 * 1.8;
			point.Fill = Brushes.Blue;
			point.Stroke = Brushes.DarkBlue;
			point.StrokeThickness = 1;

			Canvas.SetLeft(point, x - 2);
			Canvas.SetTop(point, y - 2);

			SweepDrawBox.Children.Add(point);
			SweepTrailPoints.Add(point);

			// 限制軌跡點數量
			if (SweepTrailPoints.Count > 30)
			{
				SweepDrawBox.Children.Remove(SweepTrailPoints[0]);
				SweepTrailPoints.RemoveAt(0);
			}

			// 更新所有軌跡點的透明度 - 漸變消失效果
			// 最新的點 = 1.0 (完全不透明)，最舊的點 = 0.3 (半透明)
			for (int i = 0; i < SweepTrailPoints.Count; i++)
			{
				double opacity = 0.3 + 0.7 * (i / (double)SweepTrailPoints.Count);
				SweepTrailPoints[i].Opacity = opacity;
			}
		}

		// 更新參數顯示 - 支援即時座標
		private void UpdateParameterDisplay(DataObject sweep, double? currentXP = null, double? currentYP = null)
		{
			// 如果提供即時座標，顯示即時值；否則顯示原始參數
			txtXP.Text = (currentXP ?? sweep.XP).ToString("F1");
			txtYP.Text = (currentYP ?? sweep.YP).ToString("F1");
			txtXS.Text = sweep.XS.ToString("F1");
			txtYS.Text = sweep.YS.ToString("F1");
			txtR.Text = sweep.R.ToString("F1");
			txtT.Text = sweep.T.ToString("F1");
			txtN.Text = sweep.N.ToString();
			
			// 更新XY軸邊界顯示
			UpdateSweepBoundaries(sweep);
		}
		
		// 更新坩堝邊界顯示 - 固定顯示坩堝的物理邊界（不隨掃描參數變化）
		private void UpdateSweepBoundaries(DataObject sweep)
		{
			// 固定坩堝邊界值（根據 XAML 中坩堝圓形的定義）
			// 坩堝圓形：中心 (220, 220)，半徑 110 像素
			// 實際座標轉換：110 像素 = 10 單位，因此坩堝邊界為 ±10.0
			const double CRUCIBLE_RADIUS = 10.0;

			// 更新四個邊界顯示（固定值，不隨參數變化）
			// 上方顯示 X軸負向邊界
			txtBoundaryTop.Text = string.Format("{0:F1}", -CRUCIBLE_RADIUS);
			// 下方顯示 X軸正向邊界
			txtBoundaryBottom.Text = string.Format("{0:F1}", CRUCIBLE_RADIUS);
			// 左方顯示 Y軸負向邊界
			txtBoundaryLeft.Text = string.Format("{0:F1}", -CRUCIBLE_RADIUS);
			// 右方顯示 Y軸正向邊界
			txtBoundaryRight.Text = string.Format("{0:F1}", CRUCIBLE_RADIUS);
		}

		private void btnStartPreview_Click(object sender, RoutedEventArgs e)
		{
			if (DataList.Count == 0)
			{
				MessageBox.Show("沒有可預覽的掃描數據");
				return;
			}

			// 確保選擇了有效的掃描數據
			if (cbbSweepSelection.SelectedIndex < 0 || cbbSweepSelection.SelectedIndex >= DataList.Count)
			{
				cbbSweepSelection.SelectedIndex = 0;
			}

			// 同步 ContentLayout 的選擇
			ContentLayout.SelectedIndex = cbbSweepSelection.SelectedIndex;

			// 切換暫停/繼續狀態
			if (!IsPreviewRunning)
			{
				// 開始或繼續預覽
				IsPreviewRunning = true;
				LastUpdateTime = DateTime.Now; // 重置時間基準
				btnStartPreview.Content = "暫停";
			}
			else
			{
				// 暫停預覽
				IsPreviewRunning = false;
				btnStartPreview.Content = "繼續";
			}
		}

		private void btnStopPreview_Click(object sender, RoutedEventArgs e)
		{
			// 停止預覽並重置狀態
			IsPreviewRunning = false;
			CurrentSweepPoint = 0;
			AccumulatedTime = 0;
			btnStartPreview.Content = "開始預覽";

			// 移除掃描橢圓
			if (SweepDrawBox.Children.Contains(SweepEllipse))
			{
				SweepDrawBox.Children.Remove(SweepEllipse);
			}

			// 清除軌跡
			btnClearTrail_Click(null, null);
		}

		private void btnClearTrail_Click(object sender, RoutedEventArgs e)
		{
			// 清除所有軌跡點
			foreach (var point in SweepTrailPoints)
			{
				if (SweepDrawBox.Children.Contains(point))
				{
					SweepDrawBox.Children.Remove(point);
				}
			}
			SweepTrailPoints.Clear();
		}
		
		// 新增方法：更新掃描橢圓顯示
		private void UpdateSweepEllipse(DataObject sweep)
		{
			// 計算橢圓大小 - 調整以適應放大80%的坩堝邊界
			double ellipseHeight = 198 * (sweep.XS / 10) * 2;
			double ellipseWidth = 198 * (sweep.YS / 10) * 2;

			// 計算橢圓位置（使用初始位置）- 調整座標轉換
			double centerX = 220 + (sweep.XP / 10) * 198;
			double centerY = 220 + (sweep.YP / 10) * 198;

			// 確保坐標在畫布範圍內
			centerX = Math.Max(ellipseWidth / 2, Math.Min(440 - ellipseWidth / 2, centerX));
			centerY = Math.Max(ellipseHeight / 2, Math.Min(440 - ellipseHeight / 2, centerY));
			
			// 更新橢圓屬性
			SweepEllipse.Height = ellipseHeight;
			SweepEllipse.Width = ellipseWidth;
			Canvas.SetTop(SweepEllipse, centerY - ellipseHeight / 2);
			Canvas.SetLeft(SweepEllipse, centerX - ellipseWidth / 2);
			SweepEllipse.Opacity = currentSweepOpacity;
			
			// 確保橢圓在 DrawBox 中
			if (!SweepDrawBox.Children.Contains(SweepEllipse))
			{
				SweepDrawBox.Children.Add(SweepEllipse);
			}
		}
		
		// 新增方法：透明度滑塊值變更事件
		private void SweepOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			currentSweepOpacity = e.NewValue;
			
			// 確保 sweepOpacityValue 控制項已經初始化
			if (sweepOpacityValue != null)
			{
				sweepOpacityValue.Text = e.NewValue.ToString("F1");
			}
			
			if (SweepEllipse != null)
			{
				SweepEllipse.Opacity = currentSweepOpacity;
			}
		}
		
		// 新增方法：鼠標滾輪事件處理
		private void SweepDrawBox_MouseWheel(object sender, MouseWheelEventArgs e)
		{
			if (cbbSweepSelection.SelectedIndex < 0 || cbbSweepSelection.SelectedIndex >= DataList.Count)
				return;

			DataObject currentSweep = DataList[cbbSweepSelection.SelectedIndex];

			// 根據當前調整參數調整對應的值（以 0.1 為間隔）
			float delta = e.Delta > 0 ? 0.1f : -0.1f;

			switch (currentAdjustParam)
			{
				case AdjustParam.XP:
					// 調整 XP（X 軸位置）並應用範圍限制：-10.0 到 +10.0
					currentSweep.XP = currentSweep.XP + delta;
					if (currentSweep.XP > 10.0f)
						currentSweep.XP = 10.0f;
					else if (currentSweep.XP < -10.0f)
						currentSweep.XP = -10.0f;
					break;
				case AdjustParam.YP:
					// 調整 YP（Y 軸位置）並應用範圍限制：-10.0 到 +10.0
					currentSweep.YP = currentSweep.YP + delta;
					if (currentSweep.YP > 10.0f)
						currentSweep.YP = 10.0f;
					else if (currentSweep.YP < -10.0f)
						currentSweep.YP = -10.0f;
					break;
				case AdjustParam.XS:
					// 調整 XS 並應用範圍限制：0.0 到 +10.0
					currentSweep.XS = Math.Max(0.0f, Math.Min(10.0f, currentSweep.XS + delta));
					break;
				case AdjustParam.YS:
					// 調整 YS 並應用範圍限制：0.0 到 +10.0
					currentSweep.YS = Math.Max(0.0f, Math.Min(10.0f, currentSweep.YS + delta));
					break;
				case AdjustParam.R:
					// 調整半徑 R 並應用範圍限制：0.0 到 +10.0
					currentSweep.R = Math.Max(0.0f, Math.Min(10.0f, currentSweep.R + delta));
					break;
			}

			// 更新顯示（包含預覽圖大小同步）
			UpdateParameterDisplay(currentSweep);
			UpdateSweepEllipse(currentSweep);
			UpdateSweepBoundaries(currentSweep);

			// 同步更新 DataGrid（手動刷新）
			ContentLayout.Items.Refresh();
		}
		
		// 新增方法：鼠標移動事件處理
		private void SweepDrawBox_MouseMove(object sender, MouseEventArgs e)
		{
			Point position = e.GetPosition(SweepDrawBox);

			// 轉換為實際座標系統
			// 畫布中心為 (220, 220)，對應實際座標 (0, 0)
			//double actualX = position.X;
			//double actualY = position.Y;

			// 調整座標轉換邏輯以適應放大80%的坩堝邊界
			// 新的圓形半徑為198像素（396/2），對應的座標範圍仍為-10~10
			double actualX = (position.Y - 220) / 198.0 * 10.0;
			double actualY = (position.X - 220) / 198.0 * 10.0;

			mouseCoordinates.Text = $"X: {actualX:F1}, Y: {actualY:F1}";
			mouseCoordinates.Visibility = Visibility.Visible;
		}
		
		// 新增方法：鼠標離開事件處理
		private void SweepDrawBox_MouseLeave(object sender, MouseEventArgs e)
		{
			mouseCoordinates.Visibility = Visibility.Collapsed;
		}

		// 新增方法：鼠標按下事件處理（切換調整參數）
		private void SweepDrawBox_MouseDown(object sender, MouseButtonEventArgs e)
		{
			// 檢測滑鼠中鍵點擊
			if (e.MiddleButton == MouseButtonState.Pressed)
			{
				// 循環切換參數：XP → YP → XS → YS → XP（不含 R）
				switch (currentAdjustParam)
				{
					case AdjustParam.XP:
						currentAdjustParam = AdjustParam.YP;
						break;
					case AdjustParam.YP:
						currentAdjustParam = AdjustParam.XS;
						break;
					case AdjustParam.XS:
						currentAdjustParam = AdjustParam.YS;
						break;
					case AdjustParam.YS:
						currentAdjustParam = AdjustParam.XP;
						break;
					default:
						currentAdjustParam = AdjustParam.XP;
						break;
				}

				// 顯示彈出視窗提示當前調整參數
				Point mousePos = e.GetPosition(SweepDrawBox);
				ShowParameterPopup("調整參數: " + currentAdjustParam.ToString(), mousePos);
			}
		}

		// 新增方法：初始化彈出視窗
		private void InitializePopup()
		{
			// 創建 TextBlock
			popupTextBlock = new TextBlock
			{
				Foreground = Brushes.White,
				FontSize = 14,
				FontWeight = FontWeights.Bold
			};

			// 創建 Border
			Border border = new Border
			{
				Background = new SolidColorBrush(Color.FromArgb(0xDD, 0x00, 0x00, 0x00)),
				CornerRadius = new CornerRadius(5),
				Padding = new Thickness(10, 5, 10, 5),
				Child = popupTextBlock
			};

			// 創建 Popup
			parameterPopup = new Popup
			{
				AllowsTransparency = true,
				Placement = PlacementMode.Relative,
				PlacementTarget = SweepDrawBox,
				IsOpen = false,
				Child = border
			};
		}

		// 新增方法：顯示參數彈出視窗
		private void ShowParameterPopup(string text, Point position)
		{
			// 停止現有計時器
			if (popupFadeTimer != null)
			{
				popupFadeTimer.Stop();
			}

			// 設定彈出視窗內容和位置
			popupTextBlock.Text = text;
			parameterPopup.HorizontalOffset = position.X + 10;
			parameterPopup.VerticalOffset = position.Y + 10;
			parameterPopup.Opacity = 1.0;
			parameterPopup.IsOpen = true;

			// 建立淡出計時器（1.5秒後開始淡出）
			popupFadeTimer = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(1500)
			};
			popupFadeTimer.Tick += (s, e) =>
			{
				popupFadeTimer.Stop();
				// 啟動淡出動畫
				var fadeAnimation = new System.Windows.Media.Animation.DoubleAnimation
				{
					From = 1.0,
					To = 0.0,
					Duration = TimeSpan.FromMilliseconds(500)
				};
				fadeAnimation.Completed += (sender, args) =>
				{
					parameterPopup.IsOpen = false;
				};
				parameterPopup.BeginAnimation(System.Windows.UIElement.OpacityProperty, fadeAnimation);
			};
			popupFadeTimer.Start();
		}

		// 新增方法：初始化新功能
		private void InitializeNewFeatures()
		{
			// 初始化透明度滑塊值
			if (sweepOpacitySlider != null)
			{
				sweepOpacitySlider.Value = currentSweepOpacity;
			}

			// 初始化透明度值顯示
			if (sweepOpacityValue != null)
			{
				sweepOpacityValue.Text = currentSweepOpacity.ToString("F1");
			}
		}
	}
}
