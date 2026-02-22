namespace AutoCoater
{
    partial class PEChart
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
            this.vcPlot = new CoaterLib.VCPlot();
            this.SuspendLayout();
            // 
            // vcPlot
            // 
            this.vcPlot.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.vcPlot.Location = new System.Drawing.Point(12, 12);
            this.vcPlot.Name = "vcPlot";
            this.vcPlot.Size = new System.Drawing.Size(268, 249);
            this.vcPlot.TabIndex = 0;
            this.vcPlot.Text = "vcPlot1";
            // 
            // PEChart
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(292, 273);
            this.Controls.Add(this.vcPlot);
            this.Name = "PEChart";
            this.Text = "PEChart";
            this.ResumeLayout(false);

        }

        #endregion

        private CoaterLib.VCPlot vcPlot;
    }
}