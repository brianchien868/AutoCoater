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
    public partial class EGunEditor : Form
    {
        //private static readonly string[] COLUMN_NAMES = { "", "No", "TR1", "TS1", "TR2", "TS2", "TR3", "TS3",
        //    "PW1", "PW2", "PW3", "SC1", "SC2", "SC3", "ShutterNo", "Masker", "Rate", "Density", "ZFactor" };
        private static string[] COLUMN_NAMES =
        {
            "",
            Resource.TextString.column_egun_no,
            Resource.TextString.column_tr1,
            Resource.TextString.column_ts1,
            Resource.TextString.column_tr2,
            Resource.TextString.column_ts2,
            Resource.TextString.column_tr3,
            Resource.TextString.column_ts3,
            Resource.TextString.column_pw1,
            Resource.TextString.column_pw2,
            Resource.TextString.column_pw3,
            Resource.TextString.column_sc1,
            Resource.TextString.column_sc2,
            Resource.TextString.column_sc3,
            Resource.TextString.column_shutter_no,
            Resource.TextString.column_masker,
            Resource.TextString.column_rate,
            Resource.TextString.column_density,
            Resource.TextString.column_zfactor
        };
        protected static readonly string BASE_CONFIG_DIR = VCUtils.CONFIG_DIR;
        protected static readonly string CONFIG_FILE = "EGun.txt";
        protected static readonly string CONFIG_DELIMITER = "=";
        protected static readonly string COMMENT_DELIMITER = "#";
        protected static readonly string DATA_DELIMITER = " ";
        //private static readonly int DATA_COLUMNS = 17;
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
            internal int TR1;
            internal int TR2;
            internal int TR3;
            internal int TS1;
            internal int TS2;
            internal int TS3;
            internal double PW1;
            internal double PW2;
            internal double PW3;
            internal int SC1;
            internal int SC2;
            internal int SC3;
            internal int shutterNo;
            internal int masker;
            internal double rate;
            internal double density;
            internal double ZFactor;
        }

        public EGunEditor()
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
                    if (line.StartsWith("EGun"))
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
                VCUtils.Log("EGunEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
            DataObject egun = new DataObject();
            int iValue;
            double dValue;

            egun.selected = false;
            if (int.TryParse(tokens[1], out iValue))
            {
                egun.TR1 = iValue;
            }
            if (int.TryParse(tokens[2], out iValue))
            {
                egun.TS1 = iValue;
            }
            if (int.TryParse(tokens[3], out iValue))
            {
                egun.TR2 = iValue;
            }
            if (int.TryParse(tokens[4], out iValue))
            {
                egun.TS2 = iValue;
            }
            if (int.TryParse(tokens[5], out iValue))
            {
                egun.TR3 = iValue;
            }
            if (int.TryParse(tokens[6], out iValue))
            {
                egun.TS3 = iValue;
            }
            if (double.TryParse(tokens[7], out dValue))
            {
                egun.PW1 = dValue;
            }
            if (double.TryParse(tokens[8], out dValue))
            {
                egun.PW2 = dValue;
            }
            if (double.TryParse(tokens[9], out dValue))
            {
                egun.PW3 = dValue;
            }
            if (int.TryParse(tokens[10], out iValue))
            {
                egun.SC1 = iValue;
            }
            if (int.TryParse(tokens[11], out iValue))
            {
                egun.SC2 = iValue;
            }
            if (int.TryParse(tokens[12], out iValue))
            {
                egun.SC3 = iValue;
            }
            if (int.TryParse(tokens[13], out iValue))
            {
                egun.shutterNo = iValue;
            }
            if (int.TryParse(tokens[14], out iValue))
            {
                egun.masker = iValue;
            }
            if (double.TryParse(tokens[15], out dValue))
            {
                egun.rate = dValue;
            }
            if (double.TryParse(tokens[16], out dValue))
            {
                egun.density = dValue;
            }
            if (double.TryParse(tokens[17], out dValue))
            {
                egun.ZFactor = dValue;
            }

            int index = 0;
            if (int.TryParse(tokens[0], out index) && index > 0)
            {
                DataList.Insert(index - 1, egun);
            }
        }

        protected void SaveDataFile()
        {
            FileStream fs = new FileStream(DataFileName, FileMode.Create);
            StreamWriter sw = new StreamWriter(fs);

            try
            {
                sw.WriteLine("TotalEGun=" + DataList.Count);
                StringBuilder header = new StringBuilder("#");
                for (int i = 1; i < COLUMN_NAMES.Length; i++)
                {
                    header.Append(" " + COLUMN_NAMES[i]);
                }
                sw.WriteLine(header);

                for (int i = 0; i < DataList.Count; i++)
                {
                    DataObject egun = DataList[i];
                    StringBuilder line = new StringBuilder("EGun" + (i + 1) + "=");
                    line.Append(i + 1)
                        .Append(DATA_DELIMITER + egun.TR1)
                        .Append(DATA_DELIMITER + egun.TS1)
                        .Append(DATA_DELIMITER + egun.TR2)
                        .Append(DATA_DELIMITER + egun.TS2)
                        .Append(DATA_DELIMITER + egun.TR3)
                        .Append(DATA_DELIMITER + egun.TS3)
                        .Append(DATA_DELIMITER + egun.PW1)
                        .Append(DATA_DELIMITER + egun.PW2)
                        .Append(DATA_DELIMITER + egun.PW3)
                        .Append(DATA_DELIMITER + egun.SC1)
                        .Append(DATA_DELIMITER + egun.SC2)
                        .Append(DATA_DELIMITER + egun.SC3)
                        .Append(DATA_DELIMITER + egun.shutterNo)
                        .Append(DATA_DELIMITER + egun.masker)
                        .Append(DATA_DELIMITER + egun.rate)
                        .Append(DATA_DELIMITER + egun.density)
                        .Append(DATA_DELIMITER + egun.ZFactor);
                    sw.WriteLine(line);
                    sw.Flush();
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("EGunEditor -> SaveDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

            DataObject egun = DataList[index];
            CheckBox checkBox = (CheckBox)tblContent.Controls.Find("checkBox" + row, false)[0];
            checkBox.Checked = egun.selected;
            checkBox.Visible = true;

            Label label = (Label)tblContent.Controls.Find("label" + row, false)[0];
            label.Text = (index + 1).ToString();
            label.Visible = true;

            TextBox textBox = (TextBox)tblContent.Controls.Find("textBox" + (row), false)[0];
            textBox.Text = egun.TR1.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + PAGE_ROWS), false)[0];
            textBox.Text = egun.TS1.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 2 * PAGE_ROWS), false)[0];
            textBox.Text = egun.TR2.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 3 * PAGE_ROWS), false)[0];
            textBox.Text = egun.TS2.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 4 * PAGE_ROWS), false)[0];
            textBox.Text = egun.TR3.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 5 * PAGE_ROWS), false)[0];
            textBox.Text = egun.TS3.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 6 * PAGE_ROWS), false)[0];
            textBox.Text = egun.PW1.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 7 * PAGE_ROWS), false)[0];
            textBox.Text = egun.PW2.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 8 * PAGE_ROWS), false)[0];
            textBox.Text = egun.PW3.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 9 * PAGE_ROWS), false)[0];
            textBox.Text = egun.SC1.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 10 * PAGE_ROWS), false)[0];
            textBox.Text = egun.SC2.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 11 * PAGE_ROWS), false)[0];
            textBox.Text = egun.SC3.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 12 * PAGE_ROWS), false)[0];
            textBox.Text = egun.shutterNo.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 13 * PAGE_ROWS), false)[0];
            textBox.Text = egun.masker.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 14 * PAGE_ROWS), false)[0];
            textBox.Text = egun.rate.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 15 * PAGE_ROWS), false)[0];
            textBox.Text = egun.density.ToString();
            textBox.Visible = true;

            textBox = (TextBox)tblContent.Controls.Find("textBox" + (row + 16 * PAGE_ROWS), false)[0];
            textBox.Text = egun.ZFactor.ToString();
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
                    int.TryParse(textBox.Text, out data.TR1);
                    break;
                case 3:
                    int.TryParse(textBox.Text, out data.TS1);
                    break;
                case 4:
                    int.TryParse(textBox.Text, out data.TR2);
                    break;
                case 5:
                    int.TryParse(textBox.Text, out data.TS2);
                    break;
                case 6:
                    int.TryParse(textBox.Text, out data.TR3);
                    break;
                case 7:
                    int.TryParse(textBox.Text, out data.TS3);
                    break;
                case 8:
                    double.TryParse(textBox.Text, out data.PW1);
                    break;
                case 9:
                    double.TryParse(textBox.Text, out data.PW2);
                    break;
                case 10:
                    double.TryParse(textBox.Text, out data.PW3);
                    break;
                case 11:
                    int.TryParse(textBox.Text, out data.SC1);
                    break;
                case 12:
                    int.TryParse(textBox.Text, out data.SC2);
                    break;
                case 13:
                    int.TryParse(textBox.Text, out data.SC3);
                    break;
                case 14:
                    int.TryParse(textBox.Text, out data.shutterNo);
                    break;
                case 15:
                    int.TryParse(textBox.Text, out data.masker);
                    break;
                case 16:
                    double.TryParse(textBox.Text, out data.rate);
                    break;
                case 17:
                    double.TryParse(textBox.Text, out data.density);
                    break;
                case 18:
                    double.TryParse(textBox.Text, out data.ZFactor);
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
