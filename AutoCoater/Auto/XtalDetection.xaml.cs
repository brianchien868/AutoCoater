using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

using System.Threading;

using XtalLib;
using PLCLib;
using CoaterLib;

namespace Auto
{
    public partial class XtalDetection : Window, Language
    {
        private readonly string XTAL_CONFIG_FILE = Resource.CONFIG_DIR + "XtalConfig.txt";
        private readonly string PLC_CONFIG_FILE = Resource.CONFIG_DIR + "PLCConfig.txt";
        private readonly string PLC_ADDRESS_FILE = Resource.CONFIG_DIR + "PLCAddress.txt";
        private readonly string PLC_EGUN_FILE = Resource.CONFIG_DIR + "EGun.txt";
        private readonly string CONFIG_DELIMITER = "=";

        private const int UI_TIMER_INTERVAL = 250;
        private const int DATA_TIMER_INTERVAL = 250;
        private const int TOTAL_CRYSTALS = 6;
        private const double CV_THRESHOLD = 3.0;

        // Device references
        private XTC3S Xtal;
        private MicrexSX PLC;

        // Timers
        private long lUITimerID;
        private long lDataTimerID;

        // User input parameters
        private int iStartPosition;
        private int iWaitTime;
        private int iMeasureTime;

        // State machine
        private enum DetectionState { Idle, Measuring, Switching, Completed }
        private DetectionState currentState = DetectionState.Idle;
        private int iCurrentCrystal;
        private int iCrystalsMeasured;
        private System.Diagnostics.Stopwatch phaseStopwatch;

        // 倒數計時器（UI 執行緒直接從 phaseStopwatch 計算，不依賴背景執行緒）
        private int iCountdownDisplayed = -1;     // UI 執行緒追蹤目前顯示的值，避免重複更新

        // 資料儲存: index 0 = 震盪片1, index 5 = 震盪片6
        private List<double>[] crystalFrequencies;  // 每片 Z 秒內的原始頻率讀數
        private double[] means;           // F_i: 每片的代表頻率(Trimmed Mean)
        private double dMedianBaseline;   // F_base: 6片的中位數基準
        private double dOverallMean;      // F̄: 6片的算術平均(僅供顯示)
        private double dOverallStdDev;    // σ: 母體標準差
        private double dOverallCV;        // CV: 變異量 σ/F̄ × 100%
        private double[] deviationRate;   // D_i: |F_i - F_base| / F_base × 100%
        private bool[] isAbnormal;        // D_i > 3% 為異常

        // 模擬模式
        private bool bSimulationMode;
        private Random simulationRandom;
        private double[] simulatedBaseFreq;  // 每片的模擬基準頻率 (Hz)

        // UI elements for circles
        private Ellipse[] smallCircles;
        private TextBlock[] circleLabels;
        private Ellipse bigCircle;
        private TextBlock tbCountdown;      // 大圓中央大字倒數秒數
        private TextBlock tbCountdownDesc;  // 大圓中央小字狀態描述
        private double canvasCenterX;
        private double canvasCenterY;
        private const double BIG_RADIUS = 130.0;
        private const double SMALL_RADIUS = 28.0;
        private const double ORBIT_RADIUS = 90.0;

        // Rotation animation state
        private double currentRotationAngle = 0;
        private RotateTransform circleGroupRotation;

        // 流程狀態色（藍-琥珀軸）— 時間性的「現在發生什麼」
        private static readonly Brush BrushMeasuring = new SolidColorBrush(Color.FromRgb(0x4A, 0x90, 0xD9));
        private static readonly Brush BrushSwitchingCurrent = new SolidColorBrush(Color.FromRgb(0xE0, 0x94, 0x30));
        private static readonly Brush BrushSwitchingNext = new SolidColorBrush(Color.FromRgb(0xF5, 0xD0, 0x70));

        // 結果判定色（綠-紅軸）— 判斷性的「通過還是不通過」
        private static readonly Brush BrushNormal = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
        private static readonly Brush BrushAbnormal = new SolidColorBrush(Color.FromRgb(0xE0, 0x40, 0x40));
        private static readonly Brush BrushNormalBg = new SolidColorBrush(Color.FromRgb(0xE8, 0xF5, 0xE9));
        private static readonly Brush BrushAbnormalBg = new SolidColorBrush(Color.FromRgb(0xFF, 0xEB, 0xEE));

        static XtalDetection()
        {
            // 凍結 Brush 讓跨執行緒存取安全，且效能更好
            BrushMeasuring.Freeze();
            BrushSwitchingCurrent.Freeze();
            BrushSwitchingNext.Freeze();
            BrushAbnormal.Freeze();
            BrushNormal.Freeze();
            BrushAbnormalBg.Freeze();
            BrushNormalBg.Freeze();
        }

        // 快取的資源字串（避免每 tick FindResource）
        private string strCurrentFreq;
        private string strStatusDone;
        private string strStatusMeasuring;
        private string strMeasuringShort;
        private string strMeasuringCrystal;
        private string strWaitingShort;
        private string strSwitchingTo;
        private string strWaiting;
        private string strDetectionComplete;
        private string strDetectionStarted;

        // UI 狀態追蹤（避免不必要的重複更新）
        private int iLastHighlightedCrystal = -1;
        private DetectionState lastHighlightState = DetectionState.Idle;
        private int iLastAnimatedCrystal = -1;
        private int iLastFreqDataCount = -1;
        private string lastFreqText;

        // 結果標籤陣列
        private Label[] lblMeans;         // F_i 顯示
        private Label[] lblDeviations;    // D_i 顯示
        private Label[] lblStatuses;      // 正常/異常 顯示
        private StackPanel[] crystalRows; // 每行的 StackPanel (用於背景色)

        public XtalDetection()
        {
            InitializeComponent();
            CacheResourceStrings();
            InitResultLabels();
            InitData();
            InitCircleVisualization();
            ConnectDevices();
        }

        private void CacheResourceStrings()
        {
            strCurrentFreq = this.FindResource("label_current_freq").ToString();
            strStatusDone = this.FindResource("label_status_done").ToString();
            strStatusMeasuring = this.FindResource("label_status_measuring").ToString();
            strMeasuringShort = this.FindResource("label_measuring_short").ToString();
            strMeasuringCrystal = this.FindResource("label_measuring_crystal").ToString();
            strWaitingShort = this.FindResource("label_waiting_short").ToString();
            strSwitchingTo = this.FindResource("label_switching_to").ToString();
            strWaiting = this.FindResource("label_waiting").ToString();
            strDetectionComplete = this.FindResource("label_detection_complete").ToString();
            strDetectionStarted = this.FindResource("label_detection_started").ToString();
        }

        private void InitResultLabels()
        {
            lblMeans = new Label[] { lblCrystal1Mean, lblCrystal2Mean, lblCrystal3Mean, lblCrystal4Mean, lblCrystal5Mean, lblCrystal6Mean };
            lblDeviations = new Label[] { lblCrystal1Dev, lblCrystal2Dev, lblCrystal3Dev, lblCrystal4Dev, lblCrystal5Dev, lblCrystal6Dev };
            lblStatuses = new Label[] { lblCrystal1Status, lblCrystal2Status, lblCrystal3Status, lblCrystal4Status, lblCrystal5Status, lblCrystal6Status };
            crystalRows = new StackPanel[] { spCrystalRow1, spCrystalRow2, spCrystalRow3, spCrystalRow4, spCrystalRow5, spCrystalRow6 };
        }

        private void InitData()
        {
            crystalFrequencies = new List<double>[TOTAL_CRYSTALS];
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                crystalFrequencies[i] = new List<double>();
            }
            means = new double[TOTAL_CRYSTALS];
            deviationRate = new double[TOTAL_CRYSTALS];
            isAbnormal = new bool[TOTAL_CRYSTALS];
            dMedianBaseline = 0;
            dOverallMean = 0;
            dOverallStdDev = 0;
            dOverallCV = 0;
            phaseStopwatch = new System.Diagnostics.Stopwatch();
        }

        private void InitCircleVisualization()
        {
            cvCirclePanel.Loaded += (s, e) =>
            {
                DrawCircles();
            };
        }

