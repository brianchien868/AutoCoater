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
    /// Interaction logic for GiveUpDialog.xaml
    /// </summary>
    public partial class GiveUpDialog : Window
    {
        private MainWindow Win;
        System.Windows.Threading.DispatcherTimer MainTimer;

        public GiveUpDialog(MainWindow win)
        {
            InitializeComponent();

            this.Win = win;
            MainTimer = new System.Windows.Threading.DispatcherTimer();
            MainTimer.Interval = new TimeSpan(0, 0, 0, 0, 100);
            MainTimer.Tick += MainTimerTask;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("give_up_dialog");
        }
        private void MainTimerTask(object sender, EventArgs e)
        {
            if (!Win.ProcessStopped)
            {
                MainTimer.IsEnabled = false;
                this.Close();
            }
        }
    }
}
