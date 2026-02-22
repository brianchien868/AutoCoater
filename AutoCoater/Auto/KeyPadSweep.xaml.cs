using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

using PLCLib;

namespace Auto
{
	/// <summary>
	/// KeypadSweep.xaml 的互動邏輯
	/// </summary>
	public partial class KeypadSweep : Window
	{
		private DispatcherTimer UITimer;

		private DepositProcess Process;
		private SweepEditor Editor;

		private int gun = 0;
		private Ellipse previewEllipse;

		public KeypadSweep(DepositProcess process)
		{
			InitializeComponent();

			UITimer = new DispatcherTimer();
			UITimer.Interval = new TimeSpan(0, 0, 0, 0, 500);
			UITimer.Tick += UITimerTick;

			UITimer.Start();

			Editor = new SweepEditor();
			if (process != null)
			{
				this.Process = process;
			}
			InitText();
			InitializePreviewCanvas();

		}
		private void InitText()
		{
			if (Process != null)
			{
				lblGunNo.Content = Process.iEGunShutterNo;

				lblSweepValue.Content = Process.iSweep;

				if (gun == 1)
				{
					lblXPValue.Content = Process.fXP;
					lblYPValue.Content = Process.fYP;
					lblXSValue.Content = Process.fXS;
					lblYSValue.Content = Process.fYS;
					lblRValue.Content = Process.fR;
					lblTValue.Content = Process.fT;
					lblNValue.Content = Process.iN;
				}
				else if (gun == 2)
				{
					lblXPValue.Content = Process.fXP;
					lblYPValue.Content = Process.fYP;
					lblXSValue.Content = Process.fXS;
					lblYSValue.Content = Process.fYS;
					lblRValue.Content = Process.fR;
					lblTValue.Content = Process.fT;
					lblNValue.Content = Process.iN;
				}

			}
			else
			{
				lblSweepValue.Content = 0;
				lblXPValue.Content = 0;
				lblYPValue.Content = 0;
				lblXSValue.Content = 0;
				lblYSValue.Content = 0;
				lblRValue.Content = 0;
				lblTValue.Content = 0;
				lblNValue.Content = 0;
			}
		}
		private void InitializePreviewCanvas()
		{
			previewEllipse = new Ellipse
			{
				Stroke = Brushes.Red,
				StrokeThickness = 2,
				Fill = new SolidColorBrush(Color.FromArgb(128, 255, 255, 0))
			};
			SweepPreviewCanvas.Children.Add(previewEllipse);
		}
		private void UpdateSweepPreview(float xp, float yp, float xs, float ys)
		{
			if (previewEllipse == null) return;

			double canvasCenter = 220;
			double crucibleRadius = 198; // 調整為放大80%後的半徑 (396/2)

			double ellipseWidth = crucibleRadius * ys / 10.0 * 2;
			double ellipseHeight = crucibleRadius * xs / 10.0 * 2;
			double centerX = canvasCenter + xp / 10.0 * crucibleRadius;
			double centerY = canvasCenter + yp / 10.0 * crucibleRadius;

			previewEllipse.Width = ellipseWidth;
			previewEllipse.Height = ellipseHeight;
			Canvas.SetLeft(previewEllipse, centerX - ellipseWidth / 2);
			Canvas.SetTop(previewEllipse, centerY - ellipseHeight / 2);
		}
		private void UITimerTick(object sender, EventArgs e)
		{
			if (Process != null)
			{
				gun = Process.iEGunShutterNo;

				lblGunNo.Content = gun;

				lblSweepValue.Content = Process.iSweep;
				lblTestNote.Content = Process.timerInterval;
				if (gun == 1)
				{
					lblXPValue.Content = Process.fXP.ToString("0.00");
					lblYPValue.Content = Process.fYP.ToString("0.00");
					lblXSValue.Content = Process.fXS.ToString("0.00");
					lblYSValue.Content = Process.fYS.ToString("0.00");
					lblRValue.Content = Process.fR.ToString("0.0");
					lblTValue.Content = Process.fT.ToString("0.0");
					lblNValue.Content = Process.iCurrentPoint; // 20250818 iCurrentPoint 取代 iN
				}
				else if (gun == 2)
				{
					lblXPValue.Content = Process.fXP.ToString("0.00");
					lblYPValue.Content = Process.fYP.ToString("0.00");
					lblXSValue.Content = Process.fXS.ToString("0.00");
					lblYSValue.Content = Process.fYS.ToString("0.00");
					lblRValue.Content = Process.fR.ToString("0.0");
					lblTValue.Content = Process.fT.ToString("0.0");
					lblNValue.Content = Process.iCurrentPoint;
				}

				UpdateSweepPreview(Process.fXP, Process.fYP, Process.fXS, Process.fYS);
			}
		}
		private void XPPlus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float xp = Process.fXP + 0.5f;
					if (xp > 10)
					{
						xp = 10;
					}
					Process.fXP = xp;
					Process.PLC.SetGun1XP(xp);
					Editor.DataList[Process.iSweep - 1].XP = xp;
				}
				else if (gun == 2)
				{
					float xp = Process.fXP + 0.5f;
					if (xp > 10)
					{
						xp = 10;
					}
					Process.fXP = xp;
					Process.PLC.SetGun2XP(xp);
					Editor.DataList[Process.iSweep - 1].XP = xp;

				}
			}
		}

		private void XPMinus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float xp = Process.fXP - 0.5f;
					if (xp < -10)
					{
						xp = -10;
					}
					Process.fXP = xp;
					Process.PLC.SetGun1XP(xp);
					Editor.DataList[Process.iSweep - 1].XP = xp;

				}
				else if (gun == 2)
				{
					float xp = Process.fXP - 0.5f;
					if (xp < -10)
					{
						xp = -10;
					}
					Process.fXP = xp;
					Process.PLC.SetGun2XP(xp);
					Editor.DataList[Process.iSweep - 1].XP = xp;

				}
			}
		}

		private void YPPlus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float yp = Process.fYP + 0.5f;
					if (yp > 10)
					{
						yp = 10;
					}
					Process.fYP = yp;
					Process.PLC.SetGun1YP(yp);
					Editor.DataList[Process.iSweep - 1].YP = yp;

				}
				else if (gun == 2)
				{
					float yp = Process.fYP + 0.5f;
					if (yp > 10)
					{
						yp = 10;
					}
					Process.fYP = yp;
					Process.PLC.SetGun2YP(yp);
					Editor.DataList[Process.iSweep - 1].YP = yp;
				}
			}
		}

		private void YPMinus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float yp = Process.fYP - 0.5f;
					if (yp < -10)
					{
						yp = -10;
					}
					Process.fYP = yp;
					Process.PLC.SetGun1YP(yp);
					Editor.DataList[Process.iSweep - 1].YP = yp;
				}
				else if (gun == 2)
				{
					float yp = Process.fYP - 0.5f;
					if (yp < -10)
					{
						yp = -10;
					}
					Process.fYP = yp;
					Process.PLC.SetGun2YP(yp);
					Editor.DataList[Process.iSweep - 1].YP = yp;
				}
			}
		}

		private void XSPlus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float xs = Process.fXS + 0.5f;
					if (xs > 10)
					{
						xs = 10;
					}
					Process.fXS = xs;
					Process.PLC.SetGun1XS(xs);
					Editor.DataList[Process.iSweep - 1].XS = xs;
				}
				else if (gun == 2)
				{
					float xs = Process.fXS + 0.5f;
					if (xs > 10)
					{
						xs = 10;
					}
					Process.fXS = xs;
					Process.PLC.SetGun2XS(xs);
					Editor.DataList[Process.iSweep - 1].XS = xs;

				}
			}
		}

		private void XSMinus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float xs = Process.fXS - 0.5f;
					if (xs < 0)
					{
						xs = 0;
					}
					Process.fXS = xs;
					Process.PLC.SetGun1XS(xs);
					Editor.DataList[Process.iSweep - 1].XS = xs;
				}
				else if (gun == 2)
				{
					float xs = Process.fXS - 0.5f;
					if (xs < 0)
					{
						xs = 0;
					}
					Process.fXS = xs;
					Process.PLC.SetGun2XS(xs);
					Editor.DataList[Process.iSweep - 1].XS = xs;
				}
			}
		}

		private void YSPlus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float ys = Process.fYS + 0.5f;
					if (ys > 10)
					{
						ys = 10;
					}
					Process.fYS = ys;
					Process.PLC.SetGun1YS(ys);
					Editor.DataList[Process.iSweep - 1].YS = ys;
				}
				else if (gun == 2)
				{
					float ys = Process.fYS + 0.5f;
					if (ys > 10)
					{
						ys = 10;
					}
					Process.fYS = ys;
					Process.PLC.SetGun2YS(ys);
					Editor.DataList[Process.iSweep - 1].YS = ys;
				}
			}
		}

		private void YSMinus()
		{
			if (Process != null)
			{
				if (gun == 1)
				{
					float ys = Process.fYS - 0.5f;
					if (ys < 0)
					{
						ys = 0;
					}
					Process.fYS = ys;
					Process.PLC.SetGun1YS(ys);
					Editor.DataList[Process.iSweep - 1].YS = ys;
				}
				else if (gun == 2)
				{
					float ys = Process.fYS - 0.5f;
					if (ys < 0)
					{
						ys = 0;
					}
					Process.fYS = ys;
					Process.PLC.SetGun2YS(ys);
					Editor.DataList[Process.iSweep - 1].YS = ys;
				}

			}
		}

		private void Zero()
		{
			Process.PLC.SetGun1XP(0);
			Process.PLC.SetGun1YP(0);
			Process.PLC.SetGun2XP(0);
			Process.PLC.SetGun2YP(0);
			Editor.DataList[Process.iSweep - 1].XP = 0;
			Editor.DataList[Process.iSweep - 1].YP = 0;
		}

		private void Window_KeyDown(object sender, KeyEventArgs e)
		{
			switch (e.Key)
			{
				case Key.NumPad1:
				case Key.End:
					XSMinus();
					break;
				case Key.NumPad2:
				case Key.Down:
					XPPlus();
					break;
				case Key.NumPad3:
				case Key.PageDown:
					YSMinus();
					break;
				case Key.NumPad4:
				case Key.Left:
					YPMinus();
					break;
				case Key.NumPad5:
				case Key.Clear:
					Zero();
					break;
				case Key.NumPad6:
				case Key.Right:
					YPPlus();
					break;
				case Key.NumPad7:
				case Key.Home:
					XSPlus();
					break;
				case Key.NumPad8:
				case Key.Up:
					XPMinus();
					break;
				case Key.NumPad9:
				case Key.PageUp:
					YSPlus();
					break;
				case Key.F8:
				case Key.Divide:
					this.Close();
					break;
				case Key.F9:
				case Key.Multiply:
					Save();
					break;
				default:
					break;
			}
		}
		internal void Save()
		{
			if (Editor.SaveDataFile())
			{
				MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
					MessageBoxButton.OK, MessageBoxImage.Information);
			}
			else
			{
				MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
					MessageBoxButton.OK, MessageBoxImage.Error);
			}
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
		internal void CloseKeypad()
		{
			Editor.Close();
			MainWindow.WindowMap.Remove("sweep_keypad");
		}
		private void Window_Closed(object sender, EventArgs e)
		{
			CloseKeypad();

		}

		private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
		{

		}

		private void btnSave_Click(object sender, RoutedEventArgs e)
		{
			Save();
		}
	}
}