        private void DrawCircles()
        {
            cvCirclePanel.Children.Clear();

            canvasCenterX = cvCirclePanel.ActualWidth / 2.0;
            canvasCenterY = cvCirclePanel.ActualHeight / 2.0;

            if (canvasCenterX < 50 || canvasCenterY < 50)
            {
                canvasCenterX = 180;
                canvasCenterY = 180;
            }

            // Big circle (outline only)
            bigCircle = new Ellipse
            {
                Width = BIG_RADIUS * 2,
                Height = BIG_RADIUS * 2,
                Stroke = new SolidColorBrush(Color.FromRgb(0xD0, 0xD3, 0xD4)),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(20, 0xBE, 0xCC, 0xD1))
            };
            Canvas.SetLeft(bigCircle, canvasCenterX - BIG_RADIUS);
            Canvas.SetTop(bigCircle, canvasCenterY - BIG_RADIUS);
            cvCirclePanel.Children.Add(bigCircle);

            // 6 small circles positioned evenly
            smallCircles = new Ellipse[TOTAL_CRYSTALS];
            circleLabels = new TextBlock[TOTAL_CRYSTALS];

            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                double angleDeg = i * 60.0 - 90.0;
                double angleRad = angleDeg * Math.PI / 180.0;
                double cx = canvasCenterX + ORBIT_RADIUS * Math.Cos(angleRad);
                double cy = canvasCenterY + ORBIT_RADIUS * Math.Sin(angleRad);

                // Small circle
                smallCircles[i] = new Ellipse
                {
                    Width = SMALL_RADIUS * 2,
                    Height = SMALL_RADIUS * 2,
                    Stroke = Brushes.DarkSlateGray,
                    StrokeThickness = 2,
                    Fill = Brushes.LightGray
                };
                Canvas.SetLeft(smallCircles[i], cx - SMALL_RADIUS);
                Canvas.SetTop(smallCircles[i], cy - SMALL_RADIUS);
                cvCirclePanel.Children.Add(smallCircles[i]);

                // Number label
                circleLabels[i] = new TextBlock
                {
                    Text = (i + 1).ToString(),
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(circleLabels[i], cx - 6);
                Canvas.SetTop(circleLabels[i], cy - 12);
                cvCirclePanel.Children.Add(circleLabels[i]);
            }

