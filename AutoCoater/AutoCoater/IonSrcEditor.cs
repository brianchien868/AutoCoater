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
    public partial class IonSrcEditor : Form
    {
        //private static readonly string[] COLUMN_NAMES = { "", "No", "Ar Flow", "O2 Flow", "Emi Current",
        //    "Discharge Voltage", "Discharge Current", "Adjust Time", "Master Gas", "Shutter", "Beam Off" };
        private static string[] COLUMN_NAMES =
        {
            "",
            Resource.TextString.column_ionsrc_no,
            Resource.TextString.column_gas1_flow,
            Resource.TextString.column_gas2_flow,
            Resource.TextString.column_emission_current,
            Resource.TextString.column_discharge_voltage,
            Resource.TextString.column_discharge_current,
            Resource.TextString.column_adjust_time,
            Resource.TextString.column_master_gas_channel,
            Resource.TextString.column_shutter_no,
            Resource.TextString.column_beam_off
        };
        protected static readonly string BASE_CONFIG_DIR = VCUtils.CONFIG_DIR;
        protected static readonly string CONFIG_FILE = "IonSrc.txt";
        protected static readonly string CONFIG_DELIMITER = "=";
        protected static readonly string COMMENT_DELIMITER = "#";
        protected static readonly string DATA_DELIMITER = " ";
        //private static readonly int DATA_COLUMNS = 9;
        protected static readonly int PAGE_ROWS = 10;

        protected string DataFileName;
        protected EditorAction CurrentAction;
        protected int TotalPages;
        protected int CurrentPage;
        protected int RowsChecked;
        //private Comparer<DataObject> DataComparer;
        private List<DataObject> DataList;

        private class DataObject
        {
            internal bool selected;
            internal double ArFlow;
            internal double O2Flow;
            internal double EmiCurrent;
            internal int anodeVoltage;
            internal double anodeCurrent;
            internal int adjustTime;
            internal int masterGas;
            internal int shutter;
            internal int beamOff;
        }

        public IonSrcEditor()
        {
            InitializeComponent();

            InitText();
            DataList = new List<DataObject>();
            InitializeHeaderLayout();
            InitializeContentLayout();
            InitializeFooterLayout();

            DataFileName = BASE_CONFIG_DIR + CONFIG_FILE;
            LoadDataFile();
            CurrentAction = EditorAction.Finished;
            CurrentPage = 1;
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void InitText()
        {
            lblDataFileName.Text = Resource.TextString.label_filename;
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
        }

        protected void InitializeHeaderLayout()
        {
            tblHeader.SuspendLayout();
            //tblHeader.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;

            lblDataFileName.Text = Resource.TextString.label_filename;
            lblTotalRows.Text = Resource.TextString.label_total_data;

            tblHeader.ResumeLayout();
        }

        protected void InitializeContentLayout()
        {
            tblContent.SuspendLayout();
            //tblContent.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;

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
                else if (cell is TextBox)
                {
                    ((TextBox)cell).TextChanged += TextBoxTextChanged;
                }
            }

            tblContent.ResumeLayout();
        }

        protected void InitializeFooterLayout()
        {
            //tblFooter.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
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
                    if (line.StartsWith("IonSrc"))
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
                VCUtils.Log("IonSrcEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
            //
        }

        protected void ReadData(string data)
        {
            string[] tokens = data.Split(DATA_DELIMITER.ToCharArray());
            DataObject ionsrc = new DataObject();
            int iValue;
            double dValue;

            ionsrc.selected = false;
            if (double.TryParse(tokens[1], out dValue))
            {
                ionsrc.ArFlow = dValue;
            }
            if (double.TryParse(tokens[2], out dValue))
            {
                ionsrc.O2Flow = dValue;
            }
            if (double.TryParse(tokens[3], out dValue))
            {
                ionsrc.EmiCurrent = dValue;
            }
            if (int.TryParse(tokens[4], out iValue))
            {
                ionsrc.anodeVoltage = iValue;
            }
            if (double.TryParse(tokens[5], out dValue))
            {
                ionsrc.anodeCurrent = dValue;
            }
            if (int.TryParse(tokens[6], out iValue))
            {
                ionsrc.adjustTime = iValue;
            }
            if (int.TryParse(tokens[7], out iValue))
            {
                ionsrc.masterGas = iValue;
            }
            if (int.TryParse(tokens[8], out iValue))
            {
                ionsrc.shutter = iValue;
            }
            if (int.TryParse(tokens[9], out iValue))
            {
                ionsrc.beamOff = iValue;
            }

            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, ionsrc);
            }
        }

        protected void SaveDataFile()
        {
            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);

            try
            {
                sw.WriteLine("TotalIonSrc=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 1; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i]);
                }
                sw.WriteLine(header);

                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject ionsrc = DataList[i];
                    StringBuilder line = new StringBuilder("IonSrc" + (i + 1) + "=");
                    line.Append(i + 1)
                        .Append(DATA_DELIMITER + ionsrc.ArFlow)
                        .Append(DATA_DELIMITER + ionsrc.O2Flow)
                        .Append(DATA_DELIMITER + ionsrc.EmiCurrent)
                        .Append(DATA_DELIMITER + ionsrc.anodeVoltage)
                        .Append(DATA_DELIMITER + ionsrc.anodeCurrent)
                        .Append(DATA_DELIMITER + ionsrc.adjustTime)
                        .Append(DATA_DELIMITER + ionsrc.masterGas)
                        .Append(DATA_DELIMITER + ionsrc.shutter)
                        .Append(DATA_DELIMITER + ionsrc.beamOff);
                    sw.WriteLine(line);
                    sw.Flush();
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("IonSrcEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            DataObject ionsrc = DataList[index];
            CheckBox checkBox = (CheckBox)tblContent.Controls.Find("checkBox" + row, false)[0];
            checkBox.Checked = ionsrc.selected;
            checkBox.Visible = true;

            Label label = (Label)tblContent.Controls.Find("label" + row, false)[0];
            label.Text = (index + 1).ToString();
            label.Visible = true;

            TextBox textBox = (TextBox)tblContent.Controls.Find("textBox" + (row), false)[0];
            textBox.Text = ionsrc.ArFlow.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.O2Flow.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 2 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.EmiCurrent.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 3 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.anodeVoltage.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 4 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.anodeCurrent.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 5 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.adjustTime.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 6 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.masterGas.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 7 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.shutter.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 8 * PAGE_ROWS), false)[0];
            textBox.Text = ionsrc.beamOff.ToString();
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

        protected void btnInsert_Click(object sender, EventArgs e)
        {
            if (DataFileName == null)
            {
                DataFileName = string.Empty;
            }

            int row = GetFirstSelectedRow(1);
            DataObject newData = new DataObject();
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

        protected void ComboBoxSelectedIndexChanged(object sender, EventArgs e)
        {
        }

        protected void TextBoxTextChanged(object sender, EventArgs e)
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
                case 2:
                    double.TryParse(textBox.Text, out data.ArFlow);
                    break;
                case 3:
                    double.TryParse(textBox.Text, out data.O2Flow);
                    break;
                case 4:
                    double.TryParse(textBox.Text, out data.EmiCurrent);
                    break;
                case 5:
                    int.TryParse(textBox.Text, out data.anodeVoltage);
                    break;
                case 6:
                    double.TryParse(textBox.Text, out data.anodeCurrent);
                    break;
                case 7:
                    int.TryParse(textBox.Text, out data.adjustTime);
                    break;
                case 8:
                    int.TryParse(textBox.Text, out data.masterGas);
                    break;
                case 9:
                    int.TryParse(textBox.Text, out data.shutter);
                    break;
                case 10:
                    int.TryParse(textBox.Text, out data.beamOff);
                    break;
            }

            DataList.RemoveAt(index);
            DataList.Insert(index, data);
        }

        protected void CheckBoxCheckedChanged(object sender, EventArgs e)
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
