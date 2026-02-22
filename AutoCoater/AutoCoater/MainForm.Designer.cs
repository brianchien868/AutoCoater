namespace AutoCoater
{
    partial class MainForm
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
            this.statusBar = new System.Windows.Forms.StatusStrip();
            this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.fileNewMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.fileOpenMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.fileCloseMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.fileExitMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.depositMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.depositStartMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.depositAbortMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.testMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.testPLCMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.testXtalMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.testIonSrcMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formProcessMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formEGunMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formIonSrcMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formPumpTimeMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formConfigMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formTestMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.formXMLMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.plotMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.plotChartJSMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.plotPE8Menu = new System.Windows.Forms.ToolStripMenuItem();
            this.plotDataLogMenu = new System.Windows.Forms.ToolStripMenuItem();
            this.tbStatus = new System.Windows.Forms.TextBox();
            this.scChart = new System.Windows.Forms.SplitContainer();
            this.MainChart = new CoaterLib.VCPlot();
            this.SubChart = new CoaterLib.VCPlot();
            this.scStatus = new System.Windows.Forms.SplitContainer();
            this.lbStep = new System.Windows.Forms.ListBox();
            this.label10 = new System.Windows.Forms.Label();
            this.label9 = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.label14 = new System.Windows.Forms.Label();
            this.label13 = new System.Windows.Forms.Label();
            this.label12 = new System.Windows.Forms.Label();
            this.label11 = new System.Windows.Forms.Label();
            this.tblMain = new System.Windows.Forms.TableLayoutPanel();
            this.statusBar.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scChart)).BeginInit();
            this.scChart.Panel1.SuspendLayout();
            this.scChart.Panel2.SuspendLayout();
            this.scChart.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scStatus)).BeginInit();
            this.scStatus.Panel1.SuspendLayout();
            this.scStatus.Panel2.SuspendLayout();
            this.scStatus.SuspendLayout();
            this.tblMain.SuspendLayout();
            this.SuspendLayout();
            // 
            // statusBar
            // 
            this.statusBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.statusLabel});
            this.statusBar.Location = new System.Drawing.Point(0, 627);
            this.statusBar.Name = "statusBar";
            this.statusBar.Size = new System.Drawing.Size(932, 22);
            this.statusBar.TabIndex = 0;
            this.statusBar.Text = "statusStrip1";
            // 
            // statusLabel
            // 
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(32, 17);
            this.statusLabel.Text = "Status";
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileMenu,
            this.depositMenu,
            this.testMenu,
            this.formMenu,
            this.plotMenu});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.RenderMode = System.Windows.Forms.ToolStripRenderMode.System;
            this.menuStrip1.Size = new System.Drawing.Size(932, 24);
            this.menuStrip1.TabIndex = 1;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // fileMenu
            // 
            this.fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileNewMenu,
            this.fileOpenMenu,
            this.fileCloseMenu,
            this.fileExitMenu});
            this.fileMenu.Name = "fileMenu";
            this.fileMenu.Size = new System.Drawing.Size(55, 20);
            this.fileMenu.Text = "檔案(&F)";
            // 
            // fileNewMenu
            // 
            this.fileNewMenu.Name = "fileNewMenu";
            this.fileNewMenu.Size = new System.Drawing.Size(146, 22);
            this.fileNewMenu.Text = "新增製程檔(&N)";
            this.fileNewMenu.Click += new System.EventHandler(this.fileNewMenu_Click);
            // 
            // fileOpenMenu
            // 
            this.fileOpenMenu.Name = "fileOpenMenu";
            this.fileOpenMenu.Size = new System.Drawing.Size(146, 22);
            this.fileOpenMenu.Text = "開啓製程檔(&O)";
            this.fileOpenMenu.Click += new System.EventHandler(this.fileOpenMenu_Click);
            // 
            // fileCloseMenu
            // 
            this.fileCloseMenu.Name = "fileCloseMenu";
            this.fileCloseMenu.Size = new System.Drawing.Size(146, 22);
            this.fileCloseMenu.Text = "關閉製程檔(&C)";
            this.fileCloseMenu.Click += new System.EventHandler(this.fileCloseMenu_Click);
            // 
            // fileExitMenu
            // 
            this.fileExitMenu.Name = "fileExitMenu";
            this.fileExitMenu.Size = new System.Drawing.Size(146, 22);
            this.fileExitMenu.Text = "結束程式(&X)";
            this.fileExitMenu.Click += new System.EventHandler(this.fileExitMenu_Click);
            // 
            // depositMenu
            // 
            this.depositMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.depositStartMenu,
            this.depositAbortMenu});
            this.depositMenu.Name = "depositMenu";
            this.depositMenu.Size = new System.Drawing.Size(57, 20);
            this.depositMenu.Text = "鍍膜(&D)";
            // 
            // depositStartMenu
            // 
            this.depositStartMenu.Name = "depositStartMenu";
            this.depositStartMenu.Size = new System.Drawing.Size(134, 22);
            this.depositStartMenu.Text = "開始鍍膜(&S)";
            this.depositStartMenu.Click += new System.EventHandler(this.depositStartMenu_Click);
            // 
            // depositAbortMenu
            // 
            this.depositAbortMenu.Name = "depositAbortMenu";
            this.depositAbortMenu.Size = new System.Drawing.Size(134, 22);
            this.depositAbortMenu.Text = "停止鍍膜(&A)";
            this.depositAbortMenu.Click += new System.EventHandler(this.depositAbortMenu_Click);
            // 
            // testMenu
            // 
            this.testMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.testPLCMenu,
            this.testXtalMenu,
            this.testIonSrcMenu});
            this.testMenu.Name = "testMenu";
            this.testMenu.Size = new System.Drawing.Size(56, 20);
            this.testMenu.Text = "測試(&T)";
            // 
            // testPLCMenu
            // 
            this.testPLCMenu.Name = "testPLCMenu";
            this.testPLCMenu.Size = new System.Drawing.Size(101, 22);
            this.testPLCMenu.Text = "PLC";
            this.testPLCMenu.Click += new System.EventHandler(this.testPLCMenu_Click);
            // 
            // testXtalMenu
            // 
            this.testXtalMenu.Name = "testXtalMenu";
            this.testXtalMenu.Size = new System.Drawing.Size(101, 22);
            this.testXtalMenu.Text = "Xtal";
            this.testXtalMenu.Click += new System.EventHandler(this.testXtalMenu_Click);
            // 
            // testIonSrcMenu
            // 
            this.testIonSrcMenu.Name = "testIonSrcMenu";
            this.testIonSrcMenu.Size = new System.Drawing.Size(101, 22);
            this.testIonSrcMenu.Text = "IonSrc";
            this.testIonSrcMenu.Click += new System.EventHandler(this.testIonSrcMenu_Click);
            // 
            // formMenu
            // 
            this.formMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.formProcessMenu,
            this.formEGunMenu,
            this.formIonSrcMenu,
            this.formPumpTimeMenu,
            this.formConfigMenu,
            this.formTestMenu,
            this.formXMLMenu});
            this.formMenu.Name = "formMenu";
            this.formMenu.Size = new System.Drawing.Size(59, 20);
            this.formMenu.Text = "表單(&M)";
            // 
            // formProcessMenu
            // 
            this.formProcessMenu.Name = "formProcessMenu";
            this.formProcessMenu.Size = new System.Drawing.Size(118, 22);
            this.formProcessMenu.Text = "製程";
            this.formProcessMenu.Click += new System.EventHandler(this.formProcessMenu_Click);
            // 
            // formEGunMenu
            // 
            this.formEGunMenu.Name = "formEGunMenu";
            this.formEGunMenu.Size = new System.Drawing.Size(118, 22);
            this.formEGunMenu.Text = "電子槍";
            this.formEGunMenu.Click += new System.EventHandler(this.formEGunMenu_Click);
            // 
            // formIonSrcMenu
            // 
            this.formIonSrcMenu.Name = "formIonSrcMenu";
            this.formIonSrcMenu.Size = new System.Drawing.Size(118, 22);
            this.formIonSrcMenu.Text = "離子源";
            this.formIonSrcMenu.Click += new System.EventHandler(this.formIonSrcMenu_Click);
            // 
            // formPumpTimeMenu
            // 
            this.formPumpTimeMenu.Name = "formPumpTimeMenu";
            this.formPumpTimeMenu.Size = new System.Drawing.Size(118, 22);
            this.formPumpTimeMenu.Text = "排氣時間";
            this.formPumpTimeMenu.Click += new System.EventHandler(this.formPumpTimeMenu_Click);
            // 
            // formConfigMenu
            // 
            this.formConfigMenu.Name = "formConfigMenu";
            this.formConfigMenu.Size = new System.Drawing.Size(118, 22);
            this.formConfigMenu.Text = "設定";
            this.formConfigMenu.Click += new System.EventHandler(this.formConfigMenu_Click);
            // 
            // formTestMenu
            // 
            this.formTestMenu.Name = "formTestMenu";
            this.formTestMenu.Size = new System.Drawing.Size(118, 22);
            this.formTestMenu.Text = "Test";
            this.formTestMenu.Click += new System.EventHandler(this.formTestMenu_Click);
            // 
            // formXMLMenu
            // 
            this.formXMLMenu.Name = "formXMLMenu";
            this.formXMLMenu.Size = new System.Drawing.Size(118, 22);
            this.formXMLMenu.Text = "XML";
            this.formXMLMenu.Click += new System.EventHandler(this.formXMLMenu_Click);
            // 
            // plotMenu
            // 
            this.plotMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.plotChartJSMenu,
            this.plotPE8Menu,
            this.plotDataLogMenu});
            this.plotMenu.Name = "plotMenu";
            this.plotMenu.Size = new System.Drawing.Size(55, 20);
            this.plotMenu.Text = "圖表(&P)";
            // 
            // plotChartJSMenu
            // 
            this.plotChartJSMenu.Name = "plotChartJSMenu";
            this.plotChartJSMenu.Size = new System.Drawing.Size(106, 22);
            this.plotChartJSMenu.Text = "ChartJS";
            this.plotChartJSMenu.Click += new System.EventHandler(this.plotChartJSMenu_Click);
            // 
            // plotPE8Menu
            // 
            this.plotPE8Menu.Name = "plotPE8Menu";
            this.plotPE8Menu.Size = new System.Drawing.Size(106, 22);
            this.plotPE8Menu.Text = "PE8";
            this.plotPE8Menu.Click += new System.EventHandler(this.plotPE8Menu_Click);
            // 
            // plotDataLogMenu
            // 
            this.plotDataLogMenu.Name = "plotDataLogMenu";
            this.plotDataLogMenu.Size = new System.Drawing.Size(106, 22);
            this.plotDataLogMenu.Text = "記錄檔";
            this.plotDataLogMenu.Click += new System.EventHandler(this.plotDataLogMenu_Click);
            // 
            // tbStatus
            // 
            this.tbStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tbStatus.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tbStatus.Location = new System.Drawing.Point(3, 3);
            this.tbStatus.Multiline = true;
            this.tbStatus.Name = "tbStatus";
            this.tbStatus.ReadOnly = true;
            this.tbStatus.Size = new System.Drawing.Size(191, 79);
            this.tbStatus.TabIndex = 3;
            // 
            // scChart
            // 
            this.scChart.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.scChart.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tblMain.SetColumnSpan(this.scChart, 5);
            this.scChart.Location = new System.Drawing.Point(3, 78);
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
            this.scChart.Size = new System.Drawing.Size(699, 516);
            this.scChart.SplitterDistance = 256;
            this.scChart.TabIndex = 8;
            // 
            // MainChart
            // 
            this.MainChart.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.MainChart.Location = new System.Drawing.Point(3, 3);
            this.MainChart.Name = "MainChart";
            this.MainChart.Size = new System.Drawing.Size(691, 248);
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
            this.SubChart.Size = new System.Drawing.Size(691, 248);
            this.SubChart.TabIndex = 0;
            this.SubChart.Text = "vcPlot2";
            // 
            // scStatus
            // 
            this.scStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.scStatus.Location = new System.Drawing.Point(708, 78);
            this.scStatus.Name = "scStatus";
            this.scStatus.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // scStatus.Panel1
            // 
            this.scStatus.Panel1.Controls.Add(this.tbStatus);
            // 
            // scStatus.Panel2
            // 
            this.scStatus.Panel2.Controls.Add(this.lbStep);
            this.scStatus.Size = new System.Drawing.Size(197, 516);
            this.scStatus.SplitterDistance = 85;
            this.scStatus.TabIndex = 9;
            // 
            // lbStep
            // 
            this.lbStep.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lbStep.BackColor = System.Drawing.SystemColors.Control;
            this.lbStep.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lbStep.ForeColor = System.Drawing.SystemColors.WindowText;
            this.lbStep.ItemHeight = 12;
            this.lbStep.Location = new System.Drawing.Point(3, 3);
            this.lbStep.Name = "lbStep";
            this.lbStep.Size = new System.Drawing.Size(191, 398);
            this.lbStep.TabIndex = 3;
            // 
            // label10
            // 
            this.label10.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label10.AutoSize = true;
            this.label10.Location = new System.Drawing.Point(567, 31);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(39, 12);
            this.label10.TabIndex = 9;
            this.label10.Text = "label10";
            // 
            // label9
            // 
            this.label9.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(426, 31);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(33, 12);
            this.label9.TabIndex = 8;
            this.label9.Text = "label9";
            // 
            // label8
            // 
            this.label8.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(285, 31);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(33, 12);
            this.label8.TabIndex = 7;
            this.label8.Text = "label8";
            // 
            // label7
            // 
            this.label7.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(144, 31);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(33, 12);
            this.label7.TabIndex = 6;
            this.label7.Text = "label7";
            // 
            // label6
            // 
            this.label6.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(3, 31);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(33, 12);
            this.label6.TabIndex = 5;
            this.label6.Text = "label6";
            // 
            // label5
            // 
            this.label5.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(567, 6);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(50, 12);
            this.label5.TabIndex = 4;
            this.label5.Text = "操作員 : ";
            // 
            // label4
            // 
            this.label4.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(426, 6);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(38, 12);
            this.label4.TabIndex = 3;
            this.label4.Text = "時間 : ";
            // 
            // label3
            // 
            this.label3.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(285, 6);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(38, 12);
            this.label3.TabIndex = 2;
            this.label3.Text = "日期 : ";
            // 
            // label2
            // 
            this.label2.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(144, 6);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(38, 12);
            this.label2.TabIndex = 1;
            this.label2.Text = "描述 : ";
            // 
            // label1
            // 
            this.label1.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(3, 6);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(74, 12);
            this.label1.TabIndex = 0;
            this.label1.Text = "製程檔名稱 : ";
            // 
            // label14
            // 
            this.label14.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label14.AutoSize = true;
            this.label14.Location = new System.Drawing.Point(426, 56);
            this.label14.Name = "label14";
            this.label14.Size = new System.Drawing.Size(38, 12);
            this.label14.TabIndex = 3;
            this.label14.Text = "補鍍 : ";
            // 
            // label13
            // 
            this.label13.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label13.AutoSize = true;
            this.label13.Location = new System.Drawing.Point(285, 56);
            this.label13.Name = "label13";
            this.label13.Size = new System.Drawing.Size(62, 12);
            this.label13.TabIndex = 2;
            this.label13.Text = "控制方式 : ";
            // 
            // label12
            // 
            this.label12.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label12.AutoSize = true;
            this.label12.Location = new System.Drawing.Point(144, 56);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(62, 12);
            this.label12.TabIndex = 1;
            this.label12.Text = "實際膜厚 : ";
            // 
            // label11
            // 
            this.label11.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.label11.AutoSize = true;
            this.label11.Location = new System.Drawing.Point(3, 56);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(62, 12);
            this.label11.TabIndex = 0;
            this.label11.Text = "設定膜厚 : ";
            // 
            // tblMain
            // 
            this.tblMain.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tblMain.ColumnCount = 6;
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tblMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 203F));
            this.tblMain.Controls.Add(this.label1, 0, 0);
            this.tblMain.Controls.Add(this.scChart, 0, 3);
            this.tblMain.Controls.Add(this.label14, 3, 2);
            this.tblMain.Controls.Add(this.scStatus, 5, 3);
            this.tblMain.Controls.Add(this.label2, 1, 0);
            this.tblMain.Controls.Add(this.label13, 2, 2);
            this.tblMain.Controls.Add(this.label3, 2, 0);
            this.tblMain.Controls.Add(this.label12, 1, 2);
            this.tblMain.Controls.Add(this.label4, 3, 0);
            this.tblMain.Controls.Add(this.label11, 0, 2);
            this.tblMain.Controls.Add(this.label10, 4, 1);
            this.tblMain.Controls.Add(this.label5, 4, 0);
            this.tblMain.Controls.Add(this.label6, 0, 1);
            this.tblMain.Controls.Add(this.label7, 1, 1);
            this.tblMain.Controls.Add(this.label9, 3, 1);
            this.tblMain.Controls.Add(this.label8, 2, 1);
            this.tblMain.Location = new System.Drawing.Point(12, 27);
            this.tblMain.Name = "tblMain";
            this.tblMain.RowCount = 4;
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 25F));
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 25F));
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 25F));
            this.tblMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblMain.Size = new System.Drawing.Size(908, 597);
            this.tblMain.TabIndex = 10;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(932, 649);
            this.Controls.Add(this.tblMain);
            this.Controls.Add(this.statusBar);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainForm";
            this.Text = "Main Form";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.statusBar.ResumeLayout(false);
            this.statusBar.PerformLayout();
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.scChart.Panel1.ResumeLayout(false);
            this.scChart.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scChart)).EndInit();
            this.scChart.ResumeLayout(false);
            this.scStatus.Panel1.ResumeLayout(false);
            this.scStatus.Panel1.PerformLayout();
            this.scStatus.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scStatus)).EndInit();
            this.scStatus.ResumeLayout(false);
            this.tblMain.ResumeLayout(false);
            this.tblMain.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.StatusStrip statusBar;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem depositMenu;
        private System.Windows.Forms.ToolStripMenuItem depositStartMenu;
        private System.Windows.Forms.ToolStripMenuItem depositAbortMenu;
        private System.Windows.Forms.TextBox tbStatus;
        private System.Windows.Forms.SplitContainer scChart;
        private System.Windows.Forms.SplitContainer scStatus;
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        private System.Windows.Forms.ToolStripMenuItem fileNewMenu;
        private System.Windows.Forms.ToolStripMenuItem fileOpenMenu;
        private System.Windows.Forms.ToolStripMenuItem fileCloseMenu;
        private System.Windows.Forms.ToolStripMenuItem fileExitMenu;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label14;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.ToolStripMenuItem testMenu;
        private System.Windows.Forms.ToolStripMenuItem plotMenu;
        private System.Windows.Forms.ToolStripMenuItem plotChartJSMenu;
        private System.Windows.Forms.ListBox lbStep;
        private System.Windows.Forms.ToolStripMenuItem formMenu;
        private System.Windows.Forms.ToolStripMenuItem formProcessMenu;
        private System.Windows.Forms.ToolStripMenuItem formEGunMenu;
        private System.Windows.Forms.ToolStripMenuItem formIonSrcMenu;
        private System.Windows.Forms.ToolStripMenuItem testPLCMenu;
        private System.Windows.Forms.ToolStripMenuItem testXtalMenu;
        private System.Windows.Forms.ToolStripMenuItem testIonSrcMenu;
        private System.Windows.Forms.ToolStripMenuItem formPumpTimeMenu;
        private System.Windows.Forms.ToolStripMenuItem plotPE8Menu;
        private CoaterLib.VCPlot MainChart;
        private CoaterLib.VCPlot SubChart;
        private System.Windows.Forms.ToolStripMenuItem plotDataLogMenu;
        private System.Windows.Forms.ToolStripMenuItem formTestMenu;
        private System.Windows.Forms.TableLayoutPanel tblMain;
        private System.Windows.Forms.ToolStripMenuItem formConfigMenu;
        private System.Windows.Forms.ToolStripMenuItem formXMLMenu;



    }
}

