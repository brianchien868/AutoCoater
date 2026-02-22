using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.IO;

using CoaterLib;

namespace AutoCoater
{
    public partial class ProcessEditor : Form
    {
        //private static readonly string FILE_HEADER =
        //    "# 膜層 膜材 膜厚 比率 方法 溢鍍量 監控位置 坩堝 電子鎗 通氧方式 設定真空 等待真空 最大時間 Impact 離子源";
        //private static readonly string[] COLUMN_NAMES = { "", "Layer", "Material", "FinalThickness", "Tooling",
        //    "LayerMethod", "ThicknessTolerance", "MonitorPosition", "CruciblePosition", "EGunNo", "O2Method",
        //    "VacuumSet", "VacuumWait", "MaxDepositTime", "Impact", "IonSrcNo" };
        //private static readonly string[] COLUMN_NAMES = { "", "膜層", "膜材", "膜厚", "比率", "方法", "溢鍍量",
        //                                                    "監控位置", "坩堝", "電子鎗", "通氧方式",
        //                                                    "設定真空", "等待真空", "最大時間", "Impact", "離子源" };
        private static string[] COLUMN_NAMES =
        {
            "",
            Resource.TextString.column_layer_no,
            Resource.TextString.column_material,
            Resource.TextString.column_deposit_thick,
            Resource.TextString.column_tooling,
            Resource.TextString.column_layer_method,
            Resource.TextString.column_deposit_tolerance,
            Resource.TextString.column_monitor_position,
            Resource.TextString.column_crucible_position,
            Resource.TextString.column_egun_no,
            Resource.TextString.column_o2_method,
            Resource.TextString.column_vacuum_set,
            Resource.TextString.column_vacuum_wait,
            Resource.TextString.column_max_deposit_time,
            Resource.TextString.column_impact,
            Resource.TextString.column_ionsrc_no
        };
        protected static readonly string[] LAYER_METHOD_NAMES = { "XTL", "TIME", "SOAK", "CLEAN", "S1BOAT", "S2BOAT", "S3BOAT", "S4BOAT" };
        protected static string[] MATERIAL_NAMES;// = { "TIO2", "SIO2", "TI3O5" };
        protected static readonly string BASE_CONFIG_DIR = VCUtils.PROCESS_DIR;
        protected static readonly string CONFIG_DELIMITER = "=";
        protected static readonly string COMMENT_DELIMITER = "#";
        protected static readonly string DATA_DELIMITER = " ";
        protected static readonly int PAGE_ROWS = 10;
        //private static readonly int DATA_COLUMNS = 14;

        protected string DataFileName;
        protected EditorAction CurrentAction;
        protected int TotalPages;
        protected int CurrentPage;
        protected int RowsChecked;
        //private LayerDataComparer DataComparer;
        private List<DataObject> DataList;

        //private CheckBox SelectBox;
        //private Label LayerLabel;
        //private ComboBox MaterialBox;
        //private TextBox FinalThicknessBox;
        //private TextBox ToolingBox;
        //private ComboBox LayerMethodBox;
        //private TextBox ThicknessToleranceBox;
        //private TextBox MonitorPositionBox;
        //private TextBox CruciblePositionBox;
        //private TextBox EGunNoBox;
        //private TextBox O2MethodBox;
        //private TextBox VacuumSetBox;
        //private TextBox VacuumWaitBox;
        //private TextBox MaxDepositTimeBox;
        //private TextBox ImpactBox;
        //private TextBox IonSrcNoBox;

        private class DataObject
        {
            internal bool selected;
            internal string material;
            internal double finalThickness;
            internal double tooling;
            internal string layerMethod;
            internal double thicknessTolerance;
            internal int monitorPosition;
            internal int cruciblePosition;
            internal int egunNo;
            internal int o2Method;
            internal double vacuumSet;
            internal double vacuumWait;
            internal int maxDepositTime;
            internal double impact;
            internal int ionsrcNo;
        }

        //private class LayerDataComparer : Comparer<DataObject>
        //{
        //    public override int Compare(DataObject data1, DataObject data2)
        //    {
        //        return data1.layerNo - data2.layerNo;
        //    }
        //}

