using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoCoater
{
    public partial class CheckPumpTime : Form
    {
        private System.Windows.Forms.Timer MainTimer;
        private System.Diagnostics.Stopwatch MainStopwatch;
        private MainProcess Process;
        private int PumpTimeRemain;

        public CheckPumpTime(MainProcess process)
        {
            InitializeComponent();

            this.Process = process;
            MainStopwatch = new System.Diagnostics.Stopwatch();
            MainStopwatch.Start();
            MainTimer = new System.Windows.Forms.Timer();
            MainTimer.Interval = 1000;
            MainTimer.Tick += MainTimerHandler;
            MainTimer.Start();
        }

        private void MainTimerHandler(object sender, EventArgs e)
        {
            lblVacuumSet.Text = "設定真空：" + Process.dStartVacuum;
            lblCurrentVacuum.Text = "現在真空：" + Process.dCurrentVacuum;
            lblVacuumWait.Text = "等待真空：" + Process.dVacuumWait;

            PumpTimeRemain = Process.iPumpTimeSet - Process.iCurrentPumpTime;
            if (PumpTimeRemain < 0)
            {
                PumpTimeRemain = 0;
            }
            lblPumpTimeSet.Text = "設定時間：" + Process.iPumpTimeSet;
            lblPumpTimeRemain.Text = "剩餘時間：" + PumpTimeRemain;

            if (MainStopwatch.ElapsedMilliseconds > 1000 && Process.dCurrentVacuum <= Process.dStartVacuum
                && (Process.SkipPumpTime || Process.iCurrentPumpTime >= Process.iPumpTimeSet))
            {
                this.Close();
            }
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            Process.SkipPumpTime = true;
        }

        private void CheckPumpTime_FormClosing(object sender, FormClosingEventArgs e)
        {
            Process.SkipPumpTime = true;
        }
    }
}
