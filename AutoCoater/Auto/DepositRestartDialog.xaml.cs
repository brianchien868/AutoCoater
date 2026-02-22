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
    // 20251125 added: Log解析結果資料結構
    public class LogResult
    {
        public double SetThickness { get; set; }      // 設定膜厚
        public double RemainThickness { get; set; }   // 剩餘膜厚
        public int StartLayerNo { get; set; }         // 起始膜層
    }

    /// <summary>
    /// DepositRestartDialog.xaml 的互動邏輯
    /// </summary>
    public partial class DepositRestartDialog : Window, Language
    {
        private MainWindow DepositWindow;

        public DepositRestartDialog(MainWindow window)
        {
            InitializeComponent();
            
            this.DepositWindow = window;
            InitText();
        }

        private void InitText()
        {
            // 20251125 added: 取得最後log紀錄到的厚度及膜層數值
            string lastLogFile = GetTodayLastLogFile();
            LogResult logInfo = ParseLogFile(lastLogFile);

            tbStartLayer.Text = logInfo.StartLayerNo.ToString();
            tbRemainThickness.Text = logInfo.RemainThickness.ToString("0.000");
            // 20251125 -----
        }

        // 20251125 added: 取得今天資料夾中最新的log檔案
        private string GetTodayLastLogFile()
        {
            try
            {
                // 取得今天的資料夾: log/yyyyMMdd/
                string todayFolder = System.IO.Path.Combine(VCUtils.LOG_DIR,
                    DateTime.Now.ToString("yyyyMMdd"));

                if (!Directory.Exists(todayFolder))
                    return null;

                // 取得所有 .log 檔案
                var files = Directory.GetFiles(todayFolder, "*.log", SearchOption.TopDirectoryOnly);

                if (files.Length == 0)
                    return null;

                // 用最後修改時間排序，取最新的一個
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

        // 20251125 added: 解析log檔案取得膜層和膜厚資訊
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
                                        result.RemainThickness = result.SetThickness - finalThickness;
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

        private void cbZeroThickness_Clicked(object sender, RoutedEventArgs e)
        {
            if (cbZeroThickness.IsChecked == false)
            {
                lblRemainThickness.Visibility = System.Windows.Visibility.Visible;
                tbRemainThickness.Visibility = System.Windows.Visibility.Visible;
            }
            else
            {
                lblRemainThickness.Visibility = System.Windows.Visibility.Hidden;
                tbRemainThickness.Visibility = System.Windows.Visibility.Hidden;
            }
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
            if (VCUtils.IsValidInteger(tbStartLayer.Text, 1, 99))
            {
                DepositWindow.iStartLayer = int.Parse(tbStartLayer.Text);

                // 20251125 revised: 增加判斷若剩餘厚度為0，則進行厚度歸零
                if (cbZeroThickness.IsChecked == true || tbRemainThickness.Text == "0")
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
        public void SetLanguage()
        {
            InitText();
        }
    }
}
