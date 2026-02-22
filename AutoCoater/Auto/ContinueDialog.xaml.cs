using CoaterLib;
using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Auto
{
	public partial class ContinueDialog : Window, Language
	{
		private MainWindow DepositWindow;
		private LogResult logInfo;

		public ContinueDialog(MainWindow window)
		{
			InitializeComponent();

			this.DepositWindow = window;
			InitText();
		}

		private void InitText()
		{
			// 20251126 added: 使用 log 解析功能自動填入
			string lastLogFile = GetTodayLastLogFile();
			logInfo = ParseLogFile(lastLogFile);

			// 顯示資訊到 TextBox
			tbStartLayer.Text = logInfo.StartLayerNo.ToString();
			tbRemainThickness.Text = logInfo.RemainThickness.ToString("0.000");
			tbdthickness.Text = logInfo.SetThickness.ToString("0.000");
		}

		// 20251126 added: 複製自 DepositRestartDialog - 取得今天最新的log檔案
		private string GetTodayLastLogFile()
		{
			try
			{
				string todayFolder = System.IO.Path.Combine(VCUtils.LOG_DIR,
					DateTime.Now.ToString("yyyyMMdd"));

				if (!Directory.Exists(todayFolder))
					return null;

				var files = Directory.GetFiles(todayFolder, "*.log", SearchOption.TopDirectoryOnly);

				if (files.Length == 0)
					return null;

				string lastFile = files
					.OrderByDescending(f => File.GetLastWriteTime(f))
					.FirstOrDefault();

				return lastFile;
			}
			catch (Exception ex)
			{
				VCUtils.Log("GetTodayLastLogFile() error: " + ex.Message, DeviceType.AutoCoater);
				return null;
			}
		}

		// 20251126 added: 複製自 DepositRestartDialog - 解析log檔案
		private LogResult ParseLogFile(string fileName)
		{
			var result = new LogResult { SetThickness = 0.0, RemainThickness = 0.0, StartLayerNo = 0 };

			if (string.IsNullOrEmpty(fileName) || !File.Exists(fileName))
				return result;

			try
			{
				string[] allLines = File.ReadAllLines(fileName);

				// === STEP 1: 找到最後一個"膜層："行的索引 ===
				int lastLayerIndex = -1;
				for (int i = allLines.Length - 1; i >= 0; i--)
				{
					if (allLines[i].Trim().StartsWith("膜層"))
					{
						lastLayerIndex = i;
						break;
					}
				}

				// === STEP 2: 處理膜層數值 ===
				if (lastLayerIndex != -1)
				{
					string layerLine = allLines[lastLayerIndex].Trim();
					// 膜層：3 → split by "：" or ":"
					string[] tokens = layerLine.Split("：:".ToCharArray(),
						StringSplitOptions.RemoveEmptyEntries);
					if (tokens.Length == 2 && int.TryParse(tokens[1].Trim(), out int layerNo))
					{
						result.StartLayerNo = layerNo;
					}
				}

				// === STEP 3: 檢查從最後一行到最後一個膜層行之間是否有START和END ===
				bool hasStart = false;
				bool hasEnd = false;

				for (int i = allLines.Length - 1; i >= lastLayerIndex; i--)
				{
					string line = allLines[i].Trim();
					if (line == "START")
						hasStart = true;
					if (line == "END")
						hasEnd = true;
				}

				// === STEP 4: 只有同時有START和END才處理膜厚資料 ===
				if (hasStart && hasEnd && lastLayerIndex != -1)
				{
					// 處理最終膜厚
					for (int i = allLines.Length - 1; i >= lastLayerIndex; i--)
					{
						string line = allLines[i].Trim();

						// Search for "(Final Thickness" or "（實際膜厚"
						if (line.StartsWith("(Final Thickness") || line.StartsWith("（實際膜厚"))
						{
							// Format: (Final Thickness／Set Thickness): 0.064 / 0.060
							//         （實際膜厚／設定膜厚）: 0.064 / 0.060
							string[] parts = line.Split(':', '：');
							if (parts.Length == 2)
							{
								string[] values = parts[1].Split('/');
								if (values.Length >= 2)
								{
									string finalThicknessStr = values[0].Trim();
									string setThicknessStr = values[1].Trim();

									if (double.TryParse(setThicknessStr, out double setThickness))
									{
										result.SetThickness = setThickness;
									}
									if (double.TryParse(finalThicknessStr, out double finalThickness))
									{
										// CALCULATION: Remain = Set - Actual
										result.RemainThickness = Math.Max(0, result.SetThickness - finalThickness);
									}
								}
							}
							break;
						}
					}
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("ParseLogFile() error: " + ex.Message, DeviceType.AutoCoater);
			}

			return result;
		}

		private void btnContinue_Click(object sender, RoutedEventArgs e)
		{
			if (VCUtils.IsValidInteger(tbStartLayer.Text, 1, 99))
			{
				DepositWindow.iStartLayer = int.Parse(tbStartLayer.Text);

				// 處理剩餘厚度的不同情境
				if (tbRemainThickness.Text == "0")
				{
					DepositWindow.dRemainThickness = 0;
				}
				else if (tbRemainThickness.Text == string.Empty)
				{
					DepositProcess process = DepositWindow.Process;
					DepositWindow.dRemainThickness = -1;
				}
				else if (VCUtils.IsValidNumber(tbRemainThickness.Text, 0, 999.9))
				{
					double thick = double.Parse(tbRemainThickness.Text);
					if (thick > 0)
					{
						DepositWindow.dRemainThickness = thick;
					}
					else
					{
						lblMessage.Content = this.FindResource("info_thickness_input_error").ToString();
						return;
					}
				}
				else
				{
					lblMessage.Content = this.FindResource("info_thickness_input_error").ToString();
					return;
				}

				this.DialogResult = true;
				this.Close();
			}
			else
			{
				lblMessage.Content = this.FindResource("info_layer_number_input_error").ToString();
			}
		}

		private void btnCancel_Click(object sender, RoutedEventArgs e)
		{
			this.DialogResult = false;
			this.Close();
		}

		private void Window_Closed(object sender, EventArgs e)
		{
			// 20251126 added: 關閉視窗時重設 Alarm flag
			DepositWindow.IsAlarmTriggered = false;
			MainWindow.WindowMap.Remove("continue_dialog");
		}

		public void SetLanguage()
		{
			InitText();
		}

		private void tbStartLayer_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
		{

		}

		private void tbdthickness_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
		{

		}
	}
}
