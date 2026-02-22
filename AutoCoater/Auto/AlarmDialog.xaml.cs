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
    /// Alarm.xaml 的互動邏輯
    /// </summary>
    public partial class AlarmDialog : Window, Language
    {
        private string Message;

        public AlarmDialog(string message)
        {
            InitializeComponent();

            this.Message = message;
            InitText();
        }

        private void InitText()
        {
            lblAlarmMessage.Content = Message;
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
