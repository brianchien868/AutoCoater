using CoaterLib;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static PLCLib.MicrexSX;

namespace Auto
{
	/// <summary>
	/// SweepCal.xaml 的互動邏輯
	/// </summary>
	public partial class SweepCal : Window
	{
		private MainWindow MainWin;
		private bool Modified;
		private string ChannelGun1XP;
		private string ChannelGun1XS;
		private string ChannelGun1YP;
		private string ChannelGun1YS;
		private string Gun1XPOffset;
		private string Gun1YPOffset;
		private string Gun1XSRatio;
		private string Gun1YSRatio;
		private string ChannelGun2XP;
		private string ChannelGun2XS;
		private string ChannelGun2YP;
		private string ChannelGun2YS;
		private string Gun2XPOffset;
		private string Gun2YPOffset;
		private string Gun2XSRatio;
		private string Gun2YSRatio;

		public SweepCal(MainWindow win = null)
		{
			InitializeComponent();

			this.MainWin = win;
			Modified = false;

			ReadConfig();

		}
		public List<Preference> LoadPreferences(string jsonFilePath)
		{
			if (!File.Exists(jsonFilePath))
				throw new FileNotFoundException("找不到指定的 JSON 檔案。");

			string jsonText = File.ReadAllText(jsonFilePath);
			List<Preference> preferences = JsonConvert.DeserializeObject<List<Preference>>(jsonText);

			return preferences;
		}

		private void ReadConfig()
		{
			string path = @"D:\LP\config\Sweep.json";
			List<Preference> prefs = LoadPreferences(path);

			foreach (var p in prefs)
			{
				switch (p.key)
				{
					//case "DAChannelGun1XP":
					//	ChannelGun1XP = p.value;
					//	break;
					//case "DAChannelGun1XS":
					//	ChannelGun1XS = p.value;
					//	break;
					//case "DAChannelGun1YP":
					//	ChannelGun1YP = p.value;
					//	break;
					//case "DAChannelGun1YS":
					//	ChannelGun1YS = p.value;
						//break;
					case "Gun1XPOffset":
						tbGun1XPOffset.Text = p.value;
						break;
					case "Gun1YPOffset":
						tbGun1YPOffset.Text = p.value;
						break;
					case "Gun1XSRatio":
						tbGun1XSRatio.Text = p.value;
						break;
					case "Gun1YSRatio":
						tbGun1YSRatio.Text = p.value;
						break;
					//case "DAChannelGun2XP":
					//	ChannelGun2XP = p.value;
					//	break;
					//case "DAChannelGun2XS":
					//	ChannelGun2XS = p.value;
					//	break;
					//case "DAChannelGun2YP":
					//	ChannelGun2YP = p.value;
					//	break;
					//case "DAChannelGun2YS":
					//	ChannelGun2YS = p.value;
					//	break;
					case "Gun2XPOffset":
						tbGun2XPOffset.Text = p.value;
						break;
					case "Gun2YPOffset":
						tbGun2YPOffset.Text = p.value;
						break;
					case "Gun2XSRatio":
						tbGun2XSRatio.Text = p.value;
						break;
					case "Gun2YSRatio":
						tbGun2YSRatio.Text = p.value;
						break;
				}
			}
		}
		public void SavePreferences(string jsonFilePath, List<Preference> preferences)
		{
			// 格式化輸出（容易閱讀）
			string jsonText = JsonConvert.SerializeObject(preferences, Newtonsoft.Json.Formatting.Indented);

			// 寫入檔案
			File.WriteAllText(jsonFilePath, jsonText);
		}
		private void SaveSweepChannel()
		{
			try
			{
				List<Preference> prefs = new List<Preference>
			{
				//new Preference { key = "DAChannelGun1XP", value = ChannelGun1XP },
				//new Preference { key = "DAChannelGun1XS", value = ChannelGun1XS },
				//new Preference { key = "DAChannelGun1YP", value = ChannelGun1YP },
				//new Preference { key = "DAChannelGun1YS", value = ChannelGun1YS },
				new Preference { key = "Gun1XPOffset", value = Gun1XPOffset },
				new Preference { key = "Gun1YPOffset", value = Gun1YPOffset },
				new Preference { key = "Gun1XSRatio", value = Gun1XSRatio },
				new Preference { key = "Gun1YSRatio", value = Gun1YSRatio },
				//new Preference { key = "DAChannelGun2XP", value = ChannelGun2XP },
				//new Preference { key = "DAChannelGun2XS", value = ChannelGun2XS },
				//new Preference { key = "DAChannelGun2YP", value = ChannelGun2YP },
				//new Preference { key = "DAChannelGun2YS", value = ChannelGun2YS },
				new Preference { key = "Gun2XPOffset", value = Gun2XPOffset },
				new Preference { key = "Gun2YPOffset", value = Gun2YPOffset },
				new Preference { key = "Gun2XSRatio", value = Gun2XSRatio },
				new Preference { key = "Gun2YSRatio", value = Gun2YSRatio },
			};

				string path = @"D:\LP\config\Sweep.json";
				SavePreferences(path, prefs);
			}
			catch (Exception ex)
			{
				CoaterLib.VCUtils.Log("ConfigEditor -> SaveConfig(): " + ex.ToString(), CoaterLib.DeviceType.AutoCoater);

			}

		}
		private void btnSave_Click(object sender, RoutedEventArgs e)
		{
			double xp1, yp1, xs1, ys1, xp2, yp2, xs2, ys2;
			xp1 = VCUtils.ToValidNumber(tbGun1XPOffset.Text, -10, 10, double.NaN);
			yp1 = VCUtils.ToValidNumber(tbGun1YPOffset.Text, -10, 10, double.NaN);
			xs1 = VCUtils.ToValidNumber(tbGun1XSRatio.Text, 0.1, 10, double.NaN);
			ys1 = VCUtils.ToValidNumber(tbGun1YSRatio.Text, 0.1, 10, double.NaN);
			xp2 = VCUtils.ToValidNumber(tbGun2XPOffset.Text, -10, 10, double.NaN);
			yp2 = VCUtils.ToValidNumber(tbGun2YPOffset.Text, -10, 10, double.NaN);
			xs2 = VCUtils.ToValidNumber(tbGun2XSRatio.Text, 0.1, 10, double.NaN);
			ys2 = VCUtils.ToValidNumber(tbGun2YSRatio.Text, 0.1, 10, double.NaN);

			if (double.IsNaN(xp1))
			{
				tbGun1XPOffset.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(yp1))
			{
				tbGun1YPOffset.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(xs1))
			{
				tbGun1XSRatio.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(ys1))
			{
				tbGun1YSRatio.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(xp2))
			{
				tbGun2XPOffset.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(yp2))
			{
				tbGun2YPOffset.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(xs2))
			{
				tbGun2XSRatio.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else if (double.IsNaN(ys2))
			{
				tbGun2YSRatio.Focus();
				MessageBox.Show(this.FindResource("info_invalid_data_format").ToString(), string.Empty, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK);
			}
			else
			{
				Gun1XPOffset = xp1.ToString();
				Gun1YPOffset = yp1.ToString();
				Gun1XSRatio = xs1.ToString();
				Gun1YSRatio = ys1.ToString();
				Gun2XPOffset = xp2.ToString();
				Gun2YPOffset = yp2.ToString();
				Gun2XSRatio = xs2.ToString();
				Gun2YSRatio = ys2.ToString();
				SaveSweepChannel();

				MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
					MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK);
			}
		}

		private void Window_Closed(object sender, EventArgs e)
		{
			MainWindow.WindowMap.Remove("sweep_calibration");
		}
	}
}
