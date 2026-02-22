namespace IonSrcLib
{
    partial class ConfigForm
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
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.tbPortName = new System.Windows.Forms.TextBox();
            this.tbBaudRate = new System.Windows.Forms.TextBox();
            this.tbReadTimeout = new System.Windows.Forms.TextBox();
            this.tbWriteTimeout = new System.Windows.Forms.TextBox();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.label6 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.tbVoltageTolerance = new System.Windows.Forms.TextBox();
            this.tbCurrentTolerance = new System.Windows.Forms.TextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.tbFlowTolerance = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(12, 9);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(54, 12);
            this.label1.TabIndex = 0;
            this.label1.Text = "Port Name";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(12, 49);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(54, 12);
            this.label2.TabIndex = 1;
            this.label2.Text = "Baud Rate";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(12, 89);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(71, 12);
            this.label3.TabIndex = 2;
            this.label3.Text = "Read Timeout";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(12, 129);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(73, 12);
            this.label4.TabIndex = 3;
            this.label4.Text = "Write Timeout";
            // 
            // tbPortName
            // 
            this.tbPortName.Location = new System.Drawing.Point(106, 6);
            this.tbPortName.Name = "tbPortName";
            this.tbPortName.Size = new System.Drawing.Size(100, 22);
            this.tbPortName.TabIndex = 5;
            // 
            // tbBaudRate
            // 
            this.tbBaudRate.Location = new System.Drawing.Point(106, 46);
            this.tbBaudRate.Name = "tbBaudRate";
            this.tbBaudRate.Size = new System.Drawing.Size(100, 22);
            this.tbBaudRate.TabIndex = 6;
            // 
            // tbReadTimeout
            // 
            this.tbReadTimeout.Location = new System.Drawing.Point(106, 86);
            this.tbReadTimeout.Name = "tbReadTimeout";
            this.tbReadTimeout.Size = new System.Drawing.Size(100, 22);
            this.tbReadTimeout.TabIndex = 7;
            // 
            // tbWriteTimeout
            // 
            this.tbWriteTimeout.Location = new System.Drawing.Point(106, 126);
            this.tbWriteTimeout.Name = "tbWriteTimeout";
            this.tbWriteTimeout.Size = new System.Drawing.Size(100, 22);
            this.tbWriteTimeout.TabIndex = 8;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(301, 172);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(75, 23);
            this.btnCancel.TabIndex = 10;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(382, 172);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(75, 23);
            this.btnSave.TabIndex = 11;
            this.btnSave.Text = "Save";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(239, 9);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(90, 12);
            this.label6.TabIndex = 12;
            this.label6.Text = "Voltage Tolerance";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(239, 49);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(90, 12);
            this.label7.TabIndex = 13;
            this.label7.Text = "Current Tolerance";
            // 
            // tbVoltageTolerance
            // 
            this.tbVoltageTolerance.Location = new System.Drawing.Point(357, 6);
            this.tbVoltageTolerance.Name = "tbVoltageTolerance";
            this.tbVoltageTolerance.Size = new System.Drawing.Size(100, 22);
            this.tbVoltageTolerance.TabIndex = 14;
            // 
            // tbCurrentTolerance
            // 
            this.tbCurrentTolerance.Location = new System.Drawing.Point(357, 46);
            this.tbCurrentTolerance.Name = "tbCurrentTolerance";
            this.tbCurrentTolerance.Size = new System.Drawing.Size(100, 22);
            this.tbCurrentTolerance.TabIndex = 15;
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(239, 89);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(77, 12);
            this.label8.TabIndex = 16;
            this.label8.Text = "Flow Tolerance";
            // 
            // tbFlowTolerance
            // 
            this.tbFlowTolerance.Location = new System.Drawing.Point(357, 86);
            this.tbFlowTolerance.Name = "tbFlowTolerance";
            this.tbFlowTolerance.Size = new System.Drawing.Size(100, 22);
            this.tbFlowTolerance.TabIndex = 17;
            // 
            // ConfigForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(469, 207);
            this.Controls.Add(this.tbFlowTolerance);
            this.Controls.Add(this.label8);
            this.Controls.Add(this.tbCurrentTolerance);
            this.Controls.Add(this.tbVoltageTolerance);
            this.Controls.Add(this.label7);
            this.Controls.Add(this.label6);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.tbWriteTimeout);
            this.Controls.Add(this.tbReadTimeout);
            this.Controls.Add(this.tbBaudRate);
            this.Controls.Add(this.tbPortName);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Name = "ConfigForm";
            this.Text = "ConfigForm";
            this.Load += new System.EventHandler(this.ConfigForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TextBox tbPortName;
        private System.Windows.Forms.TextBox tbBaudRate;
        private System.Windows.Forms.TextBox tbReadTimeout;
        private System.Windows.Forms.TextBox tbWriteTimeout;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox tbVoltageTolerance;
        private System.Windows.Forms.TextBox tbCurrentTolerance;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.TextBox tbFlowTolerance;
    }
}