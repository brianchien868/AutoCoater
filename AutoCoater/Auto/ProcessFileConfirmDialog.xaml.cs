using System;
using System.IO;
using System.Windows;

namespace Auto
{
    public partial class ProcessFileConfirmDialog : Window, Language
    {
        public ProcessFileConfirmDialog(string fileName)
        {
            InitializeComponent();

            string displayName = Path.GetFileName(fileName);
            lblFileName.Text = displayName;
            lblFileNameAgain.Text = displayName;
        }

        private void btnConfirm_Click(object sender, RoutedEventArgs e)
        {
            pnlFirstConfirm.Visibility = Visibility.Collapsed;

            sepDivider.Visibility = Visibility.Visible;
            pnlSecondConfirm.Visibility = Visibility.Visible;
            pnlSecondButtons.Visibility = Visibility.Visible;
        }

        private void chkConfirm_Changed(object sender, RoutedEventArgs e)
        {
            btnConfirmStart.IsEnabled = chkConfirm.IsChecked == true;
        }

        private void btnConfirmStart_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        public void SetLanguage()
        {
        }
    }
}
