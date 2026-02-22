using CoaterLib;
using IonSrcLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Auto
{
    /// <summary>
    /// XTC3Editor.xaml 的互動邏輯
    /// </summary>
    public partial class XTC3Editor : Window
    {
        private static readonly string CONFIG_FILE = Resource.CONFIG_DIR + "Xtc.txt";
        private static readonly string CONFIG_DELIMITER = "=";
        //private static readonly string COMMENT_DELIMITER = "#";
        private static readonly string DATA_DELIMITER = " ";

        internal string DataFileName;
        internal ObservableCollection<DataObject> DataList;
        internal string[] MATERIAL_NAMES;
        private readonly string[] COLUMN_NAMES; 
        private EditorAction CurrentAction;
        
        public class DataObject
        {
            public static ObservableCollection<string> MaterialNames { get; set; }

            public DataObject()
            {
            }

            public string ControlType = "PID";

            public string Name { get; set; }
            public string Description { get; set; }
            public int RT1 { get; set; }
            public double SP1 { get; set; }
            public int ST1 { get; set; }
            public int RT2 { get; set; }
            public double SP2 { get; set; }
            public int ST2 { get; set; }
            public int SW1 { get; set; }
            public int SW2 { get; set; }
            public double Rate { get; set; }
            public int RWHold { get; set; }
            public int RWAccuracy { get; set; }
            public double Density { get; set; }
            public double ZFactor { get; set; }
            public double ControlGain { get; set; }
            public double ControlTimeConst { get; set; }
            public double ControlDeadTime { get; set; }
            public double XtTooling1 { get; set; }
            public double XtTooling2 { get; set; }
            public double MaxPower { get; set; }

            public double MinPower { get; set; }
            public int ControlDelay { get; set; }


        }
        private MainWindow MainWin;

        public XTC3Editor(MainWindow win = null)
        {
            InitializeComponent();
            this.MainWin = win;
            DataList = new ObservableCollection<DataObject>();
            
            ReadMaterials();
            COLUMN_NAMES = new string[] {
                this.FindResource("label_xtc3_material").ToString(),
                this.FindResource("label_xtc3_rt1").ToString(),
                this.FindResource("label_xtc3_sp1").ToString(),
                this.FindResource("label_xtc3_st1").ToString(),
                this.FindResource("label_xtc3_sweep1").ToString(),
                this.FindResource("label_xtc3_rt2").ToString(),
                this.FindResource("label_xtc3_sp2").ToString(),
                this.FindResource("label_xtc3_st2").ToString(),
                this.FindResource("label_xtc3_sweep2").ToString(),
                this.FindResource("label_xtc3_rate").ToString(),
                //this.FindResource("label_xtc3_rw_hold").ToString(),
                //this.FindResource("label_xtc3_rw_accuracy").ToString(),
                this.FindResource("label_xtc3_tooling1").ToString(),
                //this.FindResource("label_xtc3_tooling2").ToString(),
                this.FindResource("label_xtc3_control_gain").ToString(),
                this.FindResource("label_xtc3_control_time_const").ToString(),
                this.FindResource("label_xtc3_control_dead_time").ToString(),
                this.FindResource("label_xtc3_max_power").ToString(),
                this.FindResource("label_xtc3_density").ToString(),
                this.FindResource("label_xtc3_zratio").ToString(),
            };

            DataFileName = CONFIG_FILE;
            LoadDataFile();

            InitContent();

            CurrentAction = EditorAction.Finished;
            RefreshCurrentPage();

        }
        private void InitContent()
        {
            //ContentLayout.ShowGridLines = true;
            DataObject.MaterialNames = new ObservableCollection<string>(MATERIAL_NAMES);

            AddComboBoxColumn(ContentLayout, COLUMN_NAMES[0], new Binding("MaterialNames"), new Binding("Name"), 105);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[1], new Binding("RT1"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[2], new Binding("SP1"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[3], new Binding("ST1"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[4], new Binding("SW1"), 50);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[5], new Binding("RT2"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[6], new Binding("SP2"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[7], new Binding("ST2"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[8], new Binding("SW2"), 50);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[9], new Binding("Rate"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[10], new Binding("XtTooling1"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[11], new Binding("ControlGain"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[12], new Binding("ControlTimeConst"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[13], new Binding("ControlDeadTime"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[14], new Binding("MaxPower"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[15], new Binding("Density"), 70);
            AddTextBoxColumn(ContentLayout, COLUMN_NAMES[16], new Binding("ZFactor"), 70);


            ContentLayout.ItemsSource = DataList;
            ContentLayout.ItemContainerGenerator.ItemsChanged += ItemContainerGenerator_ItemsChanged;
        }
        private void ItemContainerGenerator_ItemsChanged(object sender, ItemsChangedEventArgs e)
        {
            if (ContentLayout.ItemsSource == null)
            {
                return;
            }

            DataGridRow row;
            foreach (var item in ContentLayout.ItemsSource)
            {
                row = (DataGridRow)ContentLayout.ItemContainerGenerator.ContainerFromItem(item);
                if (row != null)
                {
                    row.Header = (row.GetIndex() + 1).ToString();
                }
            }
        }
        private void AddComboBoxColumn(DataGrid grid, string header, Binding source, Binding selected, double width)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(ComboBox));

            source.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            selected.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            source.Mode = BindingMode.TwoWay;
            selected.Mode = BindingMode.TwoWay;
            factory.SetBinding(ComboBox.ItemsSourceProperty, source);
            factory.SetBinding(ComboBox.SelectedValueProperty, selected);
            factory.AddHandler(ComboBox.SelectionChangedEvent, new SelectionChangedEventHandler(ComboBoxSelectedIndexChanged));
            factory.SetValue(ComboBox.StyleProperty, App.Current.TryFindResource("DataGridComboBoxStyle"));
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;
            column.Width = width;

            grid.Columns.Add(column);
        }
        private void AddTextBoxColumn(DataGrid grid, string header, Binding binding, double width)
        {
            var column = new DataGridTemplateColumn();
            var template = new DataTemplate();
            var factory = new FrameworkElementFactory(typeof(TextBox));

            binding.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
            binding.Mode = BindingMode.TwoWay;
            binding.NotifyOnValidationError = true;
            factory.SetBinding(TextBox.TextProperty, binding);
            factory.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(TextBoxTextChanged));
            factory.AddHandler(Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>(TextBoxTextError));
            factory.SetValue(TextBox.StyleProperty, App.Current.TryFindResource("DataGridTextBoxStyle"));
            template.VisualTree = factory;
            column.CellTemplate = template;
            column.Header = header;
            column.Width = width;

            grid.Columns.Add(column);
        }
        private void ComboBoxSelectedIndexChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }
        }
        private void TextBoxTextChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }
        }

        private void TextBoxTextError(object sender, ValidationErrorEventArgs e)
        {
            if (e.Action == ValidationErrorEventAction.Added)
            {
                MessageBox.Show(App.Current.TryFindResource("info_data_format_error").ToString());
            }
        }
        internal void RefreshCurrentPage()
        {
            //ContentLayout.ItemsSource = null;
            ContentLayout.ItemsSource = DataList;

            lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
        }
        private void LoadDataFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(DataFileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataList = new ObservableCollection<DataObject>();
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("Xtc"))
                    {
                        ReadData(line.Split(CONFIG_DELIMITER.ToCharArray())[1]);
                    }
                    else
                    {

                    }
                }
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Content = this.FindResource("label_editor_file_name").ToString() + file.Name;
                lblTotalRows.Content = this.FindResource("label_editor_total_rows").ToString() + DataList.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("Xtc3Editor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
        private void ReadMaterials()
        {
            FileStream fs = null;
            StreamReader sr = null;
            List<string> MaterialList = new List<string>();
            try
            {
                fs = new FileStream(VCUtils.CONFIG_DIR + "Material.txt", FileMode.Open);
                sr = new StreamReader(fs, Encoding.Default);
                string line;
                while ((line = sr.ReadLine()) != null && line != string.Empty)
                {
                    MaterialList.Add(line);
                }
                MATERIAL_NAMES = MaterialList.ToArray();
            }
            catch (Exception ex)
            {
                VCUtils.Log("Xtc3Editor -> ReadMaterials(): " + ex.ToString(), DeviceType.AutoCoater);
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
        private void ReadData(string data)
        {
            string[] tokens = data.Split(DATA_DELIMITER.ToCharArray());
            DataObject xtc = new DataObject();
            int iValue;
            double dValue;

            xtc.Name = tokens[1];
            if (int.TryParse(tokens[2], out iValue))
            {
                xtc.RT1 = iValue;
            }
            if (double.TryParse(tokens[3], out dValue))
            {
                xtc.SP1 = dValue;
            }
            if (int.TryParse(tokens[4], out iValue))
            {
                xtc.ST1 = iValue;
            }
            if (int.TryParse(tokens[5], out iValue))
            {
                xtc.SW1 = iValue;
            }
            if (int.TryParse(tokens[6], out iValue))
            {
                xtc.RT2 = iValue;
            }
            if (double.TryParse(tokens[7], out dValue))
            {
                xtc.SP2 = dValue;
            }
            if (int.TryParse(tokens[8], out iValue))
            {
                xtc.ST2 = iValue;
            }
            if (int.TryParse(tokens[9], out iValue))
            {
                xtc.SW2 = iValue;
            }
            if (double.TryParse(tokens[10], out dValue))
            {
                xtc.Rate = dValue;
            }
            if (double.TryParse(tokens[11], out dValue))
            {
                xtc.XtTooling1 = dValue;
            }
            if (double.TryParse(tokens[12], out dValue))
            {
                xtc.ControlGain = dValue;
            }
            if (double.TryParse(tokens[13], out dValue))
            {
                xtc.ControlTimeConst = dValue;
            }
            if (double.TryParse(tokens[14], out dValue))
            {
                xtc.ControlDeadTime = dValue;
            }
            if (double.TryParse(tokens[15], out dValue))
            {
                xtc.MaxPower = dValue;
            }
            if (double.TryParse(tokens[16], out dValue))
            {
                xtc.Density = dValue;
            }
            if (double.TryParse(tokens[17], out dValue))
            {
                xtc.ZFactor = dValue;
            }
            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, xtc);
            }
        }
        private string CheckData()
        {
            StringBuilder message = new StringBuilder();

            return message.ToString();
        }
        internal bool SaveDataFile()
        {
            bool success = false;
            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);
            try
            {
                sw.WriteLine("TotalXtc=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 1; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i].Replace("\r\n", ""));
                }
                sw.WriteLine(header);

                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject xtc = DataList[i];
                    StringBuilder line = new StringBuilder("Xtc" + (i + 1) + "=");
                    line.Append(i + 1)
                        .Append(DATA_DELIMITER + xtc.Name)
                        .Append(DATA_DELIMITER + xtc.RT1)
                        .Append(DATA_DELIMITER + xtc.SP1)
                        .Append(DATA_DELIMITER + xtc.ST1)
                        .Append(DATA_DELIMITER + xtc.SW1)
                        .Append(DATA_DELIMITER + xtc.RT2)
                        .Append(DATA_DELIMITER + xtc.SP2)
                        .Append(DATA_DELIMITER + xtc.ST2)
                        .Append(DATA_DELIMITER + xtc.SW2)
                        .Append(DATA_DELIMITER + xtc.Rate)
                        .Append(DATA_DELIMITER + xtc.XtTooling1)
                        .Append(DATA_DELIMITER + xtc.ControlGain)
                        .Append(DATA_DELIMITER + xtc.ControlTimeConst)
                        .Append(DATA_DELIMITER + xtc.ControlDeadTime)
                        .Append(DATA_DELIMITER + xtc.MaxPower)
                        .Append(DATA_DELIMITER + xtc.Density)
                        .Append(DATA_DELIMITER + xtc.ZFactor)
                        ;
                    sw.WriteLine(line);
                    sw.Flush();
                    success = true;
                }

            }
            catch (Exception ex)
            {
                VCUtils.Log("Xtc3Editor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            return success;

        }
        private void Window_Closed(object sender, EventArgs e)
        {
            MainWindow.WindowMap.Remove("xtc3_editor");

        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (DataFileName != null)
            {
                e.Cancel = PromptSaveBeforeExit();
            }
        }
        private bool PromptSaveBeforeExit()
        {
            btnExit.Focus();

            MessageBoxResult result = MessageBox.Show(this.FindResource("info_prompt_save_before_exit").ToString(),
                string.Empty, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {

                    btnSaveFile_Click(null, null);
                    return false;
                
            }
            else if (result == MessageBoxResult.No)
            {
                return false;
            }
            else if (result == MessageBoxResult.Cancel)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private void btnSaveFile_Click(object sender, RoutedEventArgs e)
        {
            string message = CheckData();
            if (message != string.Empty)
            {
                MessageBox.Show(message, "", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (SaveDataFile())
            {
                MessageBox.Show(this.FindResource("info_save_data_success").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(this.FindResource("info_save_data_fail").ToString(), string.Empty,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            UpdateParameters();

        }
        private void UpdateParameters()
        {
            if (MainWin != null && MainWin.Process != null)
            {
                MainWin.Process.IsXtalDataChanged = true;
            }

            if (MainWin != null && MainWin.Process != null
                && MainWin.Process.iXtalNo >= 1 && MainWin.Process.iXtalNo <= DataList.Count)
            {
                MainWin.Process.iXtRT1 = DataList[MainWin.Process.iXtalNo - 1].RT1;
                MainWin.Process.dXtSP1 = DataList[MainWin.Process.iXtalNo - 1].SP1;
                MainWin.Process.iXtST1 = DataList[MainWin.Process.iXtalNo - 1].ST1;
                MainWin.Process.iXtSW1 = DataList[MainWin.Process.iXtalNo - 1].SW1;
                MainWin.Process.iXtRT2 = DataList[MainWin.Process.iXtalNo - 1].RT2;
                MainWin.Process.dXtSP2 = DataList[MainWin.Process.iXtalNo - 1].SP2;
                MainWin.Process.iXtST2 = DataList[MainWin.Process.iXtalNo - 1].ST2;
                MainWin.Process.iXtSW2 = DataList[MainWin.Process.iXtalNo - 1].SW2;
                MainWin.Process.dXtRate = DataList[MainWin.Process.iXtalNo - 1].Rate;
                MainWin.Process.dXtTooling1 = DataList[MainWin.Process.iXtalNo - 1].XtTooling1;
                MainWin.Process.dXtControlGain = DataList[MainWin.Process.iXtalNo - 1].ControlGain;
                MainWin.Process.dXtControlTimeConst = DataList[MainWin.Process.iXtalNo - 1].ControlTimeConst; //20241009 added by chiao
                MainWin.Process.dXtControlDeadTime = DataList[MainWin.Process.iXtalNo - 1].ControlDeadTime; //20241119 added by chiao
                MainWin.Process.dXtDensity = DataList[MainWin.Process.iXtalNo - 1].Density; //20241119 added by chiao
                MainWin.Process.dXtZFactor = DataList[MainWin.Process.iXtalNo - 1].ZFactor; //20241119 added by chiao
                MainWin.Process.dXtMaxPower = DataList[MainWin.Process.iXtalNo - 1].MaxPower; //20241119 added by chiao
            }
        }
        private void btnImport_Click(object sender, RoutedEventArgs e)
        {

        }

        private void btnInsert_Click(object sender, RoutedEventArgs e)
        {
            if (DataFileName == null)
            {
                DataFileName = string.Empty;
            }

            int index = ContentLayout.SelectedIndex;
            if (index == -1)
            {
                DataList.Add(new DataObject());
            }
            else
            {
                DataList.Insert(index, new DataObject());
            }

            CurrentAction = EditorAction.Insert;
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            if (index == -1)
            {
            }
            else
            {
                ContentLayout.SelectedIndex = index;
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            List<int> selectedIndexes = new List<int>();
            foreach (DataObject item in ContentLayout.SelectedItems)
            {
                selectedIndexes.Add(ContentLayout.Items.IndexOf(item));
            }

            selectedIndexes.Sort();
            for (int i = selectedIndexes.Count - 1; i >= 0; i--)
            {
                DataList.RemoveAt(selectedIndexes[i]);
            }

            CurrentAction = EditorAction.Delete;
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

        }

        private void btnMoveUp_Click(object sender, RoutedEventArgs e)
        {
            int index = ContentLayout.SelectedIndex;
            if (index > 0)
            {
                var tmp = DataList[index];
                DataList[index] = DataList[index - 1];
                DataList[index - 1] = tmp;
            }
            else
            {
                return;
            }

            CurrentAction = EditorAction.MoveUp;
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            ContentLayout.SelectedIndex = index - 1;

        }

        private void btnMoveDown_Click(object sender, RoutedEventArgs e)
        {
            int index = ContentLayout.SelectedIndex;
            if ((0 <= index) && (index < ContentLayout.Items.Count - 1))
            {
                var tmp = DataList[index];
                DataList[index] = DataList[index + 1];
                DataList[index + 1] = tmp;
            }
            else
            {
                return;
            }

            CurrentAction = EditorAction.MoveDown;
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;

            ContentLayout.SelectedIndex = index + 1;

        }

        private void ContentLayout_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();

        }
    }
}