            // 大圓中央: 倒數秒數 (大字)
            tbCountdown = new TextBlock
            {
                Text = "",
                FontSize = 48,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x71, 0xAB, 0xDE)),
                TextAlignment = TextAlignment.Center,
                Width = 80
            };
            Canvas.SetLeft(tbCountdown, canvasCenterX - 40);
            Canvas.SetTop(tbCountdown, canvasCenterY - 35);
            cvCirclePanel.Children.Add(tbCountdown);

            // 大圓中央: 狀態描述 (小字)
            tbCountdownDesc = new TextBlock
            {
                Text = "",
                FontSize = 14,
                Foreground = Brushes.DimGray,
                TextAlignment = TextAlignment.Center,
                Width = 80
            };
            Canvas.SetLeft(tbCountdownDesc, canvasCenterX - 40);
            Canvas.SetTop(tbCountdownDesc, canvasCenterY + 18);
            cvCirclePanel.Children.Add(tbCountdownDesc);

            // Rotation transform for animation
            circleGroupRotation = new RotateTransform(0, canvasCenterX, canvasCenterY);
        }

        private void ConnectDevices()
        {
            try
            {
                if (Device.Xtal != null)
                {
                    Xtal = Device.Xtal;
                }
                else
                {
                    Xtal = new XTC3S(XTAL_CONFIG_FILE, CONFIG_DELIMITER);
                }

                if (Device.PLC != null)
                {
                    PLC = Device.PLC;
                }
                else
                {
                    PLC = new MicrexSX(PLC_CONFIG_FILE, PLC_ADDRESS_FILE, PLC_EGUN_FILE, CONFIG_DELIMITER);
                }

                if (!Xtal.IsXtalOpen)
                {
                    Xtal.OpenXtal();
                }
                if (!PLC.IsPLCOpen)
                {
                    PLC.OpenPLC();
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("XtalDetection -> ConnectDevices(): " + ex.ToString(), DeviceType.AutoCoater);
                MessageBox.Show(this.FindResource("label_connect_failed").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnStartDetection_Click(object sender, RoutedEventArgs e)
        {
            bSimulationMode = chkSimulation.IsChecked == true;

            if (!ValidateInputs()) return;

            if (bSimulationMode)
            {
                GenerateSimulationData();
            }

            // Reset data
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                crystalFrequencies[i].Clear();
                means[i] = 0;
                deviationRate[i] = 0;
                isAbnormal[i] = false;
            }
            ResetCircleColors();
            ClearResultLabels();

            iStartPosition = int.Parse(tbStartPosition.Text);
            iWaitTime = int.Parse(tbWaitTime.Text);
            iMeasureTime = int.Parse(tbMeasureTime.Text);

            // Crystal index (0-based) for array access
            iCurrentCrystal = iStartPosition - 1;
            iCrystalsMeasured = 0;

            // Start measuring the first crystal directly (already at position X)
            currentState = DetectionState.Measuring;
            iCountdownDisplayed = iMeasureTime;
            phaseStopwatch.Restart();
            UpdateCountdownDisplay();  // 立即顯示初始倒數
            CompositionTarget.Rendering += OnRenderFrame;  // 每幀檢查倒數（~60fps）

            // Update UI
            btnStartDetection.IsEnabled = false;
            btnStopDetection.IsEnabled = true;
            tbStartPosition.IsEnabled = false;
            tbWaitTime.IsEnabled = false;
            tbMeasureTime.IsEnabled = false;

            // 重設 UI 狀態追蹤
            iLastHighlightedCrystal = -1;
            lastHighlightState = DetectionState.Idle;
            iLastAnimatedCrystal = -1;
            iLastFreqDataCount = -1;
            lastFreqText = null;

            HighlightCrystal(iCurrentCrystal, BrushMeasuring);
            UpdateProgress();

            // Start timers
            lUITimerID = TimerManager.AddUITimer("XtalDetection_UITimer", UI_TIMER_INTERVAL, UITimerTask);
            lDataTimerID = TimerManager.AddTimer("XtalDetection_DataTimer", DATA_TIMER_INTERVAL, DataTimerTask);
            TimerManager.StartUITimer(lUITimerID);
            TimerManager.StartTimer(lDataTimerID);
        }

        private void btnStopDetection_Click(object sender, RoutedEventArgs e)
        {
            StopDetection();
        }

        private bool ValidateInputs()
        {
            int startPos;
            if (!int.TryParse(tbStartPosition.Text, out startPos) || startPos < 1 || startPos > 6)
            {
                MessageBox.Show(this.FindResource("label_invalid_position").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            int waitTime;
            if (!int.TryParse(tbWaitTime.Text, out waitTime) || waitTime < 1 || waitTime > 120)
            {
                MessageBox.Show(this.FindResource("label_invalid_wait_time").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            int measureTime;
            if (!int.TryParse(tbMeasureTime.Text, out measureTime) || measureTime < 1 || measureTime > 120)
            {
                MessageBox.Show(this.FindResource("label_invalid_measure_time").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // 模擬模式下跳過裝置連線檢查
            if (bSimulationMode) return true;

            if (Xtal == null || !Xtal.IsXtalOpen)
            {
                MessageBox.Show(this.FindResource("label_xtal_not_connected").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (PLC == null || !PLC.IsPLCOpen)
            {
                MessageBox.Show(this.FindResource("label_plc_not_connected").ToString(),
                    this.FindResource("title_xtal_detection").ToString(),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private void DataTimerTask()
        {
            switch (currentState)
            {
                case DetectionState.Measuring:
                    double freq;
                    if (bSimulationMode)
                    {
                        // 模擬: 基準頻率 + 隨機雜訊 (±20 Hz)
                        freq = simulatedBaseFreq[iCurrentCrystal]
                               + (simulationRandom.NextDouble() - 0.5) * 40.0;
                    }
                    else
                    {
                        freq = Xtal.dCurrentFrequency;
                    }

                    if (freq > 0)
                    {
                        crystalFrequencies[iCurrentCrystal].Add(freq);
                    }

                    if (phaseStopwatch.ElapsedMilliseconds >= iMeasureTime * 1000L)
                    {
                        iCrystalsMeasured++;

                        if (iCrystalsMeasured >= TOTAL_CRYSTALS)
                        {
                            currentState = DetectionState.Completed;
                        }
                        else
                        {
                            // Switch to next crystal
                            if (!bSimulationMode) PLC.CrystalSwitch();
                            phaseStopwatch.Restart();
                            currentState = DetectionState.Switching;
                        }
                    }
                    break;

                case DetectionState.Switching:
                    if (phaseStopwatch.ElapsedMilliseconds >= iWaitTime * 1000L)
                    {
                        // Move to next crystal
                        iCurrentCrystal = (iCurrentCrystal + 1) % TOTAL_CRYSTALS;
                        phaseStopwatch.Restart();
                        currentState = DetectionState.Measuring;
                    }
                    break;

                case DetectionState.Completed:
                    // Will be handled by UI timer
                    break;
            }
        }

        private void UITimerTask()
        {
            // 倒數顯示已移至 OnRenderFrame（CompositionTarget.Rendering, ~60fps）

            // 頻率顯示：值改變才更新（避免每 tick 重設 Content 觸發 layout）
            string freqText;
            if (bSimulationMode)
            {
                freqText = strCurrentFreq + simulatedBaseFreq[iCurrentCrystal].ToString("0") + " Hz (SIM)";
            }
            else if (Xtal != null && Xtal.IsXtalOpen)
            {
                freqText = strCurrentFreq + Xtal.dCurrentFrequency.ToString("0.000") + " MHz";
            }
            else
            {
                freqText = null;
            }
            if (freqText != null && freqText != lastFreqText)
            {
                lastFreqText = freqText;
                lblCurrentFreq.Content = freqText;
            }

            switch (currentState)
            {
                case DetectionState.Measuring:
                    // 只在震盪片切換或狀態變更時才重新 Highlight（不是每 tick）
                    if (iCurrentCrystal != iLastHighlightedCrystal || lastHighlightState != DetectionState.Measuring)
                    {
                        iLastHighlightedCrystal = iCurrentCrystal;
                        lastHighlightState = DetectionState.Measuring;
                        HighlightCrystal(iCurrentCrystal, BrushMeasuring);
                    }
                    UpdateCrystalResult(iCurrentCrystal);
                    break;

                case DetectionState.Switching:
                    int nextCrystal = (iCurrentCrystal + 1) % TOTAL_CRYSTALS;
                    // 只在進入 Switching 狀態或震盪片變更時才更新
                    if (iCurrentCrystal != iLastHighlightedCrystal || lastHighlightState != DetectionState.Switching)
                    {
                        iLastHighlightedCrystal = iCurrentCrystal;
                        lastHighlightState = DetectionState.Switching;
                        lblStatuses[iCurrentCrystal].Content = strStatusDone;
                        HighlightCrystal(iCurrentCrystal, BrushSwitchingCurrent);
                        HighlightCrystal(nextCrystal, BrushSwitchingNext);
                    }
                    // 動畫只啟動一次，不每 tick 重建
                    if (nextCrystal != iLastAnimatedCrystal)
                    {
                        iLastAnimatedCrystal = nextCrystal;
                        AnimateRotation(nextCrystal);
                    }
                    break;

                case DetectionState.Completed:
                    CalculateStatistics();
                    DisplayResults();
                    StopDetection();
                    lblProgress.Content = strDetectionComplete;
                    tbCountdown.Text = "";
                    tbCountdownDesc.Text = strDetectionComplete;
                    break;
            }
        }

        /// <summary>
        /// 產生模擬用的基準頻率資料
        /// 正常範圍: 50,000~60,000 Hz, 隨機 1 片偏差 > 3%
        /// </summary>
        private void GenerateSimulationData()
        {
            simulationRandom = new Random();
            simulatedBaseFreq = new double[TOTAL_CRYSTALS];
            double baseFreq = 56000.0;  // Hz (正常工作頻率約 56,000 Hz)

            // 隨機選一片作為異常片
            int abnormalIndex = simulationRandom.Next(TOTAL_CRYSTALS);

            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (i == abnormalIndex)
                {
                    // 異常片: 頻率偏低 (壽命將盡), 偏移約 -2000~-3000 Hz (約 3.6%~5.4%)
                    double offset = 2000.0 + simulationRandom.NextDouble() * 1000.0;
                    simulatedBaseFreq[i] = baseFreq - offset;
                }
                else
                {
                    // 正常: 微小偏差 ±50 Hz
                    simulatedBaseFreq[i] = baseFreq + (simulationRandom.NextDouble() - 0.5) * 100.0;
                }
            }
        }

        /// <summary>
        /// 三階段統計模型
        /// Phase 1: F_i = TrimmedMean(readings, 5%) — 數據清洗
        /// Phase 2: F_base = Median(F_1..F_6) — 黃金標準
        /// Phase 3: D_i = |F_i - F_base| / F_base × 100% — 異常判定
        /// 補充: σ, CV 供專業參考
        /// </summary>
        private void CalculateStatistics()
        {
            // Phase 1: 數據清洗 — Trimmed Mean (去除上下各 5%)
            int validCount = 0;
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (crystalFrequencies[i].Count > 0)
                {
                    means[i] = TrimmedMean(crystalFrequencies[i], 0.05);
                    validCount++;
                }
            }

            if (validCount == 0) return;

            // Phase 2: 黃金標準 — 中位數
            List<double> validMeans = new List<double>();
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (crystalFrequencies[i].Count > 0)
                    validMeans.Add(means[i]);
            }
            validMeans.Sort();
            if (validMeans.Count % 2 == 0)
                dMedianBaseline = (validMeans[validMeans.Count / 2 - 1] + validMeans[validMeans.Count / 2]) / 2.0;
            else
                dMedianBaseline = validMeans[validMeans.Count / 2];

            // Phase 3: 異常判定 — 偏差率 D_i (基於中位數)
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (crystalFrequencies[i].Count > 0 && dMedianBaseline != 0)
                {
                    deviationRate[i] = Math.Abs(means[i] - dMedianBaseline) / dMedianBaseline * 100.0;
                    isAbnormal[i] = deviationRate[i] > CV_THRESHOLD;
                }
            }

            // 補充統計: F̄, σ, CV (供專業參考)
            double sum = 0;
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (crystalFrequencies[i].Count > 0)
                    sum += means[i];
            }
            dOverallMean = sum / validCount;

            double sumSqDiff = 0;
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                if (crystalFrequencies[i].Count > 0)
                    sumSqDiff += (means[i] - dOverallMean) * (means[i] - dOverallMean);
            }
            dOverallStdDev = Math.Sqrt(sumSqDiff / validCount);
            dOverallCV = (dOverallMean != 0) ? (dOverallStdDev / dOverallMean * 100.0) : 0;
        }

        /// <summary>
        /// Trimmed Mean: 去除上下各 trimRatio 比例後取平均
        /// </summary>
        private double TrimmedMean(List<double> data, double trimRatio)
        {
            if (data.Count == 0) return 0;

            List<double> sorted = new List<double>(data);
            sorted.Sort();

            int trimCount = (int)(sorted.Count * trimRatio);
            if (trimCount * 2 >= sorted.Count)
                return sorted[sorted.Count / 2]; // 資料太少就取中位數

            double sum = 0;
            int count = 0;
            for (int i = trimCount; i < sorted.Count - trimCount; i++)
            {
                sum += sorted[i];
                count++;
            }
            return sum / count;
        }

        /// <summary>
        /// 量測中即時更新: 只在資料筆數變化時才重算平均並更新 UI
        /// </summary>
        private void UpdateCrystalResult(int crystalIndex)
        {
            int count = crystalFrequencies[crystalIndex].Count;
            if (count > 0 && count != iLastFreqDataCount)
            {
                iLastFreqDataCount = count;
                // 增量計算平均值：直接用 sum/count 比 LINQ .Average() 效能更好
                double sum = 0;
                var freqList = crystalFrequencies[crystalIndex];
                for (int i = 0; i < count; i++)
                {
                    sum += freqList[i];
                }
                double mean = sum / count;
                lblMeans[crystalIndex].Content = mean.ToString(bSimulationMode ? "0" : "0.000");
                lblDeviations[crystalIndex].Content = "...";
                lblStatuses[crystalIndex].Content = strStatusMeasuring;
            }
        }

        private void DisplayResults()
        {
            // 顯示整體統計
            string freqUnit = bSimulationMode ? " Hz" : " MHz";
            string freqFormat = bSimulationMode ? "0" : "0.000";

            lblOverallMean.Content = this.FindResource("label_overall_mean").ToString()
                + dMedianBaseline.ToString(freqFormat) + freqUnit;
            lblOverallStdDev.Content = this.FindResource("label_overall_stddev").ToString()
                + dOverallStdDev.ToString(freqFormat) + freqUnit;
            lblOverallCV.Content = this.FindResource("label_overall_cv").ToString()
                + dOverallCV.ToString("0.00") + "%";

            // 摘要統計
            int normalCount = 0, abnormalCount = 0;
            List<int> abnormalList = new List<int>();

            // 顯示每片結果 + 行背景色
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                lblMeans[i].Content = means[i].ToString(freqFormat);
                lblDeviations[i].Content = deviationRate[i].ToString("0.00") + "%";

                if (crystalFrequencies[i].Count == 0)
                {
                    lblStatuses[i].Content = "N/A";
                    continue;
                }

                if (isAbnormal[i])
                {
                    abnormalCount++;
                    abnormalList.Add(i + 1);
                    lblStatuses[i].Content = this.FindResource("label_status_abnormal").ToString();
                    lblStatuses[i].Foreground = BrushAbnormal;
                    lblDeviations[i].Foreground = BrushAbnormal;
                    lblDeviations[i].FontWeight = FontWeights.Bold;
                    crystalRows[i].Background = BrushAbnormalBg;
                    HighlightCrystal(i, BrushAbnormal);
                    StartBlinkAnimation(i);
                }
                else
                {
                    normalCount++;
                    lblStatuses[i].Content = this.FindResource("label_status_normal").ToString();
                    lblStatuses[i].Foreground = BrushNormal;
                    crystalRows[i].Background = BrushNormalBg;
                    HighlightCrystal(i, BrushNormal);
                }
            }

            // 顯示結論摘要
            if (abnormalCount == 0)
            {
                lblSummaryResult.Content = this.FindResource("label_all_normal").ToString();
                lblSummaryResult.Foreground = BrushNormal;
                lblSummaryWarning.Content = "";
            }
            else
            {
                lblSummaryResult.Content = this.FindResource("label_normal_prefix").ToString()
                    + normalCount + this.FindResource("label_count_suffix").ToString()
                    + "   " + this.FindResource("label_abnormal_prefix").ToString()
                    + abnormalCount + this.FindResource("label_count_suffix").ToString();
                lblSummaryResult.Foreground = Brushes.Black;

                string warning = "\u26A0 " + this.FindResource("label_crystal_prefix").ToString()
                    + string.Join("\u3001", abnormalList)
                    + this.FindResource("label_abnormal_suggest_replace").ToString();
                lblSummaryWarning.Content = warning;
            }
        }

        private void HighlightCrystal(int index, Brush color)
        {
            if (smallCircles == null || index < 0 || index >= TOTAL_CRYSTALS) return;
            smallCircles[index].Fill = color;
        }

        private void ResetCircleColors()
        {
            if (smallCircles == null) return;
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                smallCircles[i].Fill = Brushes.LightGray;
                smallCircles[i].BeginAnimation(UIElement.OpacityProperty, null);
                smallCircles[i].Opacity = 1.0;
            }
        }

        private void ClearResultLabels()
        {
            for (int i = 0; i < TOTAL_CRYSTALS; i++)
            {
                lblMeans[i].Content = "-";
                lblMeans[i].Foreground = Brushes.Black;
                lblDeviations[i].Content = "-";
                lblDeviations[i].Foreground = Brushes.Black;
                lblDeviations[i].FontWeight = FontWeights.Normal;
                lblStatuses[i].Content = "-";
                lblStatuses[i].Foreground = Brushes.Black;
                crystalRows[i].Background = Brushes.Transparent;
            }
            lblOverallMean.Content = "";
            lblOverallStdDev.Content = "";
            lblOverallCV.Content = "";
            lblSummaryResult.Content = "";
            lblSummaryWarning.Content = "";
        }

        private void StartBlinkAnimation(int crystalIndex)
        {
            if (smallCircles == null || crystalIndex < 0 || crystalIndex >= TOTAL_CRYSTALS) return;

            DoubleAnimation blinkAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.3,
                Duration = TimeSpan.FromSeconds(0.8),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            smallCircles[crystalIndex].BeginAnimation(UIElement.OpacityProperty, blinkAnimation);
        }

        private void AnimateRotation(int targetCrystalIndex)
        {
            // Visual indicator: highlight the target crystal with a pulsing effect
            if (smallCircles == null) return;

            double targetAngle = targetCrystalIndex * 60.0;
            // Simple approach: pulse the target circle while waiting
            DoubleAnimation pulseAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.5,
                Duration = TimeSpan.FromSeconds(0.4),
                AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(2)
            };
            smallCircles[targetCrystalIndex].BeginAnimation(UIElement.OpacityProperty, pulseAnimation);
        }

        private void UpdateProgress()
        {
            lblProgress.Content = strDetectionStarted;
        }

        /// <summary>
        /// 根據目前狀態更新大圓中央倒數顯示與狀態列
        /// </summary>
        private void UpdateCountdownDisplay()
        {
            tbCountdown.Text = iCountdownDisplayed + "s";

            switch (currentState)
            {
                case DetectionState.Measuring:
                    tbCountdown.Foreground = BrushMeasuring;
                    tbCountdownDesc.Text = strMeasuringShort
                        + " " + (iCrystalsMeasured + 1) + "/6";
                    lblProgress.Content = strMeasuringCrystal
                        + (iCurrentCrystal + 1) + " (" + (iCrystalsMeasured + 1) + "/6) - "
                        + iCountdownDisplayed + "s";
                    break;

                case DetectionState.Switching:
                    int nextCrystal = (iCurrentCrystal + 1) % TOTAL_CRYSTALS;
                    tbCountdown.Foreground = BrushSwitchingCurrent;
                    tbCountdownDesc.Text = strWaitingShort;
                    lblProgress.Content = strSwitchingTo
                        + (nextCrystal + 1) + " - "
                        + strWaiting + iCountdownDisplayed + "s";
                    break;
            }
        }

        /// <summary>
        /// CompositionTarget.Rendering 回呼：每個渲染幀檢查倒數秒數（~60fps）
        /// 完全繞過 DispatcherTimer，保證流暢無跳秒
        /// </summary>
        private void OnRenderFrame(object sender, EventArgs e)
        {
            if (currentState == DetectionState.Idle) return;

            int countdown;
            if (currentState == DetectionState.Measuring)
                countdown = Math.Max(0, iMeasureTime - (int)(phaseStopwatch.ElapsedMilliseconds / 1000));
            else if (currentState == DetectionState.Switching)
                countdown = Math.Max(0, iWaitTime - (int)(phaseStopwatch.ElapsedMilliseconds / 1000));
            else
                return;

            if (countdown != iCountdownDisplayed)
            {
                iCountdownDisplayed = countdown;
                UpdateCountdownDisplay();
            }
        }

        private void StopDetection()
        {
            currentState = DetectionState.Idle;
            CompositionTarget.Rendering -= OnRenderFrame;  // 停止渲染幀倒數回呼

            iCountdownDisplayed = -1;

            try
            {
                if (lUITimerID != 0)
                {
                    if (TimerManager.GetUITimerState(lUITimerID) != TimerManager.STATE_CREATED)
                    {
                        TimerManager.StopUITimer(lUITimerID);
                    }
                    TimerManager.RemoveUITimer(lUITimerID);
                    lUITimerID = 0;
                }

                if (lDataTimerID != 0)
                {
                    if (TimerManager.GetTimerState(lDataTimerID) != TimerManager.STATE_CREATED)
                    {
                        TimerManager.StopTimer(lDataTimerID);
                    }
                    TimerManager.RemoveTimer(lDataTimerID);
                    lDataTimerID = 0;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("XtalDetection -> StopDetection(): " + ex.ToString(), DeviceType.AutoCoater);
            }

            btnStartDetection.IsEnabled = true;
            btnStopDetection.IsEnabled = false;
            tbStartPosition.IsEnabled = true;
            tbWaitTime.IsEnabled = true;
            tbMeasureTime.IsEnabled = true;

            if (tbCountdown != null) tbCountdown.Text = "";
            if (tbCountdownDesc != null) tbCountdownDesc.Text = "";
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopDetection();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("xtal_detection");
        }

        public void SetLanguage()
        {
            // Localization refresh handled by resource system
        }
    }
}
