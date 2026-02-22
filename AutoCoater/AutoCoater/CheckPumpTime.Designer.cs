namespace AutoCoater
{
    partial class CheckPumpTime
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
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.gbPumpTime = new System.Windows.Forms.GroupBox();
            this.lblPumpTimeRemain = new System.Windows.Forms.Label();
            this.lblPumpTimeSet = new System.Windows.Forms.Label();
            this.btnSkip = new System.Windows.Forms.Button();
            this.gbVacuum = new System.Windows.Forms.GroupBox();
            this.lblVacuumWait = new System.Windows.Forms.Label();
            this.lblCurrentVacuum = new System.Windows.Forms.Label();
            this.lblVacuumSet = new System.Windows.Forms.Label();
            this.tableLayoutPanel1.SuspendLayout();
            this.gbPumpTime.SuspendLayout();
            this.gbVacuum.SuspendLayout();
            this.SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanel1.Controls.Add(this.gbPumpTime, 0, 1);
            this.tableLayoutPanel1.Controls.Add(this.btnSkip, 1, 1);
            this.tableLayoutPanel1.Controls.Add(this.gbVacuum, 0, 0);
            this.tableLayoutPanel1.Location = new System.Drawing.Point(12, 12);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 2;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(368, 299);
            this.tableLayoutPanel1.TabIndex = 0;
            // 
            // gbPumpTime
            // 
            this.gbPumpTime.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbPumpTime.Controls.Add(this.lblPumpTimeRemain);
            this.gbPumpTime.Controls.Add(this.lblPumpTimeSet);
            this.gbPumpTime.Font = new System.Drawing.Font("新細明體", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.gbPumpTime.Location = new System.Drawing.Point(3, 182);
            this.gbPumpTime.Name = "gbPumpTime";
            this.gbPumpTime.Size = new System.Drawing.Size(281, 114);
            this.gbPumpTime.TabIndex = 1;
            this.gbPumpTime.TabStop = false;
            this.gbPumpTime.Text = "排氣時間";
            // 
            // lblPumpTimeRemain
            // 
            this.lblPumpTimeRemain.AutoSize = true;
            this.lblPumpTimeRemain.Location = new System.Drawing.Point(20, 71);
            this.lblPumpTimeRemain.Name = "lblPumpTimeRemain";
            this.lblPumpTimeRemain.Size = new System.Drawing.Size(88, 16);
            this.lblPumpTimeRemain.TabIndex = 1;
            this.lblPumpTimeRemain.Text = "剩餘時間：";
            // 
            // lblPumpTimeSet
            // 
            this.lblPumpTimeSet.AutoSize = true;
            this.lblPumpTimeSet.Location = new System.Drawing.Point(20, 39);
            this.lblPumpTimeSet.Name = "lblPumpTimeSet";
            this.lblPumpTimeSet.Size = new System.Drawing.Size(88, 16);
            this.lblPumpTimeSet.TabIndex = 0;
            this.lblPumpTimeSet.Text = "設定時間：";
            // 
            // btnSkip
            // 
            this.btnSkip.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.btnSkip.Font = new System.Drawing.Font("新細明體", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.btnSkip.Location = new System.Drawing.Point(290, 227);
            this.btnSkip.Name = "btnSkip";
            this.btnSkip.Size = new System.Drawing.Size(75, 23);
            this.btnSkip.TabIndex = 2;
            this.btnSkip.Text = "省略";
            this.btnSkip.UseVisualStyleBackColor = true;
            this.btnSkip.Click += new System.EventHandler(this.btnSkip_Click);
            // 
            // gbVacuum
            // 
            this.gbVacuum.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tableLayoutPanel1.SetColumnSpan(this.gbVacuum, 2);
            this.gbVacuum.Controls.Add(this.lblVacuumWait);
            this.gbVacuum.Controls.Add(this.lblCurrentVacuum);
            this.gbVacuum.Controls.Add(this.lblVacuumSet);
            this.gbVacuum.Font = new System.Drawing.Font("新細明體", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.gbVacuum.Location = new System.Drawing.Point(3, 3);
            this.gbVacuum.Name = "gbVacuum";
            this.gbVacuum.Size = new System.Drawing.Size(362, 173);
            this.gbVacuum.TabIndex = 0;
            this.gbVacuum.TabStop = false;
            this.gbVacuum.Text = "真空度";
            // 
            // lblVacuumWait
            // 
            this.lblVacuumWait.AutoSize = true;
            this.lblVacuumWait.Location = new System.Drawing.Point(20, 105);
            this.lblVacuumWait.Name = "lblVacuumWait";
            this.lblVacuumWait.Size = new System.Drawing.Size(88, 16);
            this.lblVacuumWait.TabIndex = 2;
            this.lblVacuumWait.Text = "等待真空：";
            // 
            // lblCurrentVacuum
            // 
            this.lblCurrentVacuum.AutoSize = true;
            this.lblCurrentVacuum.Location = new System.Drawing.Point(20, 70);
            this.lblCurrentVacuum.Name = "lblCurrentVacuum";
            this.lblCurrentVacuum.Size = new System.Drawing.Size(88, 16);
            this.lblCurrentVacuum.TabIndex = 1;
            this.lblCurrentVacuum.Text = "現在真空：";
            // 
            // lblVacuumSet
            // 
            this.lblVacuumSet.AutoSize = true;
            this.lblVacuumSet.Location = new System.Drawing.Point(20, 37);
            this.lblVacuumSet.Name = "lblVacuumSet";
            this.lblVacuumSet.Size = new System.Drawing.Size(88, 16);
            this.lblVacuumSet.TabIndex = 0;
            this.lblVacuumSet.Text = "設定真空：";
            // 
            // CheckPumpTime
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(392, 323);
            this.Controls.Add(this.tableLayoutPanel1);
            this.MaximumSize = new System.Drawing.Size(400, 350);
            this.MinimumSize = new System.Drawing.Size(400, 350);
            this.Name = "CheckPumpTime";
            this.Text = "CheckPumpTime";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.CheckPumpTime_FormClosing);
            this.tableLayoutPanel1.ResumeLayout(false);
            this.gbPumpTime.ResumeLayout(false);
            this.gbPumpTime.PerformLayout();
            this.gbVacuum.ResumeLayout(false);
            this.gbVacuum.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.GroupBox gbVacuum;
        private System.Windows.Forms.GroupBox gbPumpTime;
        private System.Windows.Forms.Button btnSkip;
        private System.Windows.Forms.Label lblPumpTimeRemain;
        private System.Windows.Forms.Label lblPumpTimeSet;
        private System.Windows.Forms.Label lblVacuumWait;
        private System.Windows.Forms.Label lblCurrentVacuum;
        private System.Windows.Forms.Label lblVacuumSet;
    }
}