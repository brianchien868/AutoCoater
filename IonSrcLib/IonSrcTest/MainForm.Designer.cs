namespace IonSrcLib
{
    partial class MainForm
    {
        /// <summary>
        /// 設計工具所需的變數。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清除任何使用中的資源。
        /// </summary>
        /// <param name="disposing">如果應該處置 Managed 資源則為 true，否則為 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form 設計工具產生的程式碼

        /// <summary>
        /// 此為設計工具支援所需的方法 - 請勿使用程式碼編輯器
        /// 修改這個方法的內容。
        /// </summary>
        private void InitializeComponent()
        {
            this.CommandBox = new System.Windows.Forms.ComboBox();
            this.tbCommand = new System.Windows.Forms.TextBox();
            this.tbValue = new System.Windows.Forms.TextBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnSend = new System.Windows.Forms.Button();
            this.btnConfig = new System.Windows.Forms.Button();
            this.btnReload = new System.Windows.Forms.Button();
            this.tbAnodeVoltage = new System.Windows.Forms.TextBox();
            this.tbAnodeCurrent = new System.Windows.Forms.TextBox();
            this.tbFilamentCurrent = new System.Windows.Forms.TextBox();
            this.tbNeutCurrent = new System.Windows.Forms.TextBox();
            this.tbGas1Flow = new System.Windows.Forms.TextBox();
            this.tbGas2Flow = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.btnBeam = new System.Windows.Forms.Button();
            this.label7 = new System.Windows.Forms.Label();
            this.tbEmisCurrent = new System.Windows.Forms.TextBox();
            this.CurrentChart = new Gigasoft.ProEssentials.Pesgo();
            this.FlowChart = new Gigasoft.ProEssentials.Pesgo();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.label10 = new System.Windows.Forms.Label();
            this.label9 = new System.Windows.Forms.Label();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.StatusBar = new System.Windows.Forms.StatusStrip();
            this.lStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.StatusBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            this.SuspendLayout();
            // 
            // CommandBox
            // 
            this.CommandBox.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.CommandBox.FormattingEnabled = true;
            this.CommandBox.Location = new System.Drawing.Point(76, 23);
            this.CommandBox.Name = "CommandBox";
            this.CommandBox.Size = new System.Drawing.Size(200, 20);
            this.CommandBox.TabIndex = 0;
            this.CommandBox.SelectedIndexChanged += new System.EventHandler(this.CommandBox_SelectedIndexChanged);
            // 
            // tbCommand
            // 
            this.tbCommand.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.tbCommand.Location = new System.Drawing.Point(76, 52);
            this.tbCommand.Name = "tbCommand";
            this.tbCommand.Size = new System.Drawing.Size(200, 22);
            this.tbCommand.TabIndex = 1;
            // 
            // tbValue
            // 
            this.tbValue.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.tbValue.Location = new System.Drawing.Point(76, 81);
            this.tbValue.Name = "tbValue";
            this.tbValue.Size = new System.Drawing.Size(120, 22);
            this.tbValue.TabIndex = 2;
            // 
            // btnConnect
            // 
            this.btnConnect.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnConnect.Location = new System.Drawing.Point(282, 21);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(75, 23);
            this.btnConnect.TabIndex = 3;
            this.btnConnect.Text = "Connect";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // btnSend
            // 
            this.btnSend.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnSend.Location = new System.Drawing.Point(201, 79);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(75, 23);
            this.btnSend.TabIndex = 4;
            this.btnSend.Text = "Send";
            this.btnSend.UseVisualStyleBackColor = true;
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // btnConfig
            // 
            this.btnConfig.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnConfig.Location = new System.Drawing.Point(282, 50);
            this.btnConfig.Name = "btnConfig";
            this.btnConfig.Size = new System.Drawing.Size(75, 23);
            this.btnConfig.TabIndex = 7;
            this.btnConfig.Text = "Config";
            this.btnConfig.UseVisualStyleBackColor = true;
            this.btnConfig.Click += new System.EventHandler(this.btnConfig_Click);
            // 
            // btnReload
            // 
            this.btnReload.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnReload.Location = new System.Drawing.Point(282, 79);
            this.btnReload.Name = "btnReload";
            this.btnReload.Size = new System.Drawing.Size(75, 23);
            this.btnReload.TabIndex = 8;
            this.btnReload.Text = "Reload";
            this.btnReload.UseVisualStyleBackColor = true;
            this.btnReload.Click += new System.EventHandler(this.btnReload_Click);
            // 
            // tbAnodeVoltage
            // 
            this.tbAnodeVoltage.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbAnodeVoltage.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbAnodeVoltage.Enabled = false;
            this.tbAnodeVoltage.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbAnodeVoltage.Location = new System.Drawing.Point(6, 33);
            this.tbAnodeVoltage.Name = "tbAnodeVoltage";
            this.tbAnodeVoltage.Size = new System.Drawing.Size(100, 22);
            this.tbAnodeVoltage.TabIndex = 9;
            // 
            // tbAnodeCurrent
            // 
            this.tbAnodeCurrent.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbAnodeCurrent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbAnodeCurrent.Enabled = false;
            this.tbAnodeCurrent.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbAnodeCurrent.Location = new System.Drawing.Point(112, 33);
            this.tbAnodeCurrent.Name = "tbAnodeCurrent";
            this.tbAnodeCurrent.Size = new System.Drawing.Size(100, 22);
            this.tbAnodeCurrent.TabIndex = 10;
            // 
            // tbFilamentCurrent
            // 
            this.tbFilamentCurrent.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbFilamentCurrent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbFilamentCurrent.Enabled = false;
            this.tbFilamentCurrent.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbFilamentCurrent.Location = new System.Drawing.Point(6, 73);
            this.tbFilamentCurrent.Name = "tbFilamentCurrent";
            this.tbFilamentCurrent.Size = new System.Drawing.Size(100, 22);
            this.tbFilamentCurrent.TabIndex = 11;
            // 
            // tbNeutCurrent
            // 
            this.tbNeutCurrent.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbNeutCurrent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbNeutCurrent.Enabled = false;
            this.tbNeutCurrent.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbNeutCurrent.Location = new System.Drawing.Point(218, 73);
            this.tbNeutCurrent.Name = "tbNeutCurrent";
            this.tbNeutCurrent.Size = new System.Drawing.Size(100, 22);
            this.tbNeutCurrent.TabIndex = 12;
            // 
            // tbGas1Flow
            // 
            this.tbGas1Flow.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbGas1Flow.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbGas1Flow.Enabled = false;
            this.tbGas1Flow.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbGas1Flow.Location = new System.Drawing.Point(6, 113);
            this.tbGas1Flow.Name = "tbGas1Flow";
            this.tbGas1Flow.Size = new System.Drawing.Size(100, 22);
            this.tbGas1Flow.TabIndex = 13;
            // 
            // tbGas2Flow
            // 
            this.tbGas2Flow.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbGas2Flow.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbGas2Flow.Enabled = false;
            this.tbGas2Flow.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbGas2Flow.Location = new System.Drawing.Point(112, 113);
            this.tbGas2Flow.Name = "tbGas2Flow";
            this.tbGas2Flow.Size = new System.Drawing.Size(100, 22);
            this.tbGas2Flow.TabIndex = 14;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label1.Location = new System.Drawing.Point(6, 18);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(75, 12);
            this.label1.TabIndex = 15;
            this.label1.Text = "Anode Voltage";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label2.Location = new System.Drawing.Point(114, 18);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(75, 12);
            this.label2.TabIndex = 16;
            this.label2.Text = "Anode Current";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label3.Location = new System.Drawing.Point(6, 58);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(84, 12);
            this.label3.TabIndex = 17;
            this.label3.Text = "Filament Current";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label4.Location = new System.Drawing.Point(223, 58);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(66, 12);
            this.label4.TabIndex = 18;
            this.label4.Text = "Neut Current";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label5.Location = new System.Drawing.Point(6, 98);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(57, 12);
            this.label5.TabIndex = 19;
            this.label5.Text = "Gas 1 Flow";
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label6.Location = new System.Drawing.Point(114, 98);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(57, 12);
            this.label6.TabIndex = 20;
            this.label6.Text = "Gas 2 Flow";
            // 
            // btnBeam
            // 
            this.btnBeam.Enabled = false;
            this.btnBeam.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnBeam.Location = new System.Drawing.Point(218, 111);
            this.btnBeam.Name = "btnBeam";
            this.btnBeam.Size = new System.Drawing.Size(75, 23);
            this.btnBeam.TabIndex = 21;
            this.btnBeam.Text = "Beam On";
            this.btnBeam.UseVisualStyleBackColor = true;
            this.btnBeam.Click += new System.EventHandler(this.btnBeam_Click);
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label7.Location = new System.Drawing.Point(114, 58);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(67, 12);
            this.label7.TabIndex = 22;
            this.label7.Text = "Emis Current";
            // 
            // tbEmisCurrent
            // 
            this.tbEmisCurrent.BackColor = System.Drawing.Color.PaleTurquoise;
            this.tbEmisCurrent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbEmisCurrent.Enabled = false;
            this.tbEmisCurrent.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbEmisCurrent.Location = new System.Drawing.Point(112, 73);
            this.tbEmisCurrent.Name = "tbEmisCurrent";
            this.tbEmisCurrent.Size = new System.Drawing.Size(100, 22);
            this.tbEmisCurrent.TabIndex = 23;
            // 
            // CurrentChart
            // 
            this.CurrentChart.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.CurrentChart.Location = new System.Drawing.Point(15, 18);
            this.CurrentChart.Name = "CurrentChart";
            this.CurrentChart.Size = new System.Drawing.Size(351, 227);
            this.CurrentChart.TabIndex = 25;
            this.CurrentChart.Text = "pesgo1";
            // 
            // FlowChart
            // 
            this.FlowChart.Location = new System.Drawing.Point(13, 18);
            this.FlowChart.Name = "FlowChart";
            this.FlowChart.Size = new System.Drawing.Size(350, 227);
            this.FlowChart.TabIndex = 26;
            this.FlowChart.Text = "pesgo2";
            // 
            // groupBox1
            // 
            this.groupBox1.BackColor = System.Drawing.SystemColors.Control;
            this.groupBox1.Controls.Add(this.label10);
            this.groupBox1.Controls.Add(this.label9);
            this.groupBox1.Controls.Add(this.CommandBox);
            this.groupBox1.Controls.Add(this.tbCommand);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Controls.Add(this.tbValue);
            this.groupBox1.Controls.Add(this.btnConnect);
            this.groupBox1.Controls.Add(this.btnReload);
            this.groupBox1.Controls.Add(this.btnConfig);
            this.groupBox1.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.groupBox1.Location = new System.Drawing.Point(409, 278);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(363, 149);
            this.groupBox1.TabIndex = 27;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Function";
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label10.Location = new System.Drawing.Point(6, 84);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(32, 12);
            this.label10.TabIndex = 28;
            this.label10.Text = "Value";
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.label9.Location = new System.Drawing.Point(6, 55);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(54, 12);
            this.label9.TabIndex = 27;
            this.label9.Text = "Command";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.label1);
            this.groupBox2.Controls.Add(this.tbAnodeVoltage);
            this.groupBox2.Controls.Add(this.label2);
            this.groupBox2.Controls.Add(this.tbAnodeCurrent);
            this.groupBox2.Controls.Add(this.label3);
            this.groupBox2.Controls.Add(this.btnBeam);
            this.groupBox2.Controls.Add(this.tbEmisCurrent);
            this.groupBox2.Controls.Add(this.tbGas2Flow);
            this.groupBox2.Controls.Add(this.label6);
            this.groupBox2.Controls.Add(this.tbFilamentCurrent);
            this.groupBox2.Controls.Add(this.label5);
            this.groupBox2.Controls.Add(this.tbGas1Flow);
            this.groupBox2.Controls.Add(this.label7);
            this.groupBox2.Controls.Add(this.label4);
            this.groupBox2.Controls.Add(this.tbNeutCurrent);
            this.groupBox2.Font = new System.Drawing.Font("新細明體", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.groupBox2.Location = new System.Drawing.Point(12, 278);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(366, 149);
            this.groupBox2.TabIndex = 28;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Status";
            // 
            // StatusBar
            // 
            this.StatusBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lStatus});
            this.StatusBar.Location = new System.Drawing.Point(0, 441);
            this.StatusBar.Name = "StatusBar";
            this.StatusBar.Size = new System.Drawing.Size(784, 22);
            this.StatusBar.TabIndex = 29;
            this.StatusBar.Text = "statusStrip1";
            // 
            // lStatus
            // 
            this.lStatus.Name = "lStatus";
            this.lStatus.Size = new System.Drawing.Size(0, 17);
            // 
            // splitContainer1
            // 
            this.splitContainer1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.splitContainer1.IsSplitterFixed = true;
            this.splitContainer1.Location = new System.Drawing.Point(12, 12);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.CurrentChart);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.FlowChart);
            this.splitContainer1.Size = new System.Drawing.Size(760, 260);
            this.splitContainer1.SplitterDistance = 380;
            this.splitContainer1.TabIndex = 30;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(784, 463);
            this.Controls.Add(this.splitContainer1);
            this.Controls.Add(this.StatusBar);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Name = "MainForm";
            this.Text = "IonSrc Test";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.StatusBar.ResumeLayout(false);
            this.StatusBar.PerformLayout();
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ComboBox CommandBox;
        private System.Windows.Forms.TextBox tbCommand;
        private System.Windows.Forms.TextBox tbValue;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnSend;
        private System.Windows.Forms.Button btnConfig;
        private System.Windows.Forms.Button btnReload;
        private System.Windows.Forms.TextBox tbAnodeVoltage;
        private System.Windows.Forms.TextBox tbAnodeCurrent;
        private System.Windows.Forms.TextBox tbFilamentCurrent;
        private System.Windows.Forms.TextBox tbNeutCurrent;
        private System.Windows.Forms.TextBox tbGas1Flow;
        private System.Windows.Forms.TextBox tbGas2Flow;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button btnBeam;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox tbEmisCurrent;
        private Gigasoft.ProEssentials.Pesgo CurrentChart;
        private Gigasoft.ProEssentials.Pesgo FlowChart;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.StatusStrip StatusBar;
        private System.Windows.Forms.ToolStripStatusLabel lStatus;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.Label label9;
    }
}