        public ProcessEditor()
        {
            InitializeComponent();

            InitText();
            ReadConfig();
            DataList = new List<DataObject>();
            InitializeHeaderLayout();
            InitializeContentLayout();
            InitializeFooterLayout();

            CurrentAction = EditorAction.Finished;
            CurrentPage = 1;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void InitText()
        {
            lblChamberTemp.Text = Resource.TextString.label_chamber_temp;
            lblDataFileName.Text = Resource.TextString.label_filename;
            lblIonSrcDelay.Text = Resource.TextString.label_ionsrc_delay;
            lblTotalRatio.Text = Resource.TextString.label_total_ratio;
            lblTotalRows.Text = Resource.TextString.label_total_data;

            btnDelete.Text = Resource.TextString.button_delete;
            btnInsert.Text = Resource.TextString.button_insert;
            btnMoveDown.Text = Resource.TextString.button_move_down;
            btnMoveUp.Text = Resource.TextString.button_move_up;
            btnNewFile.Text = Resource.TextString.button_open_new;
            btnNextPage.Text = Resource.TextString.button_next_page;
            btnOpenFile.Text = Resource.TextString.button_open_exist;
            btnPrevPage.Text = Resource.TextString.button_previous_page;
            btnSaveAs.Text = Resource.TextString.button_save_as;
            btnSaveFile.Text = Resource.TextString.button_save;

            label25.Visible = false;
            textBox101.Visible = false;
            textBox102.Visible = false;
            textBox103.Visible = false;
            textBox104.Visible = false;
            textBox105.Visible = false;
            textBox106.Visible = false;
            textBox107.Visible = false;
            textBox108.Visible = false;
            textBox109.Visible = false;
            textBox110.Visible = false;
        }

        private void ReadConfig()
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
                VCUtils.Log("ProcessEditor -> ReadConfig(): " + ex.ToString(), DeviceType.AutoCoater);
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

        protected void InitializeHeaderLayout()
        {
        }

        protected void InitializeContentLayout()
        {
            tblContent.SuspendLayout();

            for (int i = 0; i < tblContent.ColumnCount; i++)
            {
                Label label = (Label)tblContent.Controls.Find("label" + (i + 11), false)[0];
                label.Text = COLUMN_NAMES[i];
            }

            foreach (Control cell in tblContent.Controls)
            {
                if (cell is CheckBox)
                {
                    ((CheckBox)cell).CheckedChanged += CheckBoxCheckedChanged;
                }
                else if (cell is ComboBox)
                {
                    ((ComboBox)cell).SelectedIndexChanged += ComboBoxSelectedIndexChanged;
                }
                else if (cell is TextBox)
                {
                    ((TextBox)cell).TextChanged += TextBoxTextChanged;
                }
            }

            tblContent.ResumeLayout();
        }

        protected void InitializeFooterLayout()
        {
        }

        protected void UpdatePageInfo()
        {
            TotalPages = (int)Math.Ceiling((double)DataList.Count / PAGE_ROWS);
            if (TotalPages == 0)
            {
                TotalPages = 1;
            }
            if (CurrentPage > TotalPages)
            {
                CurrentPage = TotalPages;
            }

            RowsChecked = 0;
            for (int i = 0; i < DataList.Count; i++)
            {
                if (DataList[i].selected)
                {
                    RowsChecked++;
                }
            }
        }

        protected void ToggleButtonState()
        {
            if (RowsChecked == 1)
            {
                if (DataList[0].selected)
                {
                    btnMoveUp.Enabled = false;
                }
                else
                {
                    btnMoveUp.Enabled = true;
                }
                if (DataList[DataList.Count - 1].selected)
                {
                    btnMoveDown.Enabled = false;
                }
                else
                {
                    btnMoveDown.Enabled = true;
                }
                btnInsert.Enabled = true;
                btnDelete.Enabled = true;
            }
            else if (RowsChecked > 1)
            {
                btnMoveUp.Enabled = false;
                btnMoveDown.Enabled = false;
                btnInsert.Enabled = false;
                btnDelete.Enabled = true;
            }
            else
            {
                btnMoveUp.Enabled = false;
                btnMoveDown.Enabled = false;
                btnInsert.Enabled = true;
                btnDelete.Enabled = false;
            }

            if (CurrentPage > 1)
            {
                btnPrevPage.Enabled = true;
            }
            else
            {
                btnPrevPage.Enabled = false;
            }
            if (CurrentPage < TotalPages)
            {
                btnNextPage.Enabled = true;
            }
            else
            {
                btnNextPage.Enabled = false;
            }

            if (DataFileName == null)
            {
                btnNewFile.Enabled = false;
                btnSaveFile.Enabled = false;
                btnSaveAs.Enabled = false;
            }
            else if (DataFileName == string.Empty)
            {
                btnNewFile.Enabled = true;
                btnSaveFile.Enabled = false;
                btnSaveAs.Enabled = true;
            }
            else
            {
                btnNewFile.Enabled = true;
                btnSaveFile.Enabled = true;
                btnSaveAs.Enabled = true;
            }
        }

        protected void RefreshCurrentPage()
        {
            tblContent.SuspendLayout();

            int index = 0;
            int row = 1;
            while (row <= PAGE_ROWS)
            {
                index = PAGE_ROWS * (CurrentPage - 1) + row - 1;
                if (index < DataList.Count)
                {
                    ShowDataRow(index);
                }
                else
                {
                    break;
                }
                row++;
            }
            foreach (Control cell in tblContent.Controls)
            {
                if (tblContent.GetRow(cell) >= row)
                {
                    cell.Visible = false;
                }
            }

            tblContent.ResumeLayout();
            lblTotalRows.Text = Resource.TextString.label_total_data + DataList.Count;
        }

        protected void LoadDataFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(DataFileName, FileMode.Open);
                sr = new StreamReader(fs);
                DataList = new List<DataObject>();
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("Layer"))
                    {
                        ReadData(line.Split(CONFIG_DELIMITER.ToCharArray())[1]);
                    }
                    else
                    {
                        ReadConfig(line);
                    }
                }
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Text = Resource.TextString.label_filename + file.Name;
                lblTotalRows.Text = Resource.TextString.label_total_data + DataList.Count;
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessEditor -> LoadLayerData(): " + ex.ToString(), DeviceType.AutoCoater);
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

