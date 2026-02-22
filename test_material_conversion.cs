using System;
using System.IO;
using Auto;

namespace MaterialConversionTest
{
	class Program
	{
		static void Main(string[] args)
		{
			// 測試材料檔案轉換
			string sourceFolderPath = @"C:\Users\簡伯翰\Downloads\K12\K12\MATERIAL";
			string outputFilePath = @"D:\LP\config\Material.txt";

			Console.WriteLine("開始測試材料檔案轉換...");
			Console.WriteLine($"來源資料夾: {sourceFolderPath}");
			Console.WriteLine($"Material.txt 輸出路徑: {outputFilePath}");
			Console.WriteLine($"JSON 輸出資料夾: D:\\LP\\config\\Materia");
			Console.WriteLine();

			bool result = FileConvertManager.ConvertMaterialFolderToTxt(sourceFolderPath, outputFilePath);

			if (result)
			{
				Console.WriteLine("✓ 轉換成功！");
				Console.WriteLine();
				Console.WriteLine("檢查生成的檔案：");

				if (File.Exists(outputFilePath))
				{
					Console.WriteLine($"✓ Material.txt 已生成");
				}

				string jsonDir = @"D:\LP\config\Materia";
				if (Directory.Exists(jsonDir))
				{
					string[] jsonFiles = Directory.GetFiles(jsonDir, "*.json");
					Console.WriteLine($"✓ 生成了 {jsonFiles.Length} 個 JSON 檔案");

					if (jsonFiles.Length > 0)
					{
						Console.WriteLine();
						Console.WriteLine("範例 JSON 檔案內容 (AL2O3-IAD.json):");
						string sampleFile = Path.Combine(jsonDir, "AL2O3-IAD.json");
						if (File.Exists(sampleFile))
						{
							string content = File.ReadAllText(sampleFile);
							Console.WriteLine(content);
						}
					}
				}
			}
			else
			{
				Console.WriteLine("✗ 轉換失敗！");
			}

			Console.WriteLine();
			Console.WriteLine("按任意鍵結束...");
			Console.ReadKey();
		}
	}
}
