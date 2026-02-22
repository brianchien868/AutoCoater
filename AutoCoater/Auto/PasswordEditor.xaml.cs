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
    /// Interaction logic for PasswordEditor.xaml
    /// </summary>
    public partial class PasswordEditor : Window, Language
    {
        private SHA512 ShaM;
        private string SavedPassword;
        private string NewPassword;
        private string ConfigFile;
        private string ConfigDelimiter;

        public PasswordEditor(string file, string delimiter)
        {
            InitializeComponent();

            ShaM = new SHA512Managed();
            ConfigFile = file;
            ConfigDelimiter = delimiter;
            ReadConfigFile(ConfigFile, ConfigDelimiter);

            if (SavedPassword == "0000")
            {
                NewPassword = "0000";
                SaveConfigFile();
            }

            tbOldPassword.Focus();
        }
        private void InitText()
        {
            this.Title = Resource.TextString.title_password_editor;
            lblPasswordOld.Content = Resource.TextString.label_password_old;
            lblPasswordNew.Content = Resource.TextString.label_password_new;
            btnSave.Content = Resource.TextString.button_save;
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
                VCUtils.Log("PasswordEditor -> ReadConfigFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void SaveConfigFile()
        {
            FileStream fs = null;
            StreamWriter sw = null;
            try
            {
                fs = new FileStream(ConfigFile, FileMode.Create);
                sw = new StreamWriter(fs, Encoding.Default);
                byte[] tmp = Encoding.ASCII.GetBytes(NewPassword);
                byte[] result = ShaM.ComputeHash(tmp);
                string password = Convert.ToBase64String(result);
                sw.WriteLine("Password=" + password);
                sw.Flush();
            }
            catch (Exception ex)
            {
                VCUtils.Log("PasswordEditor -> SaveConfigFile(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (sw != null)
                {
                    sw.Close();
                    sw = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            byte[] tmp = Encoding.ASCII.GetBytes(tbOldPassword.Password);
            byte[] result = ShaM.ComputeHash(tmp);
            string password = Convert.ToBase64String(result);

            if (password == SavedPassword)
            {
                if (tbNewPassword.Password != string.Empty)
                {
                    NewPassword = tbNewPassword.Password;
                    SaveConfigFile();
                    MessageBox.Show(this.TryFindResource("info_save_data_success").ToString(), string.Empty,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    tbNewPassword.Focus();
                    MessageBox.Show(this.TryFindResource("info_password_empty").ToString(), string.Empty,
                        MessageBoxButton.OK, MessageBoxImage.Exclamation);
                }
            }
            else
            {
                tbOldPassword.Focus();
                MessageBox.Show(this.TryFindResource("info_password_incorrect").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void tbOldPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {

        }

        private void tbNewPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {

        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("password_editor");
        }
        public void SetLanguage()
        {
            InitText();
        }
    }
}