        protected void ReadConfig(string config)
        {
            string[] tokens = config.Split(CONFIG_DELIMITER.ToCharArray());
            if (tokens.Length != 2)
            {
                return;
            }

            switch (tokens[0])
            {
                case "TotalRatio":
                    tbTotalRatio.Text = tokens[1];
                    break;
                case "ChamberTemp":
                    tbChamberTemp.Text = tokens[1];
                    break;
                case "IonSrcDelay":
                    tbIonSrcDelay.Text = tokens[1];
                    break;
            }
        }

        protected void ReadData(string data)
        {
            string[] tokens = data.Split(DATA_DELIMITER.ToCharArray());
            DataObject layer = new DataObject();
            int iValue;
            double dValue;

            layer.selected = false;
            if (System.Array.IndexOf<string>(MATERIAL_NAMES, tokens[1]) != -1)
            {
                layer.material = tokens[1];
            }
            if (double.TryParse(tokens[2], out dValue))
            {
                layer.finalThickness = dValue;
            }
            if (double.TryParse(tokens[3], out dValue))
            {
                layer.tooling = dValue;
            }
            if (System.Array.IndexOf<string>(LAYER_METHOD_NAMES, tokens[4]) != -1)
            {
                layer.layerMethod = tokens[4];
            }
            if (double.TryParse(tokens[5], out dValue))
            {
                layer.thicknessTolerance = dValue;
            }
            if (int.TryParse(tokens[6], out iValue))
            {
                layer.monitorPosition = iValue;
            }
            if (int.TryParse(tokens[7], out iValue))
            {
                layer.cruciblePosition = iValue;
            }
            if (int.TryParse(tokens[8], out iValue))
            {
                layer.egunNo = iValue;
            }
            if (int.TryParse(tokens[9], out iValue))
            {
                layer.o2Method = iValue;
            }
            if (double.TryParse(tokens[10], out dValue))
            {
                layer.vacuumSet = dValue;
            }
            if (double.TryParse(tokens[11], out dValue))
            {
                layer.vacuumWait = dValue;
            }
            if (int.TryParse(tokens[12], out iValue))
            {
                layer.maxDepositTime = iValue;
            }
            if (int.TryParse(tokens[13], out iValue))
            {
                layer.ionsrcNo = iValue;
            }

            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, layer);
            }
        }

        protected string CheckData()
        {
            StringBuilder message = new StringBuilder();
            for (int i = 0; i < DataList.Count; i++)
            {
                if (System.Array.IndexOf(MATERIAL_NAMES, DataList[i].material) == -1)
                {
                    message.AppendLine((i + 1) + ": " + Resource.TextString.info_material_input_error);
                }
                if (System.Array.IndexOf(LAYER_METHOD_NAMES, DataList[i].layerMethod) == -1)
                {
                    message.AppendLine((i + 1) + ": " + Resource.TextString.info_layer_method_input_error);
                }
            }

            return message.ToString();
        }

        protected void SaveDataFile()
        {
            string message = CheckData();
            if (message != string.Empty)
            {
                MessageBox.Show(message);
                return;
            }

            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);
            
            try
            {
                sw.WriteLine("TotalRatio=" + tbTotalRatio.Text);
                sw.WriteLine("ChamberTemp=" + tbChamberTemp.Text);
                sw.WriteLine("IonSrcDelay=" + tbIonSrcDelay.Text);
                sw.WriteLine("TotalLayers=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 1; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i]);
                }
                sw.WriteLine(header);
                
                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject layer = DataList[i];
                    StringBuilder line = new StringBuilder("Layer" + (i + 1) + "=");
                    line.Append(i + 1)
                        .Append(DATA_DELIMITER + layer.material)
                        .Append(DATA_DELIMITER + layer.finalThickness)
                        .Append(DATA_DELIMITER + layer.tooling)
                        .Append(DATA_DELIMITER + layer.layerMethod)
                        .Append(DATA_DELIMITER + layer.thicknessTolerance)
                        .Append(DATA_DELIMITER + layer.monitorPosition)
                        .Append(DATA_DELIMITER + layer.cruciblePosition)
                        .Append(DATA_DELIMITER + layer.egunNo)
                        .Append(DATA_DELIMITER + layer.o2Method)
                        .Append(DATA_DELIMITER + layer.vacuumSet)
                        .Append(DATA_DELIMITER + layer.vacuumWait)
                        .Append(DATA_DELIMITER + layer.maxDepositTime)
                        .Append(DATA_DELIMITER + layer.ionsrcNo);
                    sw.WriteLine(line);
                    sw.Flush();
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("ProcessEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        protected void ShowDataRow(int index)
        {
            int row = (index + 1) % PAGE_ROWS;
            if (row == 0)
            {
                row = 10;
            }

            DataObject layer = DataList[index];
            CheckBox checkBox = (CheckBox)tblContent.Controls.Find("checkBox" + row, false)[0];
            checkBox.Checked = layer.selected;
            checkBox.Visible = true;

            Label label = (Label)tblContent.Controls.Find("label" + row, false)[0];
            label.Text = (index + 1).ToString();
            label.Visible = true;

            ComboBox comboBox = (ComboBox)tblContent.Controls.Find("comboBox" + row, false)[0];
            comboBox.Items.Clear();
            comboBox.Items.AddRange(MATERIAL_NAMES);
            if (layer.material == string.Empty)
            {
                comboBox.SelectedIndex = -1;
            }
            else
            {
                comboBox.SelectedIndex = System.Array.IndexOf(MATERIAL_NAMES, layer.material);
            }
            comboBox.Visible = true;

            TextBox textBox = (TextBox)tblContent.Controls.Find("textBox" + row, false)[0];
            textBox.Text = layer.finalThickness.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS), false)[0];
            textBox.Text = layer.tooling.ToString();
            textBox.Visible = true;

            comboBox = (ComboBox)tblContent.Controls.Find("comboBox" + (row + PAGE_ROWS), false)[0];
            comboBox.Items.Clear();
            comboBox.Items.AddRange(LAYER_METHOD_NAMES);
            if (layer.layerMethod == string.Empty)
            {
                comboBox.SelectedIndex = -1;
            }
            else
            {
                comboBox.SelectedIndex = System.Array.IndexOf(LAYER_METHOD_NAMES, layer.layerMethod.ToUpper());
            }
            comboBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 2), false)[0];
            textBox.Text = layer.thicknessTolerance.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 3), false)[0];
            textBox.Text = layer.monitorPosition.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 4), false)[0];
            textBox.Text = layer.cruciblePosition.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 5), false)[0];
            textBox.Text = layer.egunNo.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 6), false)[0];
            textBox.Text = layer.o2Method.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 7), false)[0];
            textBox.Text = layer.vacuumSet.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 8), false)[0];
            textBox.Text = layer.vacuumWait.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 9), false)[0];
            textBox.Text = layer.maxDepositTime.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 10), false)[0];
            textBox.Text = layer.impact.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS * 11), false)[0];
            textBox.Text = layer.ionsrcNo.ToString();
            textBox.Visible = true;
        }

        protected int GetFirstSelectedRow(int start)
        {
            if (start < 1)
            {
                return 0;
            }

            for (int i = start; i <= DataList.Count; i++)
            {
                if (DataList[i - 1].selected)
                {
                    return i;
                }
            }

            return 0;
        }

        protected void SwapData(int row1, int row2)
        {
            DataObject data1 = DataList[row1 - 1];
            DataObject data2 = DataList[row2 - 1];
            
            DataList.RemoveAt(row1 - 1);
            DataList.Insert(row1 - 1, data2);
            DataList.RemoveAt(row2 - 1);
            DataList.Insert(row2 - 1, data1);
        }

        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            CurrentPage--;

            CurrentAction = EditorAction.PrevPage;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage++;

            CurrentAction = EditorAction.NextPage;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnMoveUp_Click(object sender, EventArgs e)
        {
            int row = GetFirstSelectedRow(1);
            SwapData(row, row - 1);

            if (row % PAGE_ROWS == 1)
            {
                CurrentPage--;
            }
            CurrentAction = EditorAction.MoveUp;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnMoveDown_Click(object sender, EventArgs e)
        {
            int row = GetFirstSelectedRow(1);
            SwapData(row, row + 1);

            if (row % PAGE_ROWS == 0)
            {
                CurrentPage++;
            }
            CurrentAction = EditorAction.MoveDown;
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnInsert_Click(object sender, EventArgs e)
        {
            if (DataFileName == null)
            {
                DataFileName = string.Empty;
            }

            int row = GetFirstSelectedRow(1);
            DataObject newData = new DataObject();
            newData.material = string.Empty;
            newData.layerMethod = string.Empty;
            DataObject oldData;
            if (row == 0)
            {
                row = DataList.Count + 1;
            }
            if (row == DataList.Count + 1)
            {
                newData.selected = false;
                DataList.Add(newData);
            }
            else
            {
                newData.selected = true;
                oldData = DataList[row - 1];
                oldData.selected = false;
                DataList.Insert(row - 1, newData);
            }

            CurrentAction = EditorAction.Insert;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            for (int i = DataList.Count - 1; i >= 0; i--)
            {
                if (DataList[i].selected)
                {
                    DataList.RemoveAt(i);
                }
            }

            CurrentAction = EditorAction.Delete;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnNewFile_Click(object sender, EventArgs e)
        {
            DataList = new List<DataObject>();
            DataFileName = string.Empty;
            lblDataFileName.Text = Resource.TextString.label_filename;
            lblTotalRows.Text = Resource.TextString.label_total_data;

            CurrentPage = 1;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();
            openDialog.Filter = "txt files (*.txt) | *.txt";
            openDialog.InitialDirectory = BASE_CONFIG_DIR;
            openDialog.RestoreDirectory = true;
            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                DataFileName = openDialog.FileName;
                LoadDataFile();
            }

            CurrentPage = 1;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnSaveFile_Click(object sender, EventArgs e)
        {
            SaveDataFile();
            MessageBox.Show(Resource.TextString.info_save_data_success, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnSaveAs_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "txt files (*.txt) | *.txt";
            saveDialog.InitialDirectory = BASE_CONFIG_DIR;
            saveDialog.RestoreDirectory = true;
            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                DataFileName = saveDialog.FileName;
                SaveDataFile();
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Text = Resource.TextString.label_filename + file.Name;
            }
        }

        //private void SaveProcessFile()
        //{
        //    SaveFileDialog saveDialog = new SaveFileDialog();
        //    saveDialog.Filter = "txt files (*.txt) | *.txt";
        //    saveDialog.RestoreDirectory = true;
        //    if (saveDialog.ShowDialog() == DialogResult.OK)
        //    {
        //        DataFileName = saveDialog.FileName;
        //        SaveDataFile();
        //        FileInfo file = new FileInfo(DataFileName);
        //        lblDataFileName.Text = "檔案名稱：" + file.Name;
        //    }
        //}

        private void ComboBoxSelectedIndexChanged(object sender, EventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }

            ComboBox comboBox = (ComboBox)sender;
            int index = PAGE_ROWS * (CurrentPage - 1) + tblContent.GetRow(comboBox) - 1;
            int column = tblContent.GetColumn(comboBox);
            if (comboBox.SelectedIndex != -1)
            {
                DataObject data = DataList[index];
                if (column == 2)
                {
                    data.material = MATERIAL_NAMES[comboBox.SelectedIndex];
                }
                if (column == 5)
                {
                    data.layerMethod = LAYER_METHOD_NAMES[comboBox.SelectedIndex];
                }
                DataList.RemoveAt(index);
                DataList.Insert(index, data);
            }
        }

        private void TextBoxTextChanged(object sender, EventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }

            TextBox textBox = (TextBox)sender;
            int index = PAGE_ROWS * (CurrentPage - 1) + tblContent.GetRow(textBox) - 1;
            DataObject data = DataList[index];
            int column = tblContent.GetColumn(textBox);
            
            switch (column)
            {
                case 3:
                    double.TryParse(textBox.Text, out data.finalThickness);
                    break;
                case 4:
                    double.TryParse(textBox.Text, out data.tooling);
                    break;
                case 6:
                    double.TryParse(textBox.Text, out data.thicknessTolerance);
                    break;
                case 7:
                    int.TryParse(textBox.Text, out data.monitorPosition);
                    break;
                case 8:
                    int.TryParse(textBox.Text, out data.cruciblePosition);
                    break;
                case 9:
                    int.TryParse(textBox.Text, out data.egunNo);
                    break;
                case 10:
                    int.TryParse(textBox.Text, out data.o2Method);
                    break;
                case 11:
                    double.TryParse(textBox.Text, out data.vacuumSet);
                    break;
                case 12:
                    double.TryParse(textBox.Text, out data.vacuumWait);
                    break;
                case 13:
                    int.TryParse(textBox.Text, out data.maxDepositTime);
                    break;
                case 14:
                    double.TryParse(textBox.Text, out data.impact);
                    break;
                case 15:
                    int.TryParse(textBox.Text, out data.ionsrcNo);
                    break;
            }

            DataList.RemoveAt(index);
            DataList.Insert(index, data);
        }

        private void CheckBoxCheckedChanged(object sender, EventArgs e)
        {
            if (CurrentAction != EditorAction.Finished)
            {
                return;
            }

            CheckBox checkBox = (CheckBox)sender;
            int index = PAGE_ROWS * (CurrentPage - 1) + tblContent.GetRow(checkBox) - 1;
            DataObject data = DataList[index];
            data.selected = checkBox.Checked;
            DataList.RemoveAt(index);
            DataList.Insert(index, data);
            if (data.selected)
            {
                RowsChecked++;
            }
            else
            {
                RowsChecked--;
            }

            ToggleButtonState();
        }
    }
}
