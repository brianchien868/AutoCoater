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

namespace Auto
{
    /// <summary>
    /// FinishDialog.xaml 的互動邏輯
    /// </summary>
    public partial class FinishDialog : Window
    {
        public FinishDialog(bool isStopped, int totalTime)
        {
            InitializeComponent();

            InitText();

            if (isStopped)
            {
                DialogTitle.Content = this.TryFindResource("label_finish_abnormal").ToString();
                //int time = (int)totalTime;
                lblTotalDepositTime.Content = this.TryFindResource("label_total_deposit_time").ToString()
                    //+ ((totalTime / 60).ToString("00") + ":" + (totalTime % 60).ToString("00"));
                    + totalTime + this.TryFindResource("label_unit_minute").ToString();
            }
            else
            {
                DialogTitle.Content = this.TryFindResource("label_finish_normal").ToString();
                //int time = (int)totalTime;
                lblTotalDepositTime.Content = this.TryFindResource("label_total_deposit_time").ToString()
                    //+ ((totalTime / 60).ToString("00") + ":" + (totalTime % 60).ToString("00"));
                    + totalTime + this.TryFindResource("label_unit_minute").ToString();
            }
        }

        private void InitText()
        {
            //
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("finish_dialog");
        }
    }
}
