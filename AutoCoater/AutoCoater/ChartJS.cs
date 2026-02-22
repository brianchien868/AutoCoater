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
using System.Threading;

namespace AutoCoater
{
    public partial class ChartJS : Form
    {
        private Random rand;
        private System.Diagnostics.Stopwatch DataStopWatch = new System.Diagnostics.Stopwatch();
        private System.Windows.Forms.Timer DataTimer = new System.Windows.Forms.Timer();
        private int Points = 0;
        private int SyncPoint = 0;
        private bool DocumentLoaded = false;

        public ChartJS()
        {
            InitializeComponent();

            rand = new Random(DateTime.Now.Millisecond);
            string currentDir = Directory.GetCurrentDirectory();
            Uri uri = new Uri(string.Format("file:///{0}/ChartJS.html", currentDir), UriKind.Absolute);
            webBrowser1.Navigate(uri);

            webBrowser1.DocumentCompleted += OnDocumentCompleted;
        }

        private void DataTimerHandler(Object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref SyncPoint, 1, 0) != 0)
            {
                return;
            }

            if (DocumentLoaded)
            {
                double x = DataStopWatch.ElapsedMilliseconds / 1000.0;
                double y = rand.Next(100);
                webBrowser1.Document.InvokeScript("addPoint", new object[] { Points, x, y });
                Points++;
            }

            SyncPoint = 0;
        }

        private void OnDocumentCompleted(Object sender, WebBrowserDocumentCompletedEventArgs e)
        {
            webBrowser1.DocumentCompleted -= OnDocumentCompleted;

            DataStopWatch.Start();
            DataTimer.Interval = 250;
            DataTimer.Tick += DataTimerHandler;
            DataTimer.Start();

            DocumentLoaded = true;
        }

        private void ChartJS_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (DataTimer != null)
            {
                DataTimer.Stop();
            }
            if (DataStopWatch != null)
            {
                DataStopWatch.Reset();
            }
        }
    }
}
