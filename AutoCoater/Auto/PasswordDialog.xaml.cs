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
using System.Security.Cryptography;

using CoaterLib;

namespace Auto
{
    /// <summary>
    /// Interaction logic for PasswordDialog.xaml
    /// </summary>
    public partial class PasswordDialog : Window, Language
    {
        private SHA512 ShaM;
        private string SavedPassword;
        private string ConfigFile;
        private string ConfigDelimiter;

        public PasswordDialog(string file, string delimiter)
        {
            InitializeComponent();

            ShaM = new SHA512Managed();
            ConfigFile = file;
            ConfigDelimiter = delimiter;
            ReadConfigFile(ConfigFile, ConfigDelimiter);

            tbPasswordInput.Focus();
        }
        private void InitText()
        {
            this.Title = Resource.TextString.title_password_dialog;
            lblPassword.Content = Resource.TextString.label_password_input;
            btnOK.Content = Resource.TextString.button_ok;
        }
        private void ReadConfigFile(string file, string delimiter)
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(file, FileMode.Open);
                sr = new StreamReader(fs, Encoding.Default);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(delimiter.ToCharArray(), 2);
                    if (words.Length != 2 || words[0] == string.Empty || words[0] != "Password" || words[1] == string.Empty)
                    {
                        continue;
                    }
                    else
                    {
                        SavedPassword = words[1];
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("PasswordDialog -> ReadConfigFile(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (sr != null)
                {
                    sr.Close();
                    sr = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }
        }

        private void tbPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {

        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            byte[] tmp = Encoding.ASCII.GetBytes(tbPasswordInput.Password);
            byte[] result = ShaM.ComputeHash(tmp);
            string password = Convert.ToBase64String(result);

            if (password == SavedPassword)
            {
                DialogResult = true;
                this.Close();
            }
            else
            {
                tbPasswordInput.Focus();
                MessageBox.Show(this.TryFindResource("info_password_incorrect").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
