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
    public partial class CheckXtalLife : Form
    {
        private const int XTAL_LIFE_TIMER_INTERVAL = 500;

        private int XtalLifeTarget;
        private XtalLib.IXtal Xtal;
        private System.Windows.Forms.Timer XtalLifeTimer;
        private System.Diagnostics.Stopwatch XtalLifeStopwatch;

        public CheckXtalLife(XtalLib.IXtal xtal, int xtalLife)
        {
            InitializeComponent();

            tbActualValue.Enabled = false;
            tbTargetValue.Enabled = false;
            
            Xtal = xtal;
            XtalLifeTarget = xtalLife;
            Xtal.OpenXtal();

            XtalLifeStopwatch = new System.Diagnostics.Stopwatch();
            XtalLifeTimer = new System.Windows.Forms.Timer();
            XtalLifeTimer.Interval = XTAL_LIFE_TIMER_INTERVAL;
            XtalLifeTimer.Tick += XtalLifeTimerHandler;
            XtalLifeStopwatch.Start();
            XtalLifeTimer.Start();
        }

        private void XtalLifeTimerHandler(object sender, EventArgs e)
        {
            lbTimeElapsed.Text = "確認秒數：" + (XtalLifeStopwatch.ElapsedMilliseconds / 1000);
            double life = Xtal.GetLife();
            tbActualValue.Text = life.ToString();
            tbTargetValue.Text = XtalLifeTarget.ToString();
            if (XtalLifeStopwatch.ElapsedMilliseconds > 5000 && life >= XtalLifeTarget)
            {
                this.Close();
            }
        }

        private void btnSkip_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
