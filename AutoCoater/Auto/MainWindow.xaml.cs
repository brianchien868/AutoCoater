//#define SIM
//#define BIAS

using CoaterLib;
using Microsoft.Win32;
using PLCLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Auto
{
	/// <summary>
	/// MainWindow.xaml 的互動邏輯
	/// </summary>
	public partial class MainWindow : Window, Language
	{
		public event EventHandler ProcessFinished;
		private bool IsAutoClosing;

		delegate void ErrorHandlerCallback(Enum code, string message);

		internal static readonly string PASSWORD_FILE = Resource.CONFIG_DIR + "Password.txt";
		internal static readonly string CONFIG_DELIMITER = "=";
		private static readonly int UI_TIMER_INTERVAL = 500;
		private static readonly int MAX_DATA_POINT = 10000;

		private System.Diagnostics.Stopwatch PlotStopwatch;
		private long UITimerID = 0;
		private long TestTimer = 0;
		//private System.Windows.Threading.DispatcherTimer UITimer;
		//private int iSyncPoint = 0;
		internal DepositProcess Process;

		internal string DepositFileName = string.Empty;
		internal int iStartLayer;
		internal double dRemainThickness;

		private ProcessState ProcessCurrentState = ProcessState.Initial;
		private ProcessAction ProcessCurrentAction = ProcessAction.Initial;
		private PLCLib.PLCState PLCCurrentState = PLCLib.PLCState.Close;
		private XtalLib.XtalState XtalCurrentState = XtalLib.XtalState.Close;
		private IonSrcLib.IonSrcState IonSrcCurrentState = IonSrcLib.IonSrcState.Close;
		private List<ProcessAction> ActionList;
		private Enum DeviceErrorCode;
		private string DeviceErrorMessage = string.Empty;
		private bool isBlinkAnimationStarted = false;// 閃爍狀態切換

		private PLCLib.PLCErrorCode PLCError;
		private XtalLib.XtalErrorCode XtalError;
		private IonSrcLib.IonSrcErrorCode IonSrcError;

		private int iProcessPaused = 0;
		internal bool ProcessSkipped = false;
		internal bool ProcessStopped = false;
		private bool CloseAllWindow = false;
		private bool OpenCheckXtalLife = false;
		private bool OpenCheckPumpTime = false;
		private bool OpenVacuumControl = false;
		private bool OpenEGunPower = false;
		private bool OpenIonSrc = false;
		private bool OpenFinishDialog = false;
		internal bool IsAlarmTriggered = false;  // 20251126 added: 標記是否為 Alarm 觸發
		private bool OpenContinueDialog = false;  // 20251126 added: 標記是否需開啟 ContinueDialog
		private bool ResetChart = false;
		private bool GiveUp = false;
		internal bool OpenIonSrcDelay = false;

		private int iRateIndex = 0;
		private double[] dRateSamples = new double[2] { 0, 0 };
		private int iVacuumIndex = 0;
		private double[] dVacuumSamples = new double[2] { 0, 0 };
		private double dMinRate = double.NegativeInfinity;
		private double dMaxRate = double.NegativeInfinity;
		private double dMinVacuum = double.NegativeInfinity;
		private double dMaxVacuum = double.NegativeInfinity;

		internal static Dictionary<string, System.Windows.Window> WindowMap = new Dictionary<string, Window>();
		private Locale Lang = Locale.Default;

		public MainWindow()
		{
			ProcessFinished += ProcessFinishedHandler;

			string processName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
			if (!processName.EndsWith(".vshost") && System.Diagnostics.Process.GetProcessesByName(processName).Length > 1)
			{
				System.Diagnostics.Process.GetCurrentProcess().Kill();
			}

			Resource.SetLocale(Config.ProgramLanguage);

			InitializeComponent();

			FileConvertMenu.Visibility = System.Windows.Visibility.Collapsed;
			//Resource.SetLocale(Locale.Default);
			InitText();
			InitPlot();

			DeviceErrorCode = ProcessErrorCode.None;
			DeviceErrorMessage = string.Empty;
			ActionList = new List<ProcessAction>();
			PlotStopwatch = new System.Diagnostics.Stopwatch();
			//UITimer = new System.Windows.Threading.DispatcherTimer();
			//UITimer.Interval = new TimeSpan(0, 0, 0, 0, UI_TIMER_INTERVAL);
			//UITimer.Tick += UITimerHandler;
			UITimerID = TimerManager.AddUITimer("MainWindow_UITimer", UI_TIMER_INTERVAL, UITimerTask);
			//TestTimer = TimerManager.AddUITimer("MainWindow_TestTimer", 500, TestTimerTask);
			//TimerManager.StartUITimer(TestTimer);
			//TestTimerTask();  // 建立後立即執行一次


		}

		public void TestTimerTask()
		{
			int GSS = 6;
			lblXtalPosition.Content = this.FindResource("label_crystal_number").ToString() + GSS;

			if (GSS == 6)
			{
				// 只在第一次啟動時設置顏色和動畫
				if (!isBlinkAnimationStarted)
				{
					// 設定固定顏色（只執行一次）
					lblXtalPosition.Background = Brushes.Yellow;
					lblXtalPosition.Foreground = Brushes.Red;

					// 啟動透明度動畫（只執行一次）
					DoubleAnimation blinkAnimation = new DoubleAnimation
					{
						From = 1.0,          // 完全不透明
						To = 0.3,            // 半透明
						Duration = TimeSpan.FromSeconds(0.8),  // 漸變持續時間
						AutoReverse = true,  // 自動反向
						RepeatBehavior = RepeatBehavior.Forever  // 無限循環
					};
					lblXtalPosition.BeginAnimation(UIElement.OpacityProperty, blinkAnimation);
					isBlinkAnimationStarted = true;
				}
				// 之後的觸發只更新 Content，不重複設置顏色和動畫
			}
			else
			{
				// 停止動畫並恢復
				if (isBlinkAnimationStarted)
				{
					lblXtalPosition.BeginAnimation(UIElement.OpacityProperty, null);
					lblXtalPosition.Opacity = 1.0;
					lblXtalPosition.Background = Brushes.Transparent;
					lblXtalPosition.Foreground = Brushes.Black;
					isBlinkAnimationStarted = false;
				}
			}
		}
		private void ProcessFinishedHandler(object sender, EventArgs e)
		{
			if (IsAutoClosing)
			{
				IsAutoClosing = false;
				this.Close();
			}
		}

		private void InitText()
		{
			if (DepositFileName != null && DepositFileName != string.Empty)
			{
				this.Title = DepositFileName;
			}
			else
			{
				this.Title = this.FindResource("title_main_window").ToString();
			}
			LangMenu.Header = this.FindResource("menu_language").ToString();
			LangEnMenu.Header = this.FindResource("menu_language_en_us").ToString();
			LangChMenu.Header = this.FindResource("menu_language_zh_tw").ToString();
		}

		private void InitPlot()
		{
			// Main chart.
			//MainPlot.SetTitles(this.FindResource("plot_title_main1").ToString(), string.Empty);
			//MainPlot.SetXAxisLabel(this.FindResource("plot_xaxis_time").ToString());

			//MainPlot.ClearGraphs();
			//MainPlot.SetDataPoints(MAX_DATA_POINT);
			//MainPlot.AddGraph();
			//MainPlot.AddGraph(false, true);
			//MainPlot.AddGraph(true);
			//MainPlot.AddGraph(true);

			//MainPlot.Graph(0).SetLegendColor(Colors.Red);
			//MainPlot.Graph(0).SetLegendLabel(this.FindResource("plot_subset_deposit_thick").ToString());
			//MainPlot.Graph(0).SetYAxisColor(Colors.Red);
			//MainPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_deposit_thick").ToString());
			//MainPlot.Graph(0).SetYAxisRange(0.0, 2.5);

			//MainPlot.Graph(1).SetLegendColor(Colors.Green);
			//MainPlot.Graph(1).SetLegendLabel(this.FindResource("plot_subset_deposit_rate").ToString());
			//MainPlot.Graph(1).SetYAxisColor(Colors.Green);
			//MainPlot.Graph(1).SetYAxisLabel(this.FindResource("plot_yaxis_deposit_rate").ToString());
			//MainPlot.Graph(1).SetYAxisRange(0.0, 20.0);

			//MainPlot.Graph(2).SetLegendColor(Colors.Blue);
			//MainPlot.Graph(2).SetLegendLabel(this.FindResource("plot_subset_egun_power").ToString());
			//MainPlot.Graph(2).SetRYAxisColor(Colors.Blue);
			//MainPlot.Graph(2).SetRYAxisLabel(this.FindResource("plot_yaxis_egun_power").ToString());
			//MainPlot.Graph(2).SetRYAxisRange(0.0, 5.0);

			//MainPlot.Graph(3).SetLegendColor(Colors.Orange);
			//MainPlot.Graph(3).SetLegendLabel(this.FindResource("plot_subset_chamber_gas_flow").ToString());
			//MainPlot.Graph(3).SetRYAxisColor(Colors.Orange);
			//MainPlot.Graph(3).SetRYAxisLabel(this.FindResource("plot_yaxis_chamber_gas_flow").ToString());
			//MainPlot.Graph(3).SetRYAxisRange(0.0, 100.0);

			//MainPlot.RePlot();

			// Sub chart.
			//SubPlot.SetTitles(this.FindResource("plot_title_main2").ToString(), string.Empty);
			//SubPlot.SetXAxisLabel(this.FindResource("plot_xaxis_time").ToString());

			//SubPlot.ClearGraphs();
			//SubPlot.SetDataPoints(MAX_DATA_POINT);
			//SubPlot.AddGraph();
			//SubPlot.AddGraph();
			//SubPlot.AddGraph(true);
			//SubPlot.AddGraph(true);

			//SubPlot.Graph(0).SetLegendColor(Colors.Red);
			//SubPlot.Graph(0).SetLegendLabel(this.FindResource("plot_subset_chamber_vacuum").ToString());
			//SubPlot.Graph(0).SetYAxisColor(Colors.Red);
			//SubPlot.Graph(0).SetYAxisLabel(this.FindResource("plot_yaxis_chamber_vacuum").ToString());
			//SubPlot.Graph(0).SetYAxisRange(0.000001, 0.0002);
			//SubPlot.Graph(0).SetYAxisTickAndLine(0.000005, 0.000025);

			//SubPlot.Graph(1).SetLegendColor(Colors.Green);
			//SubPlot.Graph(1).SetLegendLabel(this.FindResource("plot_subset_chamber_temp").ToString());
			//SubPlot.Graph(1).SetYAxisColor(Colors.Green);
			//SubPlot.Graph(1).SetYAxisLabel(this.FindResource("plot_yaxis_chamber_temp").ToString());
			//SubPlot.Graph(1).SetYAxisRange(0.0, 200.0);

			//SubPlot.Graph(2).SetLegendColor(Colors.Blue);
			//SubPlot.Graph(2).SetLegendLabel(this.FindResource("plot_subset_gas1_flow").ToString());
			//SubPlot.Graph(2).SetRYAxisColor(Colors.Blue);
			//SubPlot.Graph(2).SetRYAxisLabel(this.FindResource("plot_yaxis_gas1_flow").ToString());
			//SubPlot.Graph(2).SetRYAxisRange(0.0, 100.0);

			//SubPlot.Graph(3).SetLegendColor(Colors.Orange);
			//SubPlot.Graph(3).SetLegendLabel(this.FindResource("plot_subset_gas2_flow").ToString());
			//SubPlot.Graph(3).SetRYAxisColor(Colors.Orange);
			//SubPlot.Graph(3).SetRYAxisLabel(this.FindResource("plot_yaxis_gas2_flow").ToString());
			//SubPlot.Graph(3).SetRYAxisRange(0.0, 100.0);

			//SubPlot.RePlot();

			ThickPlot.SetTitles(this.TryFindResource("plot_title_thick").ToString(), string.Empty);
			ThickPlot.PeColor.Text = Colors.Red;
			ThickPlot.PeFont.MainTitle.Bold = true;
			ThickPlot.SetXAxisLabel(string.Empty);
			ThickPlot.SetXAxisColor(Colors.Red);
			ThickPlot.PeLegend.SubsetsToLegend[0] = -1;
			ThickPlot.ClearGraphs();
			ThickPlot.SetDataPoints(MAX_DATA_POINT);
			ThickPlot.AddGraph(false, true);
			ThickPlot.AddGraph(false, true);
			ThickPlot.Graph(0).SetLegendColor(Colors.Red);
			ThickPlot.Graph(1).SetLegendColor(Colors.Orange);
			ThickPlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_deposit_thick").ToString());
			ThickPlot.Graph(0).SetYAxisColor(Colors.Red);
			ThickPlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_deposit_thick").ToString());
			if (Process != null && Process.dFinalThickness > 0)
			{
				ThickPlot.Graph(0).SetYAxisRange(0, Process.dFinalThickness * 1.1);
			}
			ThickPlot.RePlot();

			RatePlot.SetTitles(this.TryFindResource("plot_title_rate").ToString(), string.Empty);
			RatePlot.PeColor.Text = Colors.Red;
			RatePlot.PeFont.MainTitle.Bold = true;
			RatePlot.SetXAxisLabel(string.Empty);
			RatePlot.SetXAxisColor(Colors.Red);
			RatePlot.PeLegend.SubsetsToLegend[0] = -1;
			RatePlot.ClearGraphs();
			RatePlot.SetDataPoints(MAX_DATA_POINT);
			RatePlot.AddGraph(false, true);
			RatePlot.AddGraph(false, true);
			RatePlot.Graph(0).SetLegendColor(Colors.Red);
			RatePlot.Graph(1).SetLegendColor(Colors.Orange);
			RatePlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_deposit_rate").ToString());
			RatePlot.Graph(0).SetYAxisColor(Colors.Red);
			RatePlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_deposit_rate").ToString());
			if (Process != null && Process.dRate > 0)
			{
				RatePlot.Graph(0).SetYAxisRange(0, Process.dRate * 2);
			}
			RatePlot.RePlot();

			VacuumPlot.SetTitles(this.TryFindResource("plot_title_vacuum").ToString(), string.Empty);
			VacuumPlot.PeColor.Text = Colors.Green;
			VacuumPlot.PeFont.MainTitle.Bold = true;
			VacuumPlot.SetXAxisLabel(string.Empty);
			VacuumPlot.SetXAxisColor(Colors.Green);
			//VacuumPlot.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
			VacuumPlot.ClearGraphs();
			VacuumPlot.SetDataPoints(MAX_DATA_POINT);
			VacuumPlot.AddGraph(false, true, true);
			VacuumPlot.Graph(0).SetLegendColor(Colors.Green);
			VacuumPlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_chamber_vacuum").ToString());
			VacuumPlot.Graph(0).SetYAxisColor(Colors.Green);
			VacuumPlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_chamber_vacuum").ToString());
			VacuumPlot.Graph(0).SetYAxisRange(Math.Pow(10, -6), Math.Pow(10, -4));
			VacuumPlot.RePlot();

			GasPlot.SetTitles(this.TryFindResource("plot_title_gas").ToString(), string.Empty);
			GasPlot.PeColor.Text = Colors.Green;
			GasPlot.PeFont.MainTitle.Bold = true;
			GasPlot.SetXAxisLabel(string.Empty);
			GasPlot.SetXAxisColor(Colors.Green);
			GasPlot.ClearGraphs();
			GasPlot.SetDataPoints(MAX_DATA_POINT);
			GasPlot.AddGraph(false, true);
			GasPlot.Graph(0).SetLegendColor(Colors.Green);
			GasPlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_chamber_gas_flow").ToString());
			GasPlot.Graph(0).SetYAxisColor(Colors.Green);
			GasPlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_chamber_gas_flow").ToString());
			GasPlot.Graph(0).SetYAxisRange(0, 200);
			GasPlot.RePlot();

			PowerPlot.SetTitles(this.TryFindResource("plot_title_power").ToString(), string.Empty);
			PowerPlot.PeColor.Text = Colors.Blue;
			PowerPlot.PeFont.MainTitle.Bold = true;
			PowerPlot.SetXAxisLabel(string.Empty);
			PowerPlot.SetXAxisColor(Colors.Blue);
			PowerPlot.ClearGraphs();
			PowerPlot.SetDataPoints(MAX_DATA_POINT);
			PowerPlot.AddGraph(false, true);
			PowerPlot.Graph(0).SetLegendColor(Colors.Blue);
			PowerPlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_egun_power").ToString());
			PowerPlot.Graph(0).SetYAxisColor(Colors.Blue);
			PowerPlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_egun_power").ToString());
			if (Process != null && Process.dPW3 > 0)
			{
				PowerPlot.Graph(0).SetYAxisRange(0, Process.dPW3 * 2);
			}
			PowerPlot.RePlot();

			TempPlot.SetTitles(this.TryFindResource("plot_title_temp").ToString(), string.Empty);
			TempPlot.PeColor.Text = Colors.Blue;
			TempPlot.PeFont.MainTitle.Bold = true;
			TempPlot.SetXAxisLabel(string.Empty);
			TempPlot.SetXAxisColor(Colors.Blue);
			TempPlot.ClearGraphs();
			TempPlot.SetDataPoints(MAX_DATA_POINT);
			TempPlot.AddGraph(false, true);
			TempPlot.Graph(0).SetLegendColor(Colors.Blue);
			TempPlot.Graph(0).SetLegendLabel(this.TryFindResource("plot_subset_chamber_temp").ToString());
			TempPlot.Graph(0).SetYAxisColor(Colors.Blue);
			TempPlot.Graph(0).SetYAxisLabel(this.TryFindResource("plot_yaxis_chamber_temp").ToString());
			TempPlot.Graph(0).SetYAxisRange(0, 200);
			TempPlot.RePlot();

			iRateIndex = 0;
			dRateSamples = new double[2] { 0, 0 };
			iVacuumIndex = 0;
			dVacuumSamples = new double[2] { 0, 0 };
			dMinRate = dMaxRate = double.NegativeInfinity;
			dMinVacuum = dMaxVacuum = double.NegativeInfinity;
		}

		private void UITimerTask()
		{
			if (OpenContinueDialog)
			{
				if (WindowMap.ContainsKey("continue_dialog"))
				{
					WindowMap["continue_dialog"].Close();
				}

				ContinueDialog dialog = new ContinueDialog(this);
				WindowMap.Add("continue_dialog", dialog);
				bool? result = dialog.ShowDialog();

				if (result == true)
				{
					ActionList.Clear();
					InfoList.Items.Clear();
					InitText();
					InitPlot();
					GiveUp = false;

					Process = new DepositProcess(this, DepositFileName);
					Process.DeviceStateChange += HandleDeviceStateChange;
					Process.ProcessStateChange += HandleProcessStateChange;
					Process.ProcessActionChange += HandleProcessActionChange;
					Process.SetErrorHandler(HandleDeviceError);
					ProcessCurrentState = Process.ProcessCurrentState;
					ProcessCurrentAction = Process.ProcessCurrentAction;
					XtalCurrentState = Process.XtalCurrentState;
					PLCCurrentState = Process.PLCCurrentState;
					IonSrcCurrentState = Process.IonSrcCurrentState;

					VentDialog ventDialog = new VentDialog(Process);
					if (ventDialog.ShowDialog() == false)
					{
						Process = null;
						OpenContinueDialog = false;
						return;
					}

					Process.StartProcess(true, iStartLayer, dRemainThickness);
					iProcessPaused = 0;
					ProcessSkipped = false;
					ProcessStopped = false;
					ToggleButtonState();
					DepositStartMenu.IsEnabled = false;
					DepositRestartMenu.IsEnabled = false;
					TestPumpingCurveMenu.IsEnabled = false;
					TestPLCMenu.IsEnabled = false;
					TestXtalMenu.IsEnabled = false;
					TestIonSrcMenu.IsEnabled = false;
					InitPlot();
					PlotStopwatch.Restart();
					TimerManager.StartUITimer(UITimerID);
				}

				OpenContinueDialog = false;
				return;
			}
			if (Process == null)
			{
				lblStatus.Content = "Standby";
				lblStatus.Foreground = System.Windows.Media.Brushes.Green;
				DepositStartMenu.IsEnabled = true;
				DepositRestartMenu.IsEnabled = true;
				TestPumpingCurveMenu.IsEnabled = true;
				TestPLCMenu.IsEnabled = true;
				TestXtalMenu.IsEnabled = true;
				TestIonSrcMenu.IsEnabled = true;
				ProcessSkipped = false;
				ProcessStopped = false;
				ToggleButtonState();
				return;
			}
			ToggleButtonState();

#if !SIM
			if (PLCError == PLCLib.PLCErrorCode.ConnectError || PLCError == PLCLib.PLCErrorCode.DataError) //20240805 added by chiao
			{
				Alarm(this.TryFindResource("error_plc_connect").ToString());
				PLCError = PLCLib.PLCErrorCode.None;
			}
			else if (XtalError == XtalLib.XtalErrorCode.ConnectError) //20240805 restored by chiao
			{
				Alarm(this.TryFindResource("error_xtal_connect").ToString());
				XtalError = XtalLib.XtalErrorCode.None;
			}
			else if (IonSrcError == IonSrcLib.IonSrcErrorCode.ConnectError) //20240805 restored by chiao
			{
				Alarm(this.TryFindResource("error_ionsrc_connect").ToString());
				IonSrcError = IonSrcLib.IonSrcErrorCode.None;
			}
#endif

			if (Process.ProcessCurrentState == ProcessState.PreDeposit || Process.ProcessCurrentState == ProcessState.Deposit || Process.ProcessCurrentState == ProcessState.PostDeposit)
			{
				lblStatus.Content = "Running";
				lblStatus.Foreground = System.Windows.Media.Brushes.Magenta;
			}
			else
			{
				lblStatus.Content = "Standby";
				lblStatus.Foreground = System.Windows.Media.Brushes.Green;
			}

			if (Process.IsManualControlled)
			{
				btnLayerChangeMode.Content = this.FindResource("button_manual").ToString();
			}
			else
			{
				btnLayerChangeMode.Content = this.FindResource("button_auto").ToString();
			}

			if (Process.IsRateControlEnabled)
			{
				btnRateControl.Content = this.FindResource("button_auto").ToString();
			}
			else
			{
				btnRateControl.Content = this.FindResource("button_manual").ToString();
			}

			lblLayerNo.Content = this.FindResource("label_layer_info").ToString() + Process.iLastLayer + " / " + Process.iTotalLayer;
			lblLayerMethod.Content = this.FindResource("label_method").ToString() + Process.LayerMethod;
			lblMaterial.Content = this.FindResource("label_material").ToString() + Process.Material;
			lblCruciblePosition.Content = this.FindResource("label_crucible_position").ToString()
				+ Process.PLC.iCrucible2Position + " / " + Process.iCruciblePosition;
			if (Process.iO2Method == 0)
			{
				lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + "N/A";
				lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + "N/A";
			}
			else if (Process.iO2Method == 1 || Process.iO2Method == 3)
			{
				double vacuum = Process.dVacuumSet * Math.Pow(10, -5);
				lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + vacuum.ToString("0.0E+0");
				lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + "N/A";
			}
			else
			{
				lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + "N/A";
				lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + Process.dVacuumSet.ToString("0.0");
			}
			if (Process.PLC.dChamberVacuum == 0)
			{
				lblChamberVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + "N/A";
			}
			else
			{
				lblChamberVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0");
			}
			lblDepositSource.Content = this.FindResource("label_deposit_source").ToString() + Process.DepositSource;
			lblSweep.Content = this.FindResource("label_egun_sweep").ToString() + Process.iEGunNo + " / " + Process.iSweep;
			lblXtalLife.Content = this.FindResource("label_xtal_life").ToString() + Process.Xtal.dCurrentLife.ToString("0.0");
			lblXtalPosition.Content = this.FindResource("label_crystal_number").ToString() + Process.PLC.iCrystalNo;
			lblFinalThickness.Content = this.FindResource("label_thickness_sp").ToString() + Process.Xtal.dFinalThickness.ToString("0.0##");
			lblRateSet.Content = this.FindResource("label_rate_sp").ToString() + Process.dRate.ToString("0.0");
			lblPowerSet.Content = this.FindResource("label_power_sp").ToString() + (Process.dPowerSet * 100).ToString("000");


			lblXtalPosition.Content = this.FindResource("label_crystal_number").ToString() + Process.PLC.iCrystalNo;
			if (Process.PLC.iCrystalNo == 6)
				{
				// 只在第一次啟動時設置顏色和動畫
				if (!isBlinkAnimationStarted)
				{
					// 設定固定顏色
					lblXtalPosition.Background = Brushes.Yellow;
					lblXtalPosition.Foreground = Brushes.Red;
					// 啟動透明度動畫
					DoubleAnimation blinkAnimation = new DoubleAnimation
					{
						From = 1.0,          // 完全不透明
						To = 0.3,            // 半透明
						Duration = TimeSpan.FromSeconds(0.8),  // 漸變持續時間
						AutoReverse = true,  // 自動反向
						RepeatBehavior = RepeatBehavior.Forever  // 無限循環
					};
					lblXtalPosition.BeginAnimation(UIElement.OpacityProperty, blinkAnimation);
					isBlinkAnimationStarted = true;
				}
				// 之後的觸發只更新 Content，不重複設置顏色和動畫
			}
			else
			{
				// 停止動畫並恢復
				if (isBlinkAnimationStarted)
				{
					lblXtalPosition.BeginAnimation(UIElement.OpacityProperty, null);
					lblXtalPosition.Opacity = 1.0;
					lblXtalPosition.Background = Brushes.Transparent;
					lblXtalPosition.Foreground = Brushes.Black;
					isBlinkAnimationStarted = false;
				}
			}
			lblThickness.Content = this.FindResource("label_thickness_pv").ToString() + Process.Xtal.dCurrentThickness.ToString("0.0##");
			lblRate.Content = this.FindResource("label_rate_pv").ToString() + Process.Xtal.dCurrentRate.ToString("0.0");
			if (Process.LayerMethod == "S1BOAT" || Process.LayerMethod == "S2BOAT" || Process.LayerMethod == "S3BOAT" || Process.LayerMethod == "S4BOAT")
			{
				lblPower.Content = this.FindResource("label_power_pv").ToString() + (Process.dEGunPower * 100).ToString("000");
			}
			else
			{
				lblPower.Content = this.FindResource("label_power_pv").ToString() + Process.PLC.dEGun2EmiCurrent.ToString("000");
			}
			lblChamberGas.Content = this.FindResource("label_gas_flow_pv").ToString() + Process.PLC.dGasFlow.ToString("0.0");

			int layerTime = (int)Process.dDepositTime;
			//int totalTime = (int)Process.dTotalDepositTime;
			int totalTime = Process.PLC.iPumpTime;
			lblLayerDepositTime.Content = this.FindResource("label_layer_deposit_time").ToString()
				+ (layerTime / 60).ToString("00") + ":" + (layerTime % 60).ToString("00");
			lblTotalDepositTime.Content = this.FindResource("label_total_deposit_time").ToString()
				+ (totalTime / 60).ToString("00") + ":" + (totalTime % 60).ToString("00");

#if BIAS
            StatusText.Text = string.Format("IAD2.0 Voltage = {0}", Process.PLC.dBiasVoltage.ToString("0.0"));
#endif
			//SetErrorMessage(DeviceErrorCode, DeviceErrorMessage);

			if (DeviceErrorCode is ProcessErrorCode && DeviceErrorMessage != string.Empty)
			{
				Alarm(DeviceErrorMessage);
				DeviceErrorCode = ProcessErrorCode.None;
				DeviceErrorMessage = string.Empty;
			}
			// 20180110
			//else if (PLCError == PLCLib.PLCErrorCode.ConnectError)
			//{
			//    Alarm(this.TryFindResource("error_plc_connect").ToString());
			//    PLCError = PLCLib.PLCErrorCode.None;
			//}
			//else if (XtalError == XtalLib.XtalErrorCode.ConnectError)
			//{
			//    Alarm(this.TryFindResource("error_xtal_connect").ToString());
			//    XtalError = XtalLib.XtalErrorCode.None;
			//}
			//else if (IonSrcError == IonSrcLib.IonSrcErrorCode.ConnectError)
			//{
			//    Alarm(this.TryFindResource("error_ionsrc_connect").ToString());
			//    IonSrcError = IonSrcLib.IonSrcErrorCode.None;
			//}

			if (CloseAllWindow)
			{
				//20171208
				try
				{
					if (WindowMap.ContainsKey("check_pump_time"))
					{
						WindowMap["check_pump_time"].Close();
					}
					if (WindowMap.ContainsKey("check_xtal_life"))
					{
						WindowMap["check_xtal_life"].Close();
					}
					if (WindowMap.ContainsKey("check_vacuum"))
					{
						WindowMap["check_vacuum"].Close();
					}
					if (WindowMap.ContainsKey("egun_power"))
					{
						WindowMap["egun_power"].Close();
					}
					if (WindowMap.ContainsKey("ionsrc_config"))
					{
						WindowMap["ionsrc_config"].Close();
					}
					if (WindowMap.ContainsKey("ionsrc_delay"))
					{
						WindowMap["ionsrc_delay"].Close();
					}
				}
				catch (Exception ex)
				{
					VCUtils.Log("Fail to close window: " + ex.ToString(), DeviceType.AutoCoater);
				}
				finally
				{
					CloseAllWindow = false;
				}
			}
			if (OpenCheckPumpTime)
			{
				if (WindowMap.ContainsKey("check_pump_time"))
				{
					WindowMap["check_pump_time"].Close();
				}

				CheckPumpTime checker = new CheckPumpTime(Process);
				WindowMap.Add("check_pump_time", checker);
				checker.Show();
				OpenCheckPumpTime = false;
			}
			if (OpenCheckXtalLife)
			{
				if (WindowMap.ContainsKey("check_xtal_life"))
				{
					WindowMap["check_xtal_life"].Close();
				}

				CheckXtalLife life = new CheckXtalLife(this);
				WindowMap.Add("check_xtal_life", life);
				life.Show();
				OpenCheckXtalLife = false;
			}
			if (Process.IsVacuumControlEnabled && OpenVacuumControl)
			{
				if (WindowMap.ContainsKey("check_vacuum"))
				{
					WindowMap["check_vacuum"].Close();
				}

				CheckVacuum vacuum = new CheckVacuum(Process);
				WindowMap.Add("check_vacuum", vacuum);
				vacuum.Show();
				OpenVacuumControl = false;
			}
			if (OpenEGunPower && (Process.iEGunShutterNo == 2 || Process.iEGunShutterNo == 0 || Process.iEGunShutterNo == 1))
			{
				if (WindowMap.ContainsKey("egun_power"))
				{
					WindowMap["egun_power"].Close();
				}

				EGunPower egun = new EGunPower(Process);
				WindowMap.Add("egun_power", egun);
				egun.Show();
				OpenEGunPower = false;
			}
			if (OpenIonSrc && Process.iIonSrcNo != 0)
			{
				if (WindowMap.ContainsKey("ionsrc_config"))
				{
					WindowMap["ionsrc_config"].Close();
				}

				IonSrcDialog ionsrc = new IonSrcDialog(Process);
				WindowMap.Add("ionsrc_config", ionsrc);
				ionsrc.Show();
				OpenIonSrc = false;
			}
			if (OpenIonSrcDelay)
			{
				if (WindowMap.ContainsKey("ionsrc_delay"))
				{
					WindowMap["ionsrc_delay"].Close();
				}

				IonSrcDelay delay = new IonSrcDelay(Process);
				WindowMap.Add("ionsrc_delay", delay);
				delay.Show();
				OpenIonSrcDelay = false;
			}
			//if (ProcessStopped)
			//{
			//    if (!WindowMap.ContainsKey("give_up_dialog"))
			//    {
			//        GiveUpDialog dialog = new GiveUpDialog(this);
			//        WindowMap.Add("give_up_dialog", dialog);
			//        dialog.Show();
			//    }
			//}
			if (OpenFinishDialog)
			{
				if (WindowMap.ContainsKey("finish_dialog"))
				{
					WindowMap["finish_dialog"].Close();
				}
				if (WindowMap.ContainsKey("give_up_dialog"))
				{
					WindowMap["give_up_dialog"].Close();
				}

				FinishDialog dialog = new FinishDialog(Process.IsProcessStopped, Process.iTotalDepositTime);//Process.dTotalDepositTime);
				WindowMap.Add("finish_dialog", dialog);
				dialog.Show();
				OpenFinishDialog = false;
			}
			if (ResetChart)
			{
				InitPlot();

				ResetChart = false;
			}

			if (Process.ActionList.Count > InfoList.Items.Count)
			{
				for (int i = InfoList.Items.Count; i < Process.ActionList.Count; i++)
				{
					InfoList.Items.Insert(0, Process.ActionList[i]);
				}
			}

			if (ProcessCurrentState == ProcessState.Deposit)
			{
				UpdateMainChart();
				UpdateSubChart();
			}
			else if (ProcessCurrentState == ProcessState.Idle && PLCCurrentState == PLCLib.PLCState.Close
				&& XtalCurrentState == XtalLib.XtalState.Close && IonSrcCurrentState == IonSrcLib.IonSrcState.Close)
			{
				DepositStartMenu.IsEnabled = true;
				DepositRestartMenu.IsEnabled = true;
				TestPLCMenu.IsEnabled = true;
				TestXtalMenu.IsEnabled = true;
				TestIonSrcMenu.IsEnabled = true;
				Process = null;

				if (ProcessFinished != null)
				{
					ProcessFinished(this, EventArgs.Empty);
				}

				return;
			}
		}

		//private void UITimerHandler(object sender, EventArgs e)
		//{
		//    // Skip if another event handler is running.
		//    if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
		//    {
		//        return;
		//    }

		//    if (Process == null)
		//    {
		//        DepositStartMenu.IsEnabled = true;
		//        DepositRestartMenu.IsEnabled = true;
		//        TestPLCMenu.IsEnabled = true;
		//        TestXtalMenu.IsEnabled = true;
		//        TestIonSrcMenu.IsEnabled = true;
		//        iSyncPoint = 0;
		//        return;
		//    }

		//    if (Process.IsManualControlled)
		//    {
		//        btnLayerChangeMode.Content = this.FindResource("button_manual").ToString();
		//    }
		//    else
		//    {
		//        btnLayerChangeMode.Content = this.FindResource("button_auto").ToString();
		//    }

		//    if (Process.IsRateControlEnabled)
		//    {
		//        btnRateControl.Content = this.FindResource("button_auto").ToString();
		//    }
		//    else
		//    {
		//        btnRateControl.Content = this.FindResource("button_manual").ToString();
		//    }

		//    //if (Process.IsProcessStopped)
		//    //{
		//    //    lblLayerNo.Content = this.FindResource("label_layer_info").ToString() + Process.iLastLayer + " / " + Process.iTotalLayer;
		//    //}
		//    //else
		//    //{
		//    //    lblLayerNo.Content = this.FindResource("label_layer_info").ToString() + Process.iCurrentLayer + " / " + Process.iTotalLayer;
		//    //}
		//    lblLayerNo.Content = this.FindResource("label_layer_info").ToString() + Process.iLastLayer + " / " + Process.iTotalLayer;
		//    lblLayerMethod.Content = this.FindResource("label_method").ToString() + Process.LayerMethod;
		//    lblMaterial.Content = this.FindResource("label_material").ToString() + Process.Material;
		//    lblCruciblePosition.Content = this.FindResource("label_crucible_position").ToString() + Process.iCruciblePosition;
		//    if (Process.iO2Method == 0)
		//    {
		//        lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + "N/A";
		//        lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + "N/A";
		//    }
		//    else if (Process.iO2Method == 1 || Process.iO2Method == 3)
		//    {
		//        double vacuum = Process.dVacuumSet * Math.Pow(10, -5);
		//        lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + vacuum.ToString("0.0E+0");
		//        lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + "N/A";
		//    }
		//    else
		//    {
		//        lblChamberVacuumSet.Content = this.FindResource("label_vacuum_sp").ToString() + "N/A";
		//        lblChamberGasSet.Content = this.FindResource("label_gas_flow_sp").ToString() + Process.dVacuumSet.ToString("0.0");
		//    }
		//    if (Process.PLC.dChamberVacuum == 0)
		//    {
		//        lblChamberVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + "N/A";
		//    }
		//    else
		//    {
		//        lblChamberVacuum.Content = this.FindResource("label_vacuum_pv").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0");
		//    }
		//    lblDepositSource.Content = this.FindResource("label_deposit_source").ToString() + Process.DepositSource;
		//    lblSweep.Content = this.FindResource("label_egun_sweep").ToString() + Process.iEGunNo + " / " + Process.iSweep;
		//    lblXtalLife.Content = this.FindResource("label_xtal_life").ToString() + Process.Xtal.dCurrentLife.ToString("0.0");
		//    lblXtalPosition.Content = this.FindResource("label_crystal_number").ToString() + Process.PLC.iCrystalNo;
		//    lblFinalThickness.Content = this.FindResource("label_thickness_sp").ToString() + Process.dFinalThickness.ToString("0.0##");
		//    lblRateSet.Content = this.FindResource("label_rate_sp").ToString() + Process.dRate.ToString("0.0");
		//    lblPowerSet.Content = this.FindResource("label_power_sp").ToString() + (Process.dPowerSet * 100).ToString("000");

		//    lblThickness.Content = this.FindResource("label_thickness_pv").ToString() + Process.Xtal.dCurrentThickness.ToString("0.0##");
		//    lblRate.Content = this.FindResource("label_rate_pv").ToString() + Process.Xtal.dCurrentRate.ToString("0.0");
		//    lblPower.Content = this.FindResource("label_power_pv").ToString() + Process.PLC.dEGun2EmiCurrent.ToString("000");
		//    lblChamberGas.Content = this.FindResource("label_gas_flow_pv").ToString() + Process.PLC.dGasFlow.ToString("0.0");

		//    //lblRateFactor.Content = "Factor: " + Process.dRateFactor;

		//    int layerTime = (int)Process.dDepositTime;
		//    int totalTime = (int)Process.dTotalDepositTime;
		//    lblLayerDepositTime.Content = this.FindResource("label_layer_deposit_time").ToString()
		//        + (layerTime / 60).ToString("00") + ":" + (layerTime % 60).ToString("00");
		//    //lblTotalDepositTime.Content = this.FindResource("label_total_deposit_time").ToString()
		//    //    + (totalTime / 60).ToString("00") + ":" + (totalTime % 60).ToString("00");
		//    lblTotalDepositTime.Content = this.FindResource("label_total_deposit_time").ToString()
		//        + Process.PLC.iPumpTime;

		//    //MainPlot.Graph(0).SetLegendLabel(this.FindResource("plot_subset_deposit_thick").ToString() + Process.Xtal.dCurrentThickness.ToString("0.0##"));
		//    //MainPlot.Graph(1).SetLegendLabel(this.FindResource("plot_subset_deposit_rate").ToString() + Process.Xtal.dCurrentRate.ToString("0.0"));
		//    //MainPlot.Graph(2).SetLegendLabel(this.FindResource("plot_subset_egun_power").ToString() + Process.dEGunPower.ToString("0.0#"));
		//    //MainPlot.Graph(3).SetLegendLabel(this.FindResource("plot_subset_chamber_gas_flow").ToString() + Process.PLC.dGasFlow.ToString("0.0"));
		//    //MainPlot.RePlot();

		//    //SubPlot.Graph(0).SetLegendLabel(this.FindResource("plot_subset_chamber_vacuum").ToString() + Process.PLC.dChamberVacuum.ToString("0.0E+0"));
		//    //SubPlot.Graph(1).SetLegendLabel(this.FindResource("plot_subset_chamber_temp").ToString() + Process.PLC.dHeaterTemp.ToString("0.0"));
		//    //SubPlot.Graph(2).SetLegendLabel(this.FindResource("plot_subset_gas1_flow").ToString() + Process.IonSrc.dGas1Flow.ToString("0.0"));
		//    //SubPlot.Graph(3).SetLegendLabel(this.FindResource("plot_subset_gas2_flow").ToString() + Process.IonSrc.dGas2Flow.ToString("0.0"));
		//    //SubPlot.RePlot();

		//    //StringBuilder state = new StringBuilder();
		//    //state.Append(ProcessCurrentState + Environment.NewLine);
		//    //state.Append("PLC: " + PLCCurrentState + Environment.NewLine);
		//    //state.Append("Xtal: " + XtalCurrentState + Environment.NewLine);
		//    //state.Append("IonSrc: " + IonSrcCurrentState + Environment.NewLine);
		//    //long id = TimerManager.GetLastTimerID();
		//    //for (long i = 1; i <= id; i++)
		//    //{
		//    //    if (TimerManager.GetTimerTag(i) == null)
		//    //    {
		//    //        continue;
		//    //    }
		//    //    state.Append(i.ToString("00") + ": " + TimerManager.GetTimerState(i)
		//    //        + "\t" + TimerManager.GetTimerTag(i) + Environment.NewLine);
		//    //}
		//    //InfoBox.Text = state.ToString();

		//    SetErrorMessage(DeviceErrorCode, DeviceErrorMessage);

		//    if (DeviceErrorCode is ProcessErrorCode && DeviceErrorMessage != string.Empty)
		//    {
		//        Alarm(DeviceErrorMessage);
		//        DeviceErrorCode = ProcessErrorCode.None;
		//        DeviceErrorMessage = string.Empty;
		//    }

		//    if (CloseAllWindow)
		//    {
		//        //20171208
		//        try
		//        {
		//            if (WindowMap.ContainsKey("check_pump_time"))
		//            {
		//                WindowMap["check_pump_time"].Close();
		//            }
		//            if (WindowMap.ContainsKey("check_xtal_life"))
		//            {
		//                WindowMap["check_xtal_life"].Close();
		//            }
		//            if (WindowMap.ContainsKey("check_vacuum"))
		//            {
		//                WindowMap["check_vacuum"].Close();
		//            }
		//            if (WindowMap.ContainsKey("egun_power"))
		//            {
		//                WindowMap["egun_power"].Close();
		//            }
		//            if (WindowMap.ContainsKey("ionsrc_config"))
		//            {
		//                WindowMap["ionsrc_config"].Close();
		//            }
		//        }
		//        catch (Exception ex)
		//        {
		//            VCUtils.Log("Fail to close: " + ex.ToString(), DeviceType.AutoCoater);
		//        }
		//        finally
		//        {
		//            CloseAllWindow = false;
		//        }
		//    }
		//    if (OpenCheckPumpTime)
		//    {
		//        if (WindowMap.ContainsKey("check_pump_time"))
		//        {
		//            WindowMap["check_pump_time"].Close();
		//        }

		//        CheckPumpTime checker = new CheckPumpTime(Process);
		//        WindowMap.Add("check_pump_time", checker);
		//        checker.Show();
		//        OpenCheckPumpTime = false;
		//    }
		//    if (OpenCheckXtalLife)
		//    {
		//        if (WindowMap.ContainsKey("check_xtal_life"))
		//        {
		//            WindowMap["check_xtal_life"].Close();
		//        }

		//        CheckXtalLife life = new CheckXtalLife(this);
		//        WindowMap.Add("check_xtal_life", life);
		//        life.Show();
		//        OpenCheckXtalLife = false;
		//    }
		//    if (Process.IsVacuumControlEnabled && OpenVacuumControl)
		//    {
		//        if (WindowMap.ContainsKey("check_vacuum"))
		//        {
		//            WindowMap["check_vacuum"].Close();
		//        }

		//        CheckVacuum vacuum = new CheckVacuum(Process);
		//        WindowMap.Add("check_vacuum", vacuum);
		//        vacuum.Show();
		//        OpenVacuumControl = false;
		//    }
		//    if (OpenEGunPower && (Process.iEGunShutterNo == 2 || Process.iEGunShutterNo == 0 || Process.iEGunShutterNo == 1))
		//    {
		//        if (WindowMap.ContainsKey("egun_power"))
		//        {
		//            WindowMap["egun_power"].Close();
		//        }

		//        EGunPower egun = new EGunPower(Process);
		//        WindowMap.Add("egun_power", egun);
		//        egun.Show();
		//        OpenEGunPower = false;
		//    }
		//    if (OpenIonSrc && Process.iIonSrcNo != 0)
		//    {
		//        if (WindowMap.ContainsKey("ionsrc_config"))
		//        {
		//            WindowMap["ionsrc_config"].Close();
		//        }

		//        IonSrcDialog ionsrc = new IonSrcDialog(Process);
		//        WindowMap.Add("ionsrc_config", ionsrc);
		//        ionsrc.Show();
		//        OpenIonSrc = false;
		//    }
		//    if (OpenFinishDialog)
		//    {
		//        if (WindowMap.ContainsKey("finish_dialog"))
		//        {
		//            WindowMap["finish_dialog"].Close();
		//        }

		//        FinishDialog dialog = new FinishDialog(Process.IsProcessStopped, Process.dTotalDepositTime);
		//        WindowMap.Add("finish_dialog", dialog);
		//        dialog.Show();
		//        OpenFinishDialog = false;
		//    }
		//    if (ResetChart)
		//    {
		//        InitPlot();
		//        //for (int i = 0; i < ThickPlot.PeGrid.Configure.ManualMaxX; i++)
		//        //{
		//        //    ThickPlot.Graph(1).AddData(i, Process.dFinalThickness);
		//        //}
		//        //ThickPlot.RePlot();

		//        //for (int i = 0; i < RatePlot.PeGrid.Configure.ManualMaxX; i++)
		//        //{
		//        //    RatePlot.Graph(1).AddData(i, Process.dRate);
		//        //}
		//        //RatePlot.RePlot();

		//        ResetChart = false;
		//    }

		//    //if (ActionList.Count > 0 && ProcessCurrentAction != ActionList[0])
		//    //{
		//    //    ProcessCurrentAction = ActionList[0];
		//    //    InfoList.Items.Clear();
		//    //    foreach (ProcessAction action in ActionList)
		//    //    {
		//    //        TreeViewItem item = new TreeViewItem();
		//    //        item.Header = action.GetActionName();
		//    //        InfoList.Items.Add(item);
		//    //    }
		//    //}

		//    if (Process.ActionList.Count > InfoList.Items.Count)
		//    {
		//        for (int i = InfoList.Items.Count; i < Process.ActionList.Count; i++)
		//        {
		//            InfoList.Items.Insert(0, Process.ActionList[i]);
		//        }
		//    }

		//    if (ProcessCurrentState == ProcessState.Deposit)
		//    {
		//        UpdateMainChart();
		//        UpdateSubChart();
		//    }
		//    else if (ProcessCurrentState == ProcessState.Idle && PLCCurrentState == PLCLib.PLCState.Close
		//        && XtalCurrentState == XtalLib.XtalState.Close && IonSrcCurrentState == IonSrcLib.IonSrcState.Close)
		//    {
		//        //UITimer.IsEnabled = false;
		//        DepositStartMenu.IsEnabled = true;
		//        DepositRestartMenu.IsEnabled = true;
		//        TestPLCMenu.IsEnabled = true;
		//        TestXtalMenu.IsEnabled = true;
		//        TestIonSrcMenu.IsEnabled = true;
		//        Process = null;
		//        iSyncPoint = 0;
		//        return;
		//    }

		//    iSyncPoint = 0;
		//}
		double simuThick = 0;
		private void UpdateMainChart()
		{
			//MainPlot.Graph(0).AddData(Process.dDepositTime, Process.Xtal.dCurrentThickness);
			//if (iRateIndex == 0)
			//{
			//    dRateSamples[iRateIndex++] = Process.Xtal.dCurrentRate;
			//}
			//else if (iRateIndex == 1)
			//{
			//    dRateSamples[iRateIndex] = Process.Xtal.dCurrentRate;
			//    double rate = (dRateSamples[0] + dRateSamples[1]) / 2;
			//    MainPlot.Graph(1).AddData(Process.dDepositTime, rate);
			//    iRateIndex = 0;
			//}
			//else
			//{
			//    iRateIndex = 0;
			//}
			//MainPlot.Graph(2).AddData(Process.dDepositTime, Process.dEGunPowerUpdate);
			//MainPlot.Graph(3).AddData(Process.dDepositTime, Process.PLC.dGasFlow);
			//MainPlot.RePlot();

			double thick = Process.Xtal.dCurrentThickness >= 0 ? Process.Xtal.dCurrentThickness : 0;
			//double simuThick = Process.dDepositTime + 0.01;
			ThickPlot.Graph(0).AddData(Process.dDepositTime, thick);
			ThickPlot.Graph(1).AddData(Process.dDepositTime, Process.dFinalThickness);

			if (iRateIndex == 0)
			{
				dRateSamples[iRateIndex++] = Process.Xtal.dCurrentRate; ;
			}
			else if (iRateIndex == 1)
			{
				dRateSamples[iRateIndex] = Process.Xtal.dCurrentRate;

				if (Process.dDepositTime >= 5)
				{
					if (double.IsNegativeInfinity(dMinRate) || dMinRate > Process.Xtal.dCurrentRate)
					{
						dMinRate = Process.Xtal.dCurrentRate;
					}
					if (double.IsNegativeInfinity(dMaxRate) || dMaxRate < Process.Xtal.dCurrentRate)
					{
						dMaxRate = Process.Xtal.dCurrentRate;
					}

					if (dMinRate == dMaxRate)
					{
						if (dMaxRate > 0)
						{
							RatePlot.PeGrid.Configure.ManualMaxY = dMaxRate * 2;
						}
					}
					else
					{
						//double max = Math.Max((dMaxRate - dMinRate) * 2, dMaxRate * 2);
						//RatePlot.PeGrid.Configure.ManualMaxY = max <= 50 ? max : 50;
						double max = dMaxRate + (dMaxRate - dMinRate) * 3;
						//double min = dMinRate - (dMaxRate - dMinRate) * 3;
						RatePlot.PeGrid.Configure.ManualMaxY = Math.Max(max, Process.dRate * 2);
						//RatePlot.PeGrid.Configure.ManualMinY = Math.Min(min, 0);
					}
				}

				iRateIndex = 0;
			}
			double rate = 0;
			if (dRateSamples[0] * dRateSamples[1] == 0)
			{
				rate = dRateSamples[0];
			}
			else
			{
				rate = (dRateSamples[0] + dRateSamples[1]) / 2;
			}
			RatePlot.Graph(0).AddData(Process.dDepositTime, rate);
			RatePlot.Graph(1).AddData(Process.dDepositTime, Process.dRate);

			if (iVacuumIndex == 0)
			{
				dVacuumSamples[iVacuumIndex++] = Process.PLC.dChamberVacuum;
			}
			else if (iVacuumIndex == 1)
			{
				dVacuumSamples[iVacuumIndex] = Process.PLC.dChamberVacuum;
				//double vacuum = (dVacuumSamples[0] + dVacuumSamples[1]) / 2;
				if (Process.dDepositTime >= 5)
				{
					if (double.IsNegativeInfinity(dMinVacuum) || dMinVacuum > Process.PLC.dChamberVacuum)
					{
						dMinVacuum = Process.PLC.dChamberVacuum;
					}
					if (double.IsNegativeInfinity(dMaxVacuum) || dMaxVacuum < Process.PLC.dChamberVacuum)
					{
						dMaxVacuum = Process.PLC.dChamberVacuum;
					}

					if (dMinVacuum == dMaxVacuum)
					{
						if (dMaxVacuum > 0)
						{
							RatePlot.PeGrid.Configure.ManualMaxY = dMaxVacuum * 2;
						}
					}
					else
					{
						double max = Math.Max((dMaxVacuum - dMinVacuum) * 5, dMaxVacuum * 2);
						VacuumPlot.PeGrid.Configure.ManualMaxY = max <= (5 * Math.Pow(10, -4)) ? max : (5 * Math.Pow(10, -4));
					}
				}
				//VacuumPlot.Graph(0).AddData(Process.dDepositTime, vacuum);
				iVacuumIndex = 0;
			}
			double vacuum = 0;
			if (dVacuumSamples[0] * dVacuumSamples[1] == 0)
			{
				vacuum = dVacuumSamples[0];
			}
			else
			{
				vacuum = (dVacuumSamples[0] + dVacuumSamples[1]) / 2;
			}
			VacuumPlot.Graph(0).AddData(Process.dDepositTime, vacuum);
			//VacuumPlot.Graph(0).AddData(Process.dDepositTime, Process.PLC.dChamberVacuum);
			double gas = Process.PLC.dGasFlow >= 0 ? Process.PLC.dGasFlow : 0;
			GasPlot.Graph(0).AddData(Process.dDepositTime, gas);
			if (Process.LayerMethod == "S1BOAT" || Process.LayerMethod == "S2BOAT" || Process.LayerMethod == "S3BOAT" || Process.LayerMethod == "S4BOAT")
			{
				PowerPlot.Graph(0).AddData(Process.dDepositTime, Process.dEGunPower);
			}
			else
			{
				PowerPlot.Graph(0).AddData(Process.dDepositTime, Process.PLC.dEGun2EmiCurrent / 100.0);
			}
			TempPlot.Graph(0).AddData(Process.dDepositTime, Process.PLC.dHeaterTemp);
			ThickPlot.RePlot();
			RatePlot.RePlot();
			PowerPlot.RePlot();
			GasPlot.RePlot();
			VacuumPlot.RePlot();
			TempPlot.RePlot();
		}

		private void UpdateSubChart()
		{
			//SubPlot.Graph(0).AddData(Process.dDepositTime, Process.PLC.dChamberVacuum);
			//SubPlot.Graph(1).AddData(Process.dDepositTime, Process.PLC.dHeaterTemp);
			//SubPlot.Graph(2).AddData(Process.dDepositTime, Process.IonSrc.dGas1Flow);
			//SubPlot.Graph(3).AddData(Process.dDepositTime, Process.IonSrc.dGas2Flow);
			//SubPlot.RePlot();
		}

		//private void FileNewMenu_Click(object sender, RoutedEventArgs e)
		//{
		//    //
		//}

		private void FileOpenMenu_Click(object sender, RoutedEventArgs e)
		{
			// 開啟製程檔，支援 .txt 和 .tfc 檔案格式 - 20250105 by Brian
			OpenFileDialog dialog = new OpenFileDialog();
			dialog.Filter = "製程檔 (*.txt;*.tfc)|*.txt;*.tfc|txt files (*.txt)|*.txt|tfc files (*.tfc)|*.tfc";
			dialog.InitialDirectory = Resource.PROCESS_DIR;
			dialog.RestoreDirectory = true;
			if (dialog.ShowDialog() == true)
			{
				string selectedFile = dialog.FileName;
				string fileExtension = System.IO.Path.GetExtension(selectedFile);

				// 判斷檔案類型並使用對應的處理方式 - 20250105 by Brian
				if (fileExtension.Equals(".tfc", StringComparison.OrdinalIgnoreCase))
				{
					// .tfc 檔案：呼叫 FileConvertManager 進行轉換 - 20250105 by Brian
					string processedFilePath = FileConvertManager.OpenAndConvertProcessFile(selectedFile);

					if (!string.IsNullOrEmpty(processedFilePath))
					{
						this.Title = DepositFileName = processedFilePath;
					}
				}
				else
				{
					// .txt 檔案：直接使用原有邏輯 - 20250105 by Brian
					this.Title = DepositFileName = selectedFile;
				}
			}
		}

		private void FileOpenLog_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("log_graph"))
			{
				WindowMap["log_graph"].Focus();
				return;
			}

			LogGraph log = new LogGraph();
			WindowMap.Add("log_graph", log);
			log.Show();
		}

		private void FilePortMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("comport_setting"))
			{
				WindowMap["comport_setting"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			ComPort port = new ComPort();
			WindowMap.Add("comport_setting", port);
			port.Show();
		}

		private void FilePasswordMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("password_editor"))
			{
				WindowMap["password_editor"].Focus();
				return;
			}

			PasswordEditor password = new PasswordEditor(PASSWORD_FILE, CONFIG_DELIMITER);
			WindowMap.Add("password_editor", password);
			password.Show();
		}

		//private void FileCloseMenu_Click(object sender, RoutedEventArgs e)
		//{
		//    DepositFileName = string.Empty;
		//}

		private void FileExitMenu_Click(object sender, RoutedEventArgs e)
		{
			MessageBoxResult result = MessageBoxResult.Yes;
			if (Process != null)
			{
				result = MessageBox.Show(this.TryFindResource("info_exit_confirm").ToString(), string.Empty,
					MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
			}

			if (result == MessageBoxResult.Yes)
			{
				System.Diagnostics.Process.GetCurrentProcess().Kill();
			}
		}

		private void DepositStartMenu_Click(object sender, RoutedEventArgs e)
		{
			ActionList.Clear();
			InfoList.Items.Clear();
			InitText();
			InitPlot();
			GiveUp = false;
			IsAlarmTriggered = false;

			if (Process == null || Process.ProcessCurrentState == ProcessState.Idle)
			{
				if (DepositFileName == string.Empty)
				{
					MessageBox.Show(this.FindResource("info_choose_process_file").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
					return;
				}
				Process = new DepositProcess(this, DepositFileName);
				Process.DeviceStateChange += HandleDeviceStateChange;
				Process.ProcessStateChange += HandleProcessStateChange;
				Process.ProcessActionChange += HandleProcessActionChange;
				Process.SetErrorHandler(HandleDeviceError);
				ProcessCurrentState = Process.ProcessCurrentState;
				ProcessCurrentAction = Process.ProcessCurrentAction;
				XtalCurrentState = Process.XtalCurrentState;
				PLCCurrentState = Process.PLCCurrentState;
				IonSrcCurrentState = Process.IonSrcCurrentState;
			}

			ProcessFileConfirmDialog confirmDialog = new ProcessFileConfirmDialog(DepositFileName);
			if (confirmDialog.ShowDialog() != true)
			{
				Process = null;
				return;
			}

			VentDialog ventDialog = new VentDialog(Process);
			bool? result = null;
			//if ((result = ventDialog.ShowDialog()) == true)
			//{
			//    Process.IsAutoVent = true;
			//}
			//else if (result == false)
			//{
			//    Process.IsAutoVent = false;
			//}
			//else
			//{
			//    Process = null;
			//    return;
			//}
			if ((result = ventDialog.ShowDialog()) == false)
			{
				Process = null;
				return;
			}

			Process.StartProcess(false, 1, 0);
			iProcessPaused = 0;
			ProcessSkipped = false;
			ProcessStopped = false;
			ToggleButtonState();
			DepositStartMenu.IsEnabled = false;
			DepositRestartMenu.IsEnabled = false;
			TestPumpingCurveMenu.IsEnabled = false;
			TestPLCMenu.IsEnabled = false;
			TestXtalMenu.IsEnabled = false;
			TestIonSrcMenu.IsEnabled = false;
			InitPlot();

			PlotStopwatch.Restart();

			//if (!UITimer.IsEnabled)
			//{
			//    iSyncPoint = 0;
			//    UITimer.Start();
			//}
#if !SIM
			if (PLCError == PLCLib.PLCErrorCode.ConnectError || PLCError == PLCLib.PLCErrorCode.DataError) //20240805 added by chiao
			{
				Alarm(this.TryFindResource("error_plc_connect").ToString());
				PLCError = PLCLib.PLCErrorCode.None;
			}
#endif
			TimerManager.StartUITimer(UITimerID);
		}

		private void DepositRestartMenu_Click(object sender, RoutedEventArgs e)
		{
			DepositRestartDialog restartDialog = new DepositRestartDialog(this);
			if (restartDialog.ShowDialog() == true)
			{
				ActionList.Clear();
				InfoList.Items.Clear();
				InitText();
				InitPlot();
				GiveUp = false;
				IsAlarmTriggered = false;

				if (Process == null || Process.ProcessCurrentState == ProcessState.Idle)
				{
					if (DepositFileName == string.Empty)
					{
						MessageBox.Show(this.FindResource("info_choose_process_file").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
						return;
					}
					Process = new DepositProcess(this, DepositFileName);
					Process.DeviceStateChange += HandleDeviceStateChange;
					Process.ProcessStateChange += HandleProcessStateChange;
					Process.ProcessActionChange += HandleProcessActionChange;
					Process.SetErrorHandler(HandleDeviceError);
					ProcessCurrentState = Process.ProcessCurrentState;
					ProcessCurrentAction = Process.ProcessCurrentAction;
					XtalCurrentState = Process.XtalCurrentState;
					PLCCurrentState = Process.PLCCurrentState;
					IonSrcCurrentState = Process.IonSrcCurrentState;
				}

				VentDialog ventDialog = new VentDialog(Process);
				bool? result = null;
				//if ((result = ventDialog.ShowDialog()) == true)
				//{
				//    Process.IsAutoVent = true;
				//}
				//else if (result == false)
				//{
				//    Process.IsAutoVent = false;
				//}
				//else
				//{
				//    Process = null;
				//    return;
				//}
				if ((result = ventDialog.ShowDialog()) == false)
				{
					Process = null;
					return;
				}

				Process.StartProcess(true, iStartLayer, dRemainThickness);
				iProcessPaused = 0;
				ProcessSkipped = false;
				ProcessStopped = false;
				ToggleButtonState();
				DepositStartMenu.IsEnabled = false;
				DepositRestartMenu.IsEnabled = false;
				TestPumpingCurveMenu.IsEnabled = false;
				TestPLCMenu.IsEnabled = false;
				TestXtalMenu.IsEnabled = false;
				TestIonSrcMenu.IsEnabled = false;
				InitPlot();

				PlotStopwatch.Restart();

				//if (!UITimer.IsEnabled)
				//{
				//    iSyncPoint = 0;
				//    UITimer.Start();
				//}
				TimerManager.StartUITimer(UITimerID);
			}
		}

		private void DepositSkipMenu_Click(object sender, RoutedEventArgs e)
		{
			if (Interlocked.CompareExchange(ref iProcessPaused, 1, 0) != 0)
			{
				return;
			}
			if (ProcessSkipped || Process == null)
			{
				Interlocked.Decrement(ref iProcessPaused);
				return;
			}

			ProcessSkipped = true;
			ToggleButtonState();

			if (Process != null)
			{
				Process.SkipProcess();
			}

			Interlocked.Decrement(ref iProcessPaused);
		}

		private void DepositStopMenu_Click(object sender, RoutedEventArgs e)
		{
			if (Interlocked.CompareExchange(ref iProcessPaused, 1, 0) != 0)
			{
				return;
			}
			if (ProcessStopped || Process == null)
			{
				Interlocked.Decrement(ref iProcessPaused);
				return;
			}

			ProcessStopped = true;
			ToggleButtonState();

			if (Process != null)
			{
				Process.StopProcess();
				//GiveUp = true;
			}

			Interlocked.Decrement(ref iProcessPaused);
		}

		private void EditConfigMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("config_editor"))
			{
				WindowMap["config_editor"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			ConfigEditor editor = new ConfigEditor(this);
			WindowMap.Add("config_editor", editor);
			editor.Show();
		}

		private void EditProcessMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("process_editor"))
			{
				WindowMap["process_editor"].Focus();
				return;
			}

			ProcessEditor editor = new ProcessEditor(this);
			WindowMap.Add("process_editor", editor);
			editor.Show();
		}
		private void EditXTC3Menu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("xtc3_editor"))
			{
				WindowMap["xtc3_editor"].Focus();
				return;
			}

			XTC3Editor editor = new XTC3Editor(this);
			WindowMap.Add("xtc3_editor", editor);
			editor.Show();
		}
		private void EditEGunMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("egun_editor"))
			{
				WindowMap["egun_editor"].Focus();
				return;
			}

			EGunEditor editor = new EGunEditor(this);
			WindowMap.Add("egun_editor", editor);
			editor.Show();
		}

		private void EditIonSrcMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("ionsrc_editor"))
			{
				WindowMap["ionsrc_editor"].Focus();
				return;
			}

			IonSrcEditor editor = new IonSrcEditor(this);
			WindowMap.Add("ionsrc_editor", editor);
			editor.Show();
		}

		private void EditMaterialMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("material_editor"))
			{
				WindowMap["material_editor"].Focus();
				return;
			}

			MaterialEditor editor = new MaterialEditor();
			WindowMap.Add("material_editor", editor);
			editor.Show();
		}

		private void TestXtalMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("xtal_test"))
			{
				WindowMap["xtal_test"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			XtalTest xtal = new XtalTest();
			WindowMap.Add("xtal_test", xtal);
			xtal.ShowDialog();
		}
		private void TestXtalDetectionMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("xtal_detection"))
			{
				WindowMap["xtal_detection"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			XtalDetection detection = new XtalDetection();
			WindowMap.Add("xtal_detection", detection);
			detection.ShowDialog();
		}

		private void TestPumpingCurveMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("pumping_curve_test"))
			{
				WindowMap["pumping_curve_test"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			PumpingCurve pp = new PumpingCurve();
			WindowMap.Add("pumping_curve_test", pp);
			pp.ShowDialog();
		}
		private void TestPLCMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("plc_test"))
			{
				WindowMap["plc_test"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			PLCTest plc = new PLCTest();
			WindowMap.Add("plc_test", plc);
			plc.ShowDialog();
		}

		private void TestIonSrcMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("ionsrc_test"))
			{
				WindowMap["ionsrc_test"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			IonSrcTest ionsrc = new IonSrcTest();
			WindowMap.Add("ionsrc_test", ionsrc);
			ionsrc.ShowDialog();
		}

		private void btnNextLayer_Click(object sender, RoutedEventArgs e)
		{
			if (Interlocked.CompareExchange(ref iProcessPaused, 1, 0) != 0)
			{
				return;
			}
			if (ProcessSkipped || Process == null)
			{
				Interlocked.Decrement(ref iProcessPaused);
				return;
			}

			ProcessSkipped = true;
			ToggleButtonState();

			if (Process != null)
			{
				Process.SkipProcess();
			}

			Interlocked.Decrement(ref iProcessPaused);
		}
		private void SweepCalibrationMenu_Click(object sender, RoutedEventArgs e)
		{
			if (WindowMap.ContainsKey("sweep_calibration"))
			{
				WindowMap["sweep_calibration"].Focus();
				return;
			}

			PasswordDialog dialog = new PasswordDialog(MainWindow.PASSWORD_FILE, MainWindow.CONFIG_DELIMITER);
			bool? result;
			if ((result = dialog.ShowDialog()) != true)
			{
				return;
			}

			SweepCal calibration = new SweepCal();
			WindowMap.Add("sweep_calibration", calibration);
			calibration.ShowDialog();
		}



		private void btnPause_Click(object sender, RoutedEventArgs e)
		{
			//
		}

		private void btnStop_Click(object sender, RoutedEventArgs e)
		{
			if (Interlocked.CompareExchange(ref iProcessPaused, 1, 0) != 0)
			{
				return;
			}
			if (ProcessStopped || Process == null)
			{
				Interlocked.Decrement(ref iProcessPaused);
				return;
			}

			ProcessStopped = true;
			ToggleButtonState();

			if (Process != null)
			{
				Process.StopProcess();
				//GiveUp = true;
			}

			Interlocked.Decrement(ref iProcessPaused);
		}

		private void btnIncreaseO2_Click(object sender, RoutedEventArgs e)
		{
			if (ProcessCurrentState == ProcessState.Deposit)
			{
				Process.IncreaseO2();
			}
		}

		private void btnDecreaseO2_Click(object sender, RoutedEventArgs e)
		{
			if (ProcessCurrentState == ProcessState.Deposit)
			{
				Process.DecreaseO2();
			}
		}

		private void btnIncreasePower_Click(object sender, RoutedEventArgs e)
		{
			if (ProcessCurrentState == ProcessState.Deposit)
			{
				Process.IncreasePower();
			}
		}

		private void btnDecreasePower_Click(object sender, RoutedEventArgs e)
		{
			if (ProcessCurrentState == ProcessState.Deposit)
			{
				Process.DecreasePower();
			}
		}

		private void btnRateControl_Click(object sender, RoutedEventArgs e)
		{
			if (Process == null)
			{
				return;
			}

			if (btnRateControl.Content.ToString() == this.FindResource("button_auto").ToString())
			{
				Process.IsRateControlEnabled = false;
				btnRateControl.Content = this.FindResource("button_manual").ToString();
			}
			else if (btnRateControl.Content.ToString() == this.FindResource("button_manual").ToString())
			{
				Process.IsRateControlEnabled = true;
				btnRateControl.Content = this.FindResource("button_auto").ToString();
			}
		}

		private void btnLayerChangeMode_Click(object sender, RoutedEventArgs e)
		{
			if (Process == null)
			{
				return;
			}

			if (btnLayerChangeMode.Content.ToString() == this.FindResource("button_auto").ToString())
			{
				Process.IsManualControlled = true;
				btnLayerChangeMode.Content = this.FindResource("button_manual").ToString();
			}
			else if (btnLayerChangeMode.Content.ToString() == this.FindResource("button_manual").ToString())
			{
				Process.IsManualControlled = false;
				btnLayerChangeMode.Content = this.FindResource("button_auto").ToString();
			}
		}

		//private void cbControlMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
		//{
		//    if (Process == null)
		//    {
		//        return;
		//    }

		//    if (cbLayerChangeMode.SelectedIndex == 0)
		//    {
		//        Process.IsManualControlled = false;
		//    }
		//    else if (cbLayerChangeMode.SelectedIndex == 1)
		//    {
		//        Process.IsManualControlled = true;
		//    }
		//}

		private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
		{

			//if (e.Key == Key.Multiply)
			//{
			//	try
			//	{
			//		if (WindowMap.ContainsKey("sweep_keypad"))
			//		{
			//			WindowMap["sweep_keypad"].Focus();
			//		}
			//		else
			//		{
			//			KeypadSweep keypad = new KeypadSweep(Process);
			//			WindowMap.Add("sweep_keypad", keypad);
			//			keypad.Show();
			//		}
			//	}
			//	catch (Exception ex)
			//	{
			//		MessageBox.Show($"Error opening KeyPadSweep: {ex.Message}", "Error",
			//			MessageBoxButton.OK, MessageBoxImage.Error);
			//	}
			//	e.Handled = true;
			//}
		}

		private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
		{
			MessageBoxResult result = MessageBoxResult.Yes;
			if (Process != null)
			{
				result = MessageBox.Show(this.TryFindResource("info_exit_confirm").ToString(), string.Empty,
					MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
			}
			else
			{
				return;
			}

			if (result == MessageBoxResult.Yes)
			{
				//System.Diagnostics.Process.GetCurrentProcess().Kill();
				IsAutoClosing = true;
				btnGiveUp.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, btnGiveUp));
				e.Cancel = true;
			}
			else
			{
				e.Cancel = true;
			}
		}

		private void HandleDeviceStateChange(object sender, DeviceStateEventArgs e)
		{
			XtalCurrentState = e.Xtal;
			PLCCurrentState = e.PLC;
			IonSrcCurrentState = e.IonSrc;
		}

		private void HandleProcessStateChange(object sender, ProcessStateEventArgs e)
		{
			ProcessCurrentState = e.State;
			if (ProcessCurrentState == ProcessState.Idle)
			{
				if (IsAlarmTriggered)
				{
					OpenContinueDialog = true;
				}
				else if (!GiveUp)
				{
					OpenFinishDialog = true;
				}
			}
		}

		private void HandleProcessActionChange(object sender, ProcessActionEventArgs e)
		{
			if (e.Action == ProcessAction.CheckPumpTime)
			{
				OpenCheckPumpTime = true;
			}
			else if (e.Action == ProcessAction.ControlXtal)
			{
				OpenCheckXtalLife = true;
			}
			else if (e.Action == ProcessAction.ControlGas)
			{
				OpenVacuumControl = true;
			}
			else if (e.Action == ProcessAction.ControlEGun)
			{
				if (Process.iEGunShutterNo == 2 || Process.iEGunShutterNo == 0 || Process.iEGunShutterNo == 1)
				{
					OpenEGunPower = true;
				}
			}
			else if (e.Action == ProcessAction.ControlIonSrc)
			{
				if (Process.iIonSrcNo != 0)
				{
					OpenIonSrc = true;
				}
			}
			else if (e.Action == ProcessAction.OpenShutter)
			{
				ResetChart = true;
			}
			else if (e.Action == ProcessAction.FinishLayer)
			{
				CloseAllWindow = true;
			}

			ActionList.Insert(0, e.Action);
		}

		internal void HandleDeviceError(Enum code, string message)
		{
			if (code is ProcessErrorCode)
			{
				if (message != this.FindResource("error_plc_alarm").ToString())
				{
					Process.PLC.SetCommand("Write", "2.405.1", "1", 1);
				}

				DeviceErrorCode = code;
				DeviceErrorMessage = message;
			}
			// 20180110
			else if (code is PLCLib.PLCErrorCode)
			{
				PLCError = (PLCLib.PLCErrorCode)code;
			}
			else if (code is XtalLib.XtalErrorCode)
			{
				XtalError = (XtalLib.XtalErrorCode)code;
			}
			else if (code is IonSrcLib.IonSrcErrorCode)
			{
				IonSrcError = (IonSrcLib.IonSrcErrorCode)code;
			}

			//this.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal,
			//    new ErrorHandlerCallback(SetErrorMessage), new object[] { code, message });
			//if (this.InvokeRequired)
			//{
			//    ErrorHandlerCallback callback = new ErrorHandlerCallback(SetErrorMessage);
			//    this.Invoke(callback, new object[] { code, message });
			//}
			//else
			//{
			//    SetErrorMessage(code, message);
			//}
		}

		private void SetErrorMessage(Enum code, string message)
		{
			string device = string.Empty;
			if (code is PLCLib.PLCErrorCode)
			{
				device = "PLC";
			}
			else if (code is XtalLib.XtalErrorCode)
			{
				device = "Xtal";
			}
			else if (code is IonSrcLib.IonSrcErrorCode)
			{
				device = "IonSrc";
			}
			else if (code is ProcessErrorCode)
			{
				device = "Process";
			}
			else
			{
				device = "Unknown";
			}
			if (message != null && message != string.Empty)
			{
				StatusText.Text = device + ": " + message;
			}
		}

		internal void Alarm(string message)
		{
			if (Interlocked.CompareExchange(ref iProcessPaused, 1, 0) != 0)
			{
				return;
			}
			if (ProcessSkipped || ProcessStopped)
			{
				Interlocked.Decrement(ref iProcessPaused);
				return;
			}

			ProcessStopped = true;
			ToggleButtonState();

			Process.DataLogSW.WriteLine(message);
			AlarmDialog dialog = new AlarmDialog(message);
			dialog.Show();

			IsAlarmTriggered = true;  // 20251126 added: 設置 Alarm 觸發標記

			Process.StopProcess();
			GiveUp = true;

			Interlocked.Decrement(ref iProcessPaused);
		}

		private void ToggleButtonState()
		{
			if (ProcessSkipped || ProcessStopped)
			{
				btnNextLayer.IsEnabled = false;
				btnGiveUp.IsEnabled = false;
				DepositSkipMenu.IsEnabled = false;
				DepositStopMenu.IsEnabled = false;
			}
			else
			{
				btnNextLayer.IsEnabled = true;
				btnGiveUp.IsEnabled = true;
				DepositSkipMenu.IsEnabled = true;
				DepositStopMenu.IsEnabled = true;
			}
		}

		private void FileConvertMenu_Click(object sender, RoutedEventArgs e)
		{
			FileConverter converter = new FileConverter();
			converter.Show();
		}
		private void LangEnMenu_Click(object sender, RoutedEventArgs e)
		{
			SaveLocale(Locale.en_US);
		}

		private void LangChMenu_Click(object sender, RoutedEventArgs e)
		{
			SaveLocale(Locale.zh_TW);
		}

		private void SaveLocale(Locale loc)
		{
			string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Auto.conf");
			using (var fs = new FileStream(file, FileMode.Create))
			{
				using (var sw = new StreamWriter(fs))
				{
					sw.WriteLine(Config.CONFIG_LOCALE + "=" + loc.ToString());
					sw.Flush();
				}
			}

			MessageBox.Show(this.FindResource("info_change_display_language").ToString(), string.Empty,
				MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK);
		}

		public void SetLanguage()
		{
			InitText();
		}

		private void SweepKeypadMenu_Click(object sender, RoutedEventArgs e)
		{
			//if (WindowMap.ContainsKey("sweep_keypad"))
			//{
			//	WindowMap["sweep_keypad"].Focus();
			//	return;
			//}

			//KeypadSweep keypad = new KeypadSweep(Process);
			//WindowMap.Add("sweep_keypad", keypad);
			//keypad.Show();
		}

		private void EditSweepMenu_Click(object sender, RoutedEventArgs e)
		{
			// 添加日誌以驗證方法被調用
			// VCUtils.Log("EditSweepMenu_Click: 開始執行", DeviceType.AutoCoater);

			if (WindowMap.ContainsKey("sweep_editor"))
			{
				// VCUtils.Log("EditSweepMenu_Click: 找到已存在的 sweep_editor 視窗，設置焦點", DeviceType.AutoCoater);
				WindowMap["sweep_editor"].Focus();
				return;
			}

			// VCUtils.Log("EditSweepMenu_Click: 創建新的 SweepEditor 實例", DeviceType.AutoCoater);
			SweepEditor editor = new SweepEditor(this);
			WindowMap.Add("sweep_editor", editor);
			editor.Show();
			// VCUtils.Log("EditSweepMenu_Click: SweepEditor 視窗已顯示", DeviceType.AutoCoater);
		}

		//private void SweepMenu_Click(object sender, RoutedEventArgs e)
		//{

		//}
	}
}
