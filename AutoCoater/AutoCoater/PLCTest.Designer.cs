namespace AutoCoater
{
    partial class PLCTest
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.tblMain = new System.Windows.Forms.TableLayoutPanel();
            this.lblInfo = new System.Windows.Forms.Label();
            this.btnSend = new System.Windows.Forms.Button();
            this.scChart = new System.Windows.Forms.SplitContainer();
            this.MainChart = new CoaterLib.VCPlot();
            this.SubChart = new CoaterLib.VCPlot();
            this.tbValue = new System.Windows.Forms.TextBox();
            this.lblValue = new System.Windows.Forms.Label();
            this.tbCommand = new System.Windows.Forms.TextBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.cbCommandList = new System.Windows.Forms.ComboBox();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnReset = new System.Windows.Forms.Button();
            this.lblCommand = new System.Windows.Forms.Label();
            this.btnStop = new System.Windows.Forms.Button();
            this.tbLog = new System.Windows.Forms.TextBox();
            this.tblMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scChart)).BeginInit();
            this.scChart.Panel1.SuspendLayout();
            this.scChart.Panel2.SuspendLayout();
            this.scChart.SuspendLayout();
            this.SuspendLayout();
            // 
            // tblMain
            // 
            this.tblMain.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tblMain.ColumnCount = 6;
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 200F));
            this.tblMain.Controls.Add(this.lblInfo, 4, 5);
            this.tblMain.Controls.Add(this.btnSend, 5, 4);
            this.tblMain.Controls.Add(this.scChart, 0, 0);
            this.tblMain.Controls.Add(this.tbValue, 5, 3);
            this.tblMain.Controls.Add(this.lblValue, 4, 3);
            this.tblMain.Controls.Add(this.tbCommand, 5, 2);
            this.tblMain.Controls.Add(this.btnConnect, 0, 5);
            this.tblMain.Controls.Add(this.cbCommandList, 4, 1);
            this.tblMain.Controls.Add(this.btnStart, 1, 5);
            this.tblMain.Controls.Add(this.btnReset, 2, 5);
            this.tblMain.Controls.Add(this.lblCommand, 4, 2);
            this.tblMain.Controls.Add(this.btnStop, 3, 5);
            this.tblMain.Controls.Add(this.tbLog, 4, 0);
            this.tblMain.Location = new System.Drawing.Point(12, 12);
            this.tblMain.Name = "tblMain";
            this.tblMain.RowCount = 6;
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tblMain.Size = new System.Drawing.Size(738, 468);
            this.tblMain.TabIndex = 0;
            // 
            // lblInfo
            // 
            this.lblInfo.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblInfo.AutoSize = true;
            this.tblMain.SetColumnSpan(this.lblInfo, 2);
            this.lblInfo.Location = new System.Drawing.Point(479, 447);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(25, 12);
            this.lblInfo.TabIndex = 10;
            this.lblInfo.Text = "Info";
            // 
            // btnSend
            // 
            this.btnSend.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnSend.Location = new System.Drawing.Point(660, 413);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(75, 23);
            this.btnSend.TabIndex = 7;
            this.btnSend.Text = "Send";
            this.btnSend.UseVisualStyleBackColor = true;
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // scChart
            // 
            this.scChart.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.scChart.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tblMain.SetColumnSpan(this.scChart, 4);
            this.scChart.Location = new System.Drawing.Point(3, 3);
            this.scChart.Name = "scChart";
            this.scChart.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // scChart.Panel1
            // 
            this.scChart.Panel1.Controls.Add(this.MainChart);
            // 
            // scChart.Panel2
            // 
            this.scChart.Panel2.Controls.Add(this.SubChart);
            this.tblMain.SetRowSpan(this.scChart, 5);
            this.scChart.Size = new System.Drawing.Size(470, 433);
            this.scChart.SplitterDistance = 216;
            this.scChart.TabIndex = 11;
            // 
            // MainChart
            // 
            this.MainChart.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.MainChart.Location = new System.Drawing.Point(3, 3);
            this.MainChart.Name = "MainChart";
            this.MainChart.Size = new System.Drawing.Size(462, 208);
            this.MainChart.TabIndex = 0;
            this.MainChart.Text = "vcPlot1";
            // 
            // SubChart
            // 
            this.SubChart.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SubChart.Location = new System.Drawing.Point(3, 3);
            this.SubChart.Name = "SubChart";
            this.SubChart.Size = new System.Drawing.Size(462, 205);
            this.SubChart.TabIndex = 1;
            this.SubChart.Text = "vcPlot2";
            // 
            // tbValue
            // 
            this.tbValue.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.tbValue.Location = new System.Drawing.Point(541, 385);
            this.tbValue.Name = "tbValue";
            this.tbValue.Size = new System.Drawing.Size(194, 22);
            this.tbValue.TabIndex = 6;
            // 
            // lblValue
            // 
            this.lblValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblValue.AutoSize = true;
            this.lblValue.Location = new System.Drawing.Point(479, 390);
            this.lblValue.Name = "lblValue";
            this.lblValue.Size = new System.Drawing.Size(32, 12);
            this.lblValue.TabIndex = 9;
            this.lblValue.Text = "Value";
            // 
            // tbCommand
            // 
            this.tbCommand.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.tbCommand.Location = new System.Drawing.Point(541, 357);
            this.tbCommand.Name = "tbCommand";
            this.tbCommand.Size = new System.Drawing.Size(194, 22);
            this.tbCommand.TabIndex = 5;
            // 
            // btnConnect
            // 
            this.btnConnect.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnConnect.Location = new System.Drawing.Point(22, 442);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(75, 23);
            this.btnConnect.TabIndex = 2;
            this.btnConnect.Text = "Connect";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // cbCommandList
            // 
            this.cbCommandList.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.tblMain.SetColumnSpan(this.cbCommandList, 2);
            this.cbCommandList.FormattingEnabled = true;
            this.cbCommandList.Location = new System.Drawing.Point(479, 331);
            this.cbCommandList.Name = "cbCommandList";
            this.cbCommandList.Size = new System.Drawing.Size(256, 20);
            this.cbCommandList.TabIndex = 4;
            this.cbCommandList.SelectedIndexChanged += new System.EventHandler(this.cbCommandList_SelectedIndexChanged);
            // 
            // btnStart
            // 
            this.btnStart.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnStart.Location = new System.Drawing.Point(141, 442);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(75, 23);
            this.btnStart.TabIndex = 3;
            this.btnStart.Text = "Start";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // btnReset
            // 
            this.btnReset.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnReset.Location = new System.Drawing.Point(260, 442);
            this.btnReset.Name = "btnReset";
            this.btnReset.Size = new System.Drawing.Size(75, 23);
            this.btnReset.TabIndex = 4;
            this.btnReset.Text = "Reset";
            this.btnReset.UseVisualStyleBackColor = true;
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            // 
            // lblCommand
            // 
            this.lblCommand.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblCommand.AutoSize = true;
            this.lblCommand.Location = new System.Drawing.Point(479, 362);
            this.lblCommand.Name = "lblCommand";
            this.lblCommand.Size = new System.Drawing.Size(54, 12);
            this.lblCommand.TabIndex = 8;
            this.lblCommand.Text = "Command";
            // 
            // btnStop
            // 
            this.btnStop.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnStop.Location = new System.Drawing.Point(379, 442);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(75, 23);
            this.btnStop.TabIndex = 5;
            this.btnStop.Text = "Stop";
            this.btnStop.UseVisualStyleBackColor = true;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            // 
            // tbLog
            // 
            this.tbLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tblMain.SetColumnSpan(this.tbLog, 2);
            this.tbLog.Location = new System.Drawing.Point(479, 3);
            this.tbLog.Multiline = true;
            this.tbLog.Name = "tbLog";
            this.tbLog.Size = new System.Drawing.Size(256, 322);
            this.tbLog.TabIndex = 3;
            // 
            // PLCTest
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(762, 492);
            this.Controls.Add(this.tblMain);
            this.Name = "PLCTest";
            this.Text = "PLCTest";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.PLCTest_FormClosing);
            this.tblMain.ResumeLayout(false);
            this.tblMain.PerformLayout();
            this.scChart.Panel1.ResumeLayout(false);
            this.scChart.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scChart)).EndInit();
            this.scChart.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tblMain;
        private CoaterLib.VCPlot MainChart;
        private CoaterLib.VCPlot SubChart;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnReset;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.TextBox tbLog;
        private System.Windows.Forms.ComboBox cbCommandList;
        private System.Windows.Forms.TextBox tbCommand;
        private System.Windows.Forms.TextBox tbValue;
        private System.Windows.Forms.Button btnSend;
        private System.Windows.Forms.Label lblCommand;
        private System.Windows.Forms.Label lblValue;
        private System.Windows.Forms.Label lblInfo;
        private System.Windows.Forms.SplitContainer scChart;

    }
}