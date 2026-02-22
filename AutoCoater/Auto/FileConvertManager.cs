using CoaterLib;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Auto
{
	/// <summary>
	/// 批量轉換結果 - 20250106 by Brian
	/// </summary>
	public class BatchConversionResult
	{
		public int TotalFiles { get; set; }
		public int SuccessCount { get; set; }
		public int FailCount { get; set; }
		public string FirstSuccessFile { get; set; }
		public bool HasSuccess => SuccessCount > 0;
	}

	internal class FileConvertManager
	{
		// 空白字元分隔符（用於解析 .tfc 檔案）- 20250105 by Brian
		private static readonly char[] SpaceSeparator = new char[] { ' ' };

		/// <summary>
		/// 將方法代碼轉換為對應的方法名稱 - 20250105 by Brian
		/// </summary>
		/// <param name="code">方法代碼（數字字串）</param>
		/// <returns>轉換後的方法名稱</returns>
		private static string ConvertMethodCode(string code)
		{
			switch (code)
			{
				case "1":
				case "4":
					return "XTL";
				case "2":
					return "TIME";
				case "3":
					return "CLEAN";
				case "9":
					return "SOAK";
				case "21":
				case "24":
					return "S1BOAT";
				case "34":
					return "S2BOAT";
				default:
					//VCUtils.Log($"未知的方法代碼: {code}，使用預設值 CLEAN", DeviceType.AutoCoater);
					return "CLEAN";
			}
		}

		/// <summary>
		/// 確保製程檔資料夾存在，不存在時自動建立 - 20250105 by Brian
		/// </summary>
		/// <param name="directoryPath">資料夾路徑</param>
		/// <returns>資料夾存在或建立成功回傳 true</returns>
		private static bool EnsureProcessDirectory(string directoryPath)
		{
			try
			{
				if (!Directory.Exists(directoryPath))
				{
					Directory.CreateDirectory(directoryPath);
					//VCUtils.Log($"已建立製程檔資料夾: {directoryPath}", DeviceType.AutoCoater);
				}
				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"建立製程檔資料夾時發生錯誤: {ex.Message}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將 .tfc 檔案轉換為 .txt 格式 - 20250105 by Brian
		/// </summary>
		/// <param name="sourceFile">來源 .tfc 檔案完整路徑</param>
		/// <param name="targetFile">目標 .txt 檔案完整路徑</param>
		/// <returns>轉換成功回傳 true</returns>
		private static bool ConvertTfcToTxt(string sourceFile, string targetFile)
		{
			try
			{
				//VCUtils.Log($"開始轉換 .tfc 檔案: {sourceFile}", DeviceType.AutoCoater);
				//VCUtils.Log($"目標檔案: {targetFile}", DeviceType.AutoCoater);

				// 讀取所有行 - 20250105 by Brian
				string[] lines = File.ReadAllLines(sourceFile);

				// 驗證最小行數（至少 7 行全域資訊）- 20250105 by Brian
				if (lines.Length < 7)
				{
					VCUtils.Log($".tfc 檔案格式錯誤：行數不足（需至少 7 行，實際 {lines.Length} 行）", DeviceType.AutoCoater);
					return false;
				}

				// 解析全域資訊（前 7 行，每行取第一個欄位）- 20250105 by Brian
				string[] globalInfo = lines.Take(7)
					.Select(line => line.Trim().Split(SpaceSeparator, StringSplitOptions.RemoveEmptyEntries)[0])
					.ToArray();

				// 生成輸出內容 - 20250105 by Brian
				StringBuilder output = new StringBuilder();
				output.AppendLine("TotalRatio=1.0");
				output.AppendLine($"PumpTime={globalInfo[5]}"); 
				output.AppendLine($"ChamberTemp={globalInfo[6]}");
				output.AppendLine($"TotalLayers={globalInfo[1]}");
				output.AppendLine("# 項次 材料 膜厚 比例 方法 溢鍍量 監控片 坩鍋 融藥組別 通氧方法 真空／流量 等待真空 最大時間 離子源");

				// 處理膜層資料（第 8 行開始，索引 7）- 20250105 by Brian
				int layerCount = 0;
				for (int i = 7; i < lines.Length; i++)
				{
					string line = lines[i].Trim();
					if (string.IsNullOrWhiteSpace(line))
					{
						continue; // 略過空白行
					}

					string[] fields = line.Split(SpaceSeparator, StringSplitOptions.RemoveEmptyEntries);

					// 驗證欄位數量 - 20250105 by Brian (更新: 原始 .tfc 格式為 19 欄位，包含已廢棄的欄位)
					if (fields.Length != 19)
					{
						VCUtils.Log($"第 {i + 1} 行欄位數量錯誤：需 1 欄，實際 {fields.Length} 欄，略過此行", DeviceType.AutoCoater);
						
					}

					layerCount++;

					// 組合輸出行（14 個欄位，跳過 fields[13] 廢棄欄位）- 20250105 by Brian
					output.Append($"Layer{layerCount}=");
					output.Append($"{fields[0]} ");        // 項次
					output.Append($"{fields[1]} ");        // 膜材
					output.Append($"{fields[2]} ");        // 膜厚
					output.Append($"{fields[3]} ");        // 比例
					output.Append($"{ConvertMethodCode(fields[4])} "); // 方法（轉換代碼）
					output.Append($"{fields[5]} ");        // 溢鍍量
					output.Append($"{fields[6]} ");        // 監控片
					output.Append($"{fields[7]} ");        // 坩鍋
					output.Append($"{fields[8]} ");        // 融藥組別
					output.Append($"{fields[9]} ");        // 通氧方法
					output.Append($"{fields[10]} ");       // 真空／流量
					output.Append($"{fields[11]} ");       // 等待真空
					output.Append($"{fields[15]} ");       // 最大時間
					output.AppendLine($"{fields[18]}");    // 離子源
				}

				// 寫入目標檔案 - 20250105 by Brian
				File.WriteAllText(targetFile, output.ToString(), Encoding.UTF8);

				//VCUtils.Log($".tfc 檔案轉換完成，共轉換 {layerCount} 層膜層資料", DeviceType.AutoCoater);
				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"轉換 .tfc 檔案時發生錯誤: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將 EGUN.DEF 檔案轉換為 EGun.txt 格式 - 20250105 by Brian
		/// </summary>
		/// <param name="sourceFile">來源 EGUN.DEF 檔案完整路徑</param>
		/// <param name="targetFile">目標 .txt 檔案完整路徑</param>
		/// <returns>轉換成功回傳 true</returns>
		private static bool ConvertEGunDefToTxt(string sourceFile, string targetFile)
		{
			try
			{
				string[] lines = File.ReadAllLines(sourceFile);

				if (lines.Length < 2)
				{
					return false;
				}

				int totalCount;
				if (!int.TryParse(lines[0].Trim(), out totalCount) || totalCount <= 0)
				{
					return false;
				}

				StringBuilder output = new StringBuilder();
				output.AppendLine($"TotalEGun={totalCount}");
				output.AppendLine("#項次 模材 TR1 TS1 TR2 TS2 TR3 TS3 PW1 PW2 PW3 SW1 SW2 SW3 遮板 修正板 速率 密度 ZFactor");

				int dataCount = 0;
				for (int i = 1; i < lines.Length; i++)
				{
					string line = lines[i].Trim();
					if (string.IsNullOrWhiteSpace(line))
					{
						continue;
					}

					string[] fields = line.Split(SpaceSeparator, StringSplitOptions.RemoveEmptyEntries);

					if (fields.Length != 18)
					{
						continue;
					}

					dataCount++;

					output.Append($"EGun{dataCount}=");
					output.Append($"{dataCount} ");        // 項次 (使用序號)
					output.Append("  ");                   // 材料 (空白，DEF檔無此欄位)
					output.Append($"{fields[1]} ");        // TR1
					output.Append($"{fields[2]} ");        // TS1
					output.Append($"{fields[3]} ");        // TR2
					output.Append($"{fields[4]} ");        // TS2
					output.Append($"{fields[5]} ");        // TR3
					output.Append($"{fields[6]} ");        // TS3
					output.Append($"{fields[7]} ");        // PW1
					output.Append($"{fields[8]} ");        // PW2
					output.Append($"{fields[9]} ");        // PW3
					output.Append($"{fields[10]} ");       // SW1
					output.Append($"{fields[11]} ");       // SW2
					output.Append($"{fields[12]} ");       // SW3
					output.Append($"{fields[13]} ");       // 遮板
					output.Append($"{fields[14]} ");       // 修正板
					output.Append($"{fields[15]} ");       // 速率
					output.Append($"{fields[16]} ");       // 密度
					output.AppendLine($"{fields[17]}");    // ZFactor
				}

				File.WriteAllText(targetFile, output.ToString(), Encoding.UTF8);
				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"轉換 EGUN.DEF 檔案時發生錯誤: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將 ionsource.def 檔案轉換為 IonSrc.txt 格式 - 20250106 by Brian
		/// </summary>
		/// <param name="sourceFile">來源 ionsource.def 檔案完整路徑</param>
		/// <param name="targetFile">目標 .txt 檔案完整路徑</param>
		/// <returns>轉換成功回傳 true</returns>
		private static bool ConvertIonSrcDefToTxt(string sourceFile, string targetFile)
		{
			try
			{
				string[] lines = File.ReadAllLines(sourceFile);

				if (lines.Length < 2)
				{
					return false;
				}

				int totalCount;
				if (!int.TryParse(lines[0].Trim(), out totalCount) || totalCount <= 0)
				{
					return false;
				}

				StringBuilder output = new StringBuilder();
				output.AppendLine($"TotalIonSrc={totalCount}");
				output.AppendLine("#項次 名稱 氣體1_Ar 氣體2_O2 Emi電流 Dis電壓 Dis電流 調整時間 MasterCH 遮板開 遮板關 BeamOff 鍍前提前 鍍後延遲");

				int dataCount = 0;
				for (int i = 1; i < lines.Length; i++)
				{
					string line = lines[i].Trim();
					if (string.IsNullOrWhiteSpace(line))
					{
						continue;
					}

					string[] fields = line.Split(SpaceSeparator, StringSplitOptions.RemoveEmptyEntries);

					if (fields.Length != 14)
					{
						continue;
					}

					dataCount++;

					output.Append($"IonSrc{dataCount}=");
					output.Append($"{fields[0]} ");  // 項次
					output.Append("  ");              // 名稱 (空白，DEF檔無此欄位)
					// 略過 fields[1]
					output.Append($"{fields[2]} ");   // 氣體1_Ar
					output.Append($"{fields[3]} ");   // 氣體2_O2
					output.Append($"{fields[4]} ");   // Emi電流
					output.Append($"{fields[5]} ");   // Dis電壓
					output.Append($"{fields[6]} ");   // Dis電流
					output.Append($"{fields[7]} ");   // 調整時間
					output.Append($"{fields[8]} ");   // MasterCH
					output.Append($"{fields[9]} ");   // 遮板開
					output.Append($"{fields[10]} ");  // 遮板關
					output.Append($"{fields[11]} ");  // BeamOff
					output.Append($"{fields[12]} ");  // 鍍前提前
					output.AppendLine($"{fields[13]}"); // 鍍後延遲
				}

				File.WriteAllText(targetFile, output.ToString(), Encoding.UTF8);
				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"轉換 ionsource.def 檔案時發生錯誤: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將 ionsource.def 檔案轉換為 .txt 格式並儲存到指定資料夾 - 20250106 by Brian
		/// </summary>
		/// <param name="defFilePath">ionsource.def 檔案完整路徑</param>
		/// <param name="outputDirectory">輸出資料夾路徑</param>
		/// <returns>轉換後的 .txt 檔案路徑，失敗時回傳 null</returns>
		public static string ConvertIonSrcDefFile(string defFilePath, string outputDirectory)
		{
			try
			{
				if (!EnsureProcessDirectory(outputDirectory))
				{
					MessageBox.Show(
						$"無法建立輸出資料夾:\n{outputDirectory}",
						"資料夾建立失敗",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				string targetFilePath = Path.Combine(outputDirectory, "IonSrc.txt");

				if (!ConvertIonSrcDefToTxt(defFilePath, targetFilePath))
				{
					MessageBox.Show(
						$"ionsource.def 檔案格式錯誤\n檔案: {defFilePath}",
						"格式錯誤",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				return targetFilePath;
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					$"處理 ionsource.def 檔案時發生錯誤:\n{ex.Message}",
					"錯誤",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
				VCUtils.Log($"處理 ionsource.def 檔案時發生例外: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return null;
			}
		}

		/// <summary>
		/// 批量轉換 ionsource.def 檔案 - 20250106 by Brian
		/// </summary>
		/// <param name="defFilePaths">ionsource.def 檔案路徑陣列</param>
		/// <param name="outputDirectory">輸出資料夾路徑</param>
		/// <returns>批量轉換結果</returns>
		public static BatchConversionResult ConvertIonSrcDefFile(string[] defFilePaths, string outputDirectory)
		{
			var result = new BatchConversionResult
			{
				TotalFiles = defFilePaths.Length
			};

			if (!EnsureProcessDirectory(outputDirectory))
			{
				VCUtils.Log($"無法建立輸出資料夾: {outputDirectory}", DeviceType.AutoCoater);
				result.FailCount = defFilePaths.Length;
				return result;
			}

			foreach (string defFilePath in defFilePaths)
			{
				try
				{
					string fileName = $"IonSrc";
					string targetFilePath = Path.Combine(outputDirectory, fileName + ".txt");

					if (ConvertIonSrcDefToTxt(defFilePath, targetFilePath))
					{
						result.SuccessCount++;

						if (string.IsNullOrEmpty(result.FirstSuccessFile))
						{
							result.FirstSuccessFile = targetFilePath;
						}
					}
					else
					{
						result.FailCount++;
						VCUtils.Log($"轉換失敗: {Path.GetFileName(defFilePath)}", DeviceType.AutoCoater);
					}
				}
				catch (Exception ex)
				{
					result.FailCount++;
					VCUtils.Log($"轉換失敗 {Path.GetFileName(defFilePath)}: {ex.Message}", DeviceType.AutoCoater);
				}
			}

			VCUtils.Log($"IonSrc 批量轉換完成 - 總數: {result.TotalFiles}, 成功: {result.SuccessCount}, 失敗: {result.FailCount}", DeviceType.AutoCoater);
			return result;
		}

		/// <summary>
		/// 將 EGUN.DEF 檔案轉換為 .txt 格式並儲存到指定資料夾 - 20250105 by Brian
		/// </summary>
		/// <param name="defFilePath">EGUN.DEF 檔案完整路徑</param>
		/// <param name="outputDirectory">輸出資料夾路徑</param>
		/// <returns>轉換後的 .txt 檔案路徑，失敗時回傳 null</returns>
		public static string ConvertEGunDefFile(string defFilePath, string outputDirectory)
		{
			try
			{
				if (!EnsureProcessDirectory(outputDirectory))
				{
					MessageBox.Show(
						$"無法建立輸出資料夾:\n{outputDirectory}",
						"資料夾建立失敗",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				string fileName = Path.GetFileNameWithoutExtension(defFilePath);
				string targetFilePath = Path.Combine(outputDirectory, fileName + ".txt");

				if (!ConvertEGunDefToTxt(defFilePath, targetFilePath))
				{
					MessageBox.Show(
						$"EGUN.DEF 檔案格式錯誤\n檔案: {defFilePath}",
						"格式錯誤",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				return targetFilePath;
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					$"處理 EGUN.DEF 檔案時發生錯誤:\n{ex.Message}",
					"錯誤",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
				VCUtils.Log($"處理 EGUN.DEF 檔案時發生例外: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return null;
			}
		}

		/// <summary>
		/// 批量轉換 EGUN.DEF 檔案 - 20250106 by Brian
		/// </summary>
		/// <param name="defFilePaths">EGUN.DEF 檔案路徑陣列</param>
		/// <param name="outputDirectory">輸出資料夾路徑</param>
		/// <returns>批量轉換結果</returns>
		public static BatchConversionResult ConvertEGunDefFile(string[] defFilePaths, string outputDirectory)
		{
			var result = new BatchConversionResult
			{
				TotalFiles = defFilePaths.Length
			};

			if (!EnsureProcessDirectory(outputDirectory))
			{
				VCUtils.Log($"無法建立輸出資料夾: {outputDirectory}", DeviceType.AutoCoater);
				result.FailCount = defFilePaths.Length;
				return result;
			}

			foreach (string defFilePath in defFilePaths)
			{
				try
				{
					string fileName = Path.GetFileNameWithoutExtension(defFilePath);
					string targetFilePath = Path.Combine(outputDirectory, fileName + ".txt");

					if (ConvertEGunDefToTxt(defFilePath, targetFilePath))
					{
						result.SuccessCount++;

						if (string.IsNullOrEmpty(result.FirstSuccessFile))
						{
							result.FirstSuccessFile = targetFilePath;
						}
					}
					else
					{
						result.FailCount++;
						VCUtils.Log($"轉換失敗: {Path.GetFileName(defFilePath)}", DeviceType.AutoCoater);
					}
				}
				catch (Exception ex)
				{
					result.FailCount++;
					VCUtils.Log($"轉換失敗 {Path.GetFileName(defFilePath)}: {ex.Message}", DeviceType.AutoCoater);
				}
			}

			VCUtils.Log($"EGun 批量轉換完成 - 總數: {result.TotalFiles}, 成功: {result.SuccessCount}, 失敗: {result.FailCount}", DeviceType.AutoCoater);
			return result;
		}

		/// <summary>
		/// 將單個材料檔案轉換為 JSON 格式 - 20250106 by Brian
		/// </summary>
		/// <param name="matFilePath">材料檔案完整路徑</param>
		/// <param name="jsonOutputPath">JSON 輸出完整路徑</param>
		/// <returns>轉換成功回傳 true</returns>
		private static bool ConvertMaterialFileToJson(string matFilePath, string jsonOutputPath)
		{
			try
			{
				string[] lines = File.ReadAllLines(matFilePath);

				if (lines.Length < 3)
				{
					VCUtils.Log($"材料檔案格式錯誤：行數不足 - {matFilePath}", DeviceType.AutoCoater);
					return false;
				}

				// 解析 POINTS 數量
				string pointsLine = lines.FirstOrDefault(l => l.StartsWith("POINTS*"));
				if (string.IsNullOrEmpty(pointsLine))
				{
					VCUtils.Log($"材料檔案缺少 POINTS 資訊 - {matFilePath}", DeviceType.AutoCoater);
					return false;
				}

				string[] pointsParts = pointsLine.Split('*');
				if (pointsParts.Length < 2 || !int.TryParse(pointsParts[1], out int pointsCount))
				{
					VCUtils.Log($"材料檔案 POINTS 格式錯誤 - {matFilePath}", DeviceType.AutoCoater);
					return false;
				}

				// 提取材料名稱（檔案名稱去除副檔名）
				string materialName = Path.GetFileNameWithoutExtension(matFilePath);

				// 解析 DATA1 行
				var dataPoints = new List<object>();
				foreach (string line in lines)
				{
					if (line.StartsWith("DATA1*"))
					{
						string[] parts = line.Split('*');
						if (parts.Length >= 5)
						{
							if (double.TryParse(parts[2], out double wavelength) &&
								double.TryParse(parts[3], out double n) &&
								double.TryParse(parts[4], out double k))
							{
								dataPoints.Add(new
								{
									wavelength = wavelength,
									n = n,
									k = k
								});
							}
						}
					}
				}

				// 驗證數據點數量
				if (dataPoints.Count != pointsCount)
				{
					VCUtils.Log($"材料檔案數據點數量不符：預期 {pointsCount}，實際 {dataPoints.Count} - {matFilePath}", DeviceType.AutoCoater);
				}

				// 建立 JSON 物件
				var jsonObject = new
				{
					material = materialName,
					points = pointsCount,
					data = dataPoints
				};

				// 序列化為 JSON 並儲存
				string jsonContent = JsonConvert.SerializeObject(jsonObject, Formatting.Indented);
				File.WriteAllText(jsonOutputPath, jsonContent, Encoding.UTF8);

				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"轉換材料檔案為 JSON 時發生錯誤: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將資料夾內所有檔案名稱轉換為材料清單 Material.txt - 20250106 by Brian
		/// </summary>
		/// <param name="folderPath">材料檔案資料夾路徑</param>
		/// <param name="outputFilePath">輸出 Material.txt 檔案完整路徑</param>
		/// <returns>轉換成功回傳 true</returns>
		public static bool ConvertMaterialFolderToTxt(string folderPath, string outputFilePath)
		{
			try
			{
				if (!Directory.Exists(folderPath))
				{
					VCUtils.Log($"材料檔案資料夾不存在: {folderPath}", DeviceType.AutoCoater);
					return false;
				}

				// 確保輸出資料夾存在
				string outputDir = Path.GetDirectoryName(outputFilePath);
				if (!Directory.Exists(outputDir))
				{
					Directory.CreateDirectory(outputDir);
					VCUtils.Log($"已建立輸出資料夾: {outputDir}", DeviceType.AutoCoater);
				}

				// 讀取資料夾內所有檔案
				string[] files = Directory.GetFiles(folderPath);

				if (files.Length == 0)
				{
					VCUtils.Log($"資料夾內沒有檔案: {folderPath}", DeviceType.AutoCoater);
					return false;
				}

				// 提取所有檔案名稱（去除副檔名）
				StringBuilder output = new StringBuilder();
				foreach (string file in files)
				{
					string fileName = Path.GetFileNameWithoutExtension(file);
					if (!string.IsNullOrWhiteSpace(fileName))
					{
						output.AppendLine(fileName);
					}
				}

				// 寫入 Material.txt
				File.WriteAllText(outputFilePath, output.ToString(), Encoding.UTF8);
				//VCUtils.Log($"材料清單已轉換完成，共 {files.Length} 個檔案，儲存至: {outputFilePath}", DeviceType.AutoCoater);

				// 確保 JSON 輸出資料夾存在 (D:\LP\config\Materia)
				string jsonOutputDir = @"D:\LP\config\Material";
				if (!Directory.Exists(jsonOutputDir))
				{
					Directory.CreateDirectory(jsonOutputDir);
					VCUtils.Log($"已建立 JSON 輸出資料夾: {jsonOutputDir}", DeviceType.AutoCoater);
				}

				// 轉換所有 .MAT 檔案為 JSON
				int successCount = 0;
				int failCount = 0;
				foreach (string file in files)
				{
					string extension = Path.GetExtension(file).ToUpper();
					if (extension == ".MAT")
					{
						string fileName = Path.GetFileNameWithoutExtension(file);
						string jsonOutputPath = Path.Combine(jsonOutputDir, fileName + ".json");

						if (ConvertMaterialFileToJson(file, jsonOutputPath))
						{
							successCount++;
						}
						else
						{
							failCount++;
						}
					}
				}

				VCUtils.Log($"材料檔案 JSON 轉換完成：成功 {successCount} 個，失敗 {failCount} 個", DeviceType.AutoCoater);

				return true;
			}
			catch (Exception ex)
			{
				VCUtils.Log($"轉換材料清單時發生錯誤: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return false;
			}
		}

		/// <summary>
		/// 將 .tfc 檔案轉換為 .txt 格式並儲存到指定資料夾 - 20250105 by Brian
		/// </summary>
		/// <param name="tfcFilePath">.tfc 檔案完整路徑</param>
		/// <returns>轉換後的 .txt 檔案路徑，失敗時回傳 null</returns>
		public static string OpenAndConvertProcessFile(string tfcFilePath)
		{
			try
			{
				// 1. 檢查檔案是否存在 - 20250105 by Brian
				if (!File.Exists(tfcFilePath))
				{
					MessageBox.Show(
						$"找不到指定的檔案:\n{tfcFilePath}",
						"檔案不存在",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					VCUtils.Log($"製程檔不存在: {tfcFilePath}", DeviceType.AutoCoater);
					return null;
				}

				//VCUtils.Log($"開始處理 .tfc 檔案: {tfcFilePath}", DeviceType.AutoCoater);

				// 2. 確保製程檔資料夾存在 - 20250105 by Brian
				if (!EnsureProcessDirectory(Resource.PROCESS_DIR))
				{
					MessageBox.Show(
						$"無法建立製程檔資料夾:\n{Resource.PROCESS_DIR}",
						"資料夾建立失敗",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				// 3. 準備目標檔案路徑（儲存到預設資料夾，副檔名改為 .txt）- 20250105 by Brian
				string fileName = Path.GetFileNameWithoutExtension(tfcFilePath);
				string targetFilePath = Path.Combine(Resource.PROCESS_DIR, fileName + ".txt");

				// 4. 執行 .tfc 轉 .txt 的轉換 - 20250105 by Brian
				if (!ConvertTfcToTxt(tfcFilePath, targetFilePath))
				{
					MessageBox.Show(
						$".tfc 檔案格式錯誤\n檔案: {tfcFilePath}",
						"格式錯誤",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					return null;
				}

				//VCUtils.Log($".tfc 檔案已轉換並儲存至: {targetFilePath}", DeviceType.AutoCoater);
				return targetFilePath;
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					$"處理 .tfc 檔案時發生錯誤:\n{ex.Message}",
					"錯誤",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
				VCUtils.Log($"處理 .tfc 檔案時發生例外: {ex.Message}\n{ex.StackTrace}", DeviceType.AutoCoater);
				return null;
			}
		}

		/// <summary>
		/// 批量轉換 .tfc 檔案 - 20250106 by Brian
		/// </summary>
		/// <param name="tfcFilePaths">.tfc 檔案路徑陣列</param>
		/// <returns>批量轉換結果</returns>
		public static BatchConversionResult OpenAndConvertProcessFile(string[] tfcFilePaths)
		{
			var result = new BatchConversionResult
			{
				TotalFiles = tfcFilePaths.Length
			};

			if (!EnsureProcessDirectory(Resource.PROCESS_DIR))
			{
				VCUtils.Log($"無法建立製程檔資料夾: {Resource.PROCESS_DIR}", DeviceType.AutoCoater);
				result.FailCount = tfcFilePaths.Length;
				return result;
			}

			foreach (string tfcFilePath in tfcFilePaths)
			{
				try
				{
					if (!File.Exists(tfcFilePath))
					{
						result.FailCount++;
						VCUtils.Log($"檔案不存在: {Path.GetFileName(tfcFilePath)}", DeviceType.AutoCoater);
						continue;
					}

					string fileName = Path.GetFileNameWithoutExtension(tfcFilePath);
					string targetFilePath = Path.Combine(Resource.PROCESS_DIR, fileName + ".txt");

					if (ConvertTfcToTxt(tfcFilePath, targetFilePath))
					{
						result.SuccessCount++;

						if (string.IsNullOrEmpty(result.FirstSuccessFile))
						{
							result.FirstSuccessFile = targetFilePath;
						}
					}
					else
					{
						result.FailCount++;
						VCUtils.Log($"轉換失敗: {Path.GetFileName(tfcFilePath)}", DeviceType.AutoCoater);
					}
				}
				catch (Exception ex)
				{
					result.FailCount++;
					VCUtils.Log($"轉換失敗 {Path.GetFileName(tfcFilePath)}: {ex.Message}", DeviceType.AutoCoater);
				}
			}

			VCUtils.Log($"Process 批量轉換完成 - 總數: {result.TotalFiles}, 成功: {result.SuccessCount}, 失敗: {result.FailCount}", DeviceType.AutoCoater);
			return result;
		}
	}
}
