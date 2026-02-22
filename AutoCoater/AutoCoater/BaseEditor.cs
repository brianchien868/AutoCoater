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
    //public enum EditorAction
    //{
    //    Finished, insert, Delete, MoveUp, MoveDown
    //}

    public partial class BaseEditor : Form
    {
        protected readonly int DATA_COLUMNS;
        protected readonly int PAGE_ROWS = 10;
        protected readonly string CONFIG_DELIMITER = "=";
        protected readonly string COMMENT_DELIMITER = "#";
        protected readonly string DATA_DELIMITER = " ";

        protected string DataFileName;
        protected EditorAction CurrentAction;
        //protected int TotalRows;
        protected int TotalPages;
        protected int CurrentPage;
        protected int RowsChecked;
        protected Comparer<DataObject> DataComparer;
        protected List<DataObject> DataList;

        protected abstract class DataObject
        {
            internal bool selected = false;
            //internal int index;
        }

        public BaseEditor()
        {
            InitializeComponent();

            //InitializeHeaderLayout();
            //InitializeContentLayout();
            //InitializeFooterLayout();
        }

        protected virtual void InitializeHeaderLayout()
        {
        }

        protected virtual void InitializeContentLayout()
        {
        }

        protected virtual void InitializeFooterLayout()
        {
        }

        //protected virtual void SortDataList()
        //{
        //    DataList.Sort(DataComparer);
        //    for (int i = 0; i < DataList.Count; i++)
        //    {
        //        DataObject data = DataList[i];
        //        if (data.index != i + 1)
        //        {
        //            data.index = i + 1;
        //            DataList.RemoveAt(i);
        //            DataList.Insert(i, data);
        //        }
        //    }
        //}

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

        protected virtual void RefreshCurrentPage()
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
            lblTotalRows.Text = "膜層總數：" + DataList.Count;
        }

        protected virtual void LoadDataFile()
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
                lblDataFileName.Text = "檔案名稱：" + file.Name;
                lblTotalRows.Text = "膜層總數：" + DataList.Count;

                //CurrentPage = 1;
                //SortDataList();
                //UpdatePageInfo();
                //RefreshCurrentPage();
            }
            catch (Exception ex)
            {
                VCUtils.Log("BaseEditor -> LoadDataFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        protected virtual void ReadConfig(string config)
        {
        }

        protected virtual void ReadData(string data)
        {
        }

        protected virtual void SaveDataFile()
        {
        }

        protected virtual void ShowDataRow(int index)
        {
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
            //data1.index = row2;
            //data2.index = row1;
            DataList.RemoveAt(row1 - 1);
            DataList.Insert(row1 - 1, data2);
            DataList.RemoveAt(row2 - 1);
            DataList.Insert(row2 - 1, data1);
        }

        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            CurrentPage--;

            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage++;

            ToggleButtonState();
            RefreshCurrentPage();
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

        protected virtual void btnInsert_Click(object sender, EventArgs e)
        {

        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < DataList.Count; i++)
            {
                if (DataList[i].selected)
                {
                    DataList.RemoveAt(i);
                }
            }

            CurrentAction = EditorAction.Delete;
            //SortDataList();
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
            CurrentAction = EditorAction.Finished;
        }

        private void btnNewFile_Click(object sender, EventArgs e)
        {
            
        }

        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog();
            openDialog.Filter = "txt files (*.txt) | *.txt";
            openDialog.RestoreDirectory = true;
            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                DataFileName = openDialog.FileName;
                LoadDataFile();
            }

            CurrentPage = 1;
            //SortDataList();
            UpdatePageInfo();
            ToggleButtonState();
            RefreshCurrentPage();
        }

        private void btnSaveFile_Click(object sender, EventArgs e)
        {
            SaveDataFile();
        }

        private void btnSaveAs_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "txt files (*.txt) | *.txt";
            saveDialog.RestoreDirectory = true;
            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                DataFileName = saveDialog.FileName;
                SaveDataFile();
                FileInfo file = new FileInfo(DataFileName);
                lblDataFileName.Text = "檔案名稱：" + file.Name;
            }
        }

        protected virtual void ComboBoxSelectedIndexChanged(object sender, EventArgs e)
        {
        }

        protected virtual void TextBoxTextChanged(object sender, EventArgs e)
        {
        }

        protected virtual void CheckBoxCheckedChanged(object sender, EventArgs e)
        {
        }
    }
}
