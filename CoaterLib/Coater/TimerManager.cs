using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;

namespace CoaterLib
{
    internal class TimerInfo
    {
        private const int WAIT_INTERVAL = 50;
        private const int MAX_TRY_TIMES = 10;

        private long ID = -1;
        private string Tag = null;
        private Action Task = null;
        private System.Timers.Timer Timer = null;
        private int State = TimerManager.STATE_DISPOSED;

        internal TimerInfo(long id, string tag, int interval, Action task)
        {
            this.ID = id;
            this.Tag = tag;
            this.Task = task;
            this.Timer = new System.Timers.Timer();
            this.Timer.Interval = interval;
            this.Timer.Elapsed += TimerHandler;
            this.State = TimerManager.STATE_CREATED;
        }

        private void TimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (Interlocked.CompareExchange(ref State, TimerManager.STATE_RUNNING, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
            {
                return;
            }

            try
            {
                Task();
            }
            catch (Exception ex)
            {
                VCUtils.Log("TimerInfo -> TimerHandler(): " + ex.ToString(), DeviceType.VACCoater);
            }

            Interlocked.Decrement(ref State);
        }

        //private void StopTimerThread()
        //{
        //    if (Timer.Enabled)
        //    {
        //        Timer.Enabled = false;

        //        int count = 0;
        //        while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref State, TimerManager.STATE_STOPPED, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
        //        {
        //            count++;
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        public void StartTimer()
        {
            //if (Timer != null && !Timer.Enabled && State == TimerManager.STATE_STOPPED)
            //{
            //    Interlocked.Increment(ref State);
            //    Timer.Start();
            //}
            if (State == TimerManager.STATE_CREATED)
            {
                State = TimerManager.STATE_IDLE;
                Timer.Enabled = true;
            }
        }

        public void StopTimer()
        {
            //if (Timer != null && Timer.Enabled)
            //{
            //    Thread t = new Thread(StopTimerThread);
            //    t.Start();
            //    t.Join();
            //}
            if (Timer.Enabled)
            {
                Timer.Enabled = false;

                int count = 0;
                while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref State, TimerManager.STATE_CREATED, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
                {
                    count++;
                    Thread.Sleep(WAIT_INTERVAL);
                }
            }
        }

        public void DisposeTimer()
        {
            //StopTimer();
            //if (Timer != null && !Timer.Enabled && State == TimerManager.STATE_STOPPED)
            //{
            //    Timer = null;
            //    State = TimerManager.STATE_DISPOSED;
            //}
            StopTimer();
            if (State == TimerManager.STATE_CREATED)
            {
                ID = -1;
                Tag = null;
                Task = null;
                Timer = null;
                State = TimerManager.STATE_DISPOSED;
            }
        }

        public string GetTag()
        {
            return Tag;
        }

        public int GetState()
        {
            return State;
        }
    }

    internal class UITimerInfo
    {
        private const int WAIT_INTERVAL = 50;
        private const int MAX_TRY_TIMES = 10;

        private long ID = -1;
        private string Tag = null;
        private Action Task = null;
        private System.Windows.Threading.DispatcherTimer Timer = null;
        private int State = TimerManager.STATE_DISPOSED;

        internal UITimerInfo(long id, string tag, int interval, Action task)
        {
            this.ID = id;
            this.Tag = tag;
            this.Task = task;
            this.Timer = new System.Windows.Threading.DispatcherTimer();
            this.Timer.Interval = new TimeSpan(0, 0, 0, 0, interval);
            this.Timer.Tick += TimerHandler;
            this.State = TimerManager.STATE_CREATED;
        }

        private void TimerHandler(object sender, EventArgs e)
        {
            if (Interlocked.CompareExchange(ref State, TimerManager.STATE_RUNNING, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
            {
                return;
            }

            try
            {
                Task();
            }
            catch (Exception ex)
            {
                VCUtils.Log("UITimerInfo -> TimerHandler(): " + ex.ToString(), DeviceType.VACCoater);
            }

            Interlocked.Decrement(ref State);
        }

        //private void StopTimerThread()
        //{
        //    if (Timer.IsEnabled)
        //    {
        //        Timer.IsEnabled = false;

        //        int count = 0;
        //        while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref State, TimerManager.STATE_STOPPED, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
        //        {
        //            count++;
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        public void StartTimer()
        {
            //if (Timer != null && !Timer.IsEnabled && State == TimerManager.STATE_STOPPED)
            //{
            //    Interlocked.Increment(ref State);
            //    Timer.Start();
            //}
            if (State == TimerManager.STATE_CREATED)
            {
                State = TimerManager.STATE_IDLE;
                Timer.IsEnabled = true;
            }
        }

        public void StopTimer()
        {
            //if (Timer != null && Timer.IsEnabled)
            //{
            //    Thread t = new Thread(StopTimerThread);
            //    t.Start();
            //    t.Join();
            //}
            if (Timer.IsEnabled)
            {
                Timer.IsEnabled = false;

                int count = 0;
                while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref State, TimerManager.STATE_CREATED, TimerManager.STATE_IDLE) != TimerManager.STATE_IDLE)
                {
                    count++;
                    Thread.Sleep(WAIT_INTERVAL);
                }
            }
        }

        public void DisposeTimer()
        {
            //StopTimer();
            //if (Timer != null && !Timer.IsEnabled && State == TimerManager.STATE_STOPPED)
            //{
            //    Timer = null;
            //    State = TimerManager.STATE_DISPOSED;
            //}
            StopTimer();
            if (State == TimerManager.STATE_CREATED)
            {
                ID = -1;
                Tag = null;
                Task = null;
                Timer = null;
                State = TimerManager.STATE_DISPOSED;
            }
        }

        public string GetTag()
        {
            return Tag;
        }

        public int GetState()
        {
            return State;
        }
    }

    public static class TimerManager
    {
        public static readonly int STATE_DISPOSED = -1;
        public static readonly int STATE_CREATED = 0;
        public static readonly int STATE_IDLE = 1;
        public static readonly int STATE_RUNNING = 2;
        //public static readonly int STATE_STOPPED = 3;

        private static Dictionary<long, TimerInfo> TimerMap;
        private static Dictionary<long, UITimerInfo> UITimerMap;
        private static long LastTimerID;
        private static long LastUITimerID;

        static TimerManager()
        {
            LastTimerID = 0;
            LastUITimerID = 0;
            TimerMap = new Dictionary<long,TimerInfo>();
            UITimerMap = new Dictionary<long, UITimerInfo>();
        }

        public static long AddTimer(string tag, int interval, Action task)
        {
            long id = Interlocked.Increment(ref LastTimerID);
            TimerInfo info = new TimerInfo(id, tag, interval, task);
            TimerMap.Add(id, info);
            
            return id;
        }

        public static long AddUITimer(string tag, int interval, Action task)
        {
            long id = Interlocked.Increment(ref LastUITimerID);
            UITimerInfo info = new UITimerInfo(id, tag, interval, task);
            UITimerMap.Add(id, info);

            return id;
        }

        public static bool RemoveTimer(long id)
        {
            TimerInfo info;
            if (TimerMap.TryGetValue(id, out info))
            {
                info.DisposeTimer();
            }

            return TimerMap.Remove(id);
        }

        public static bool RemoveUITimer(long id)
        {
            UITimerInfo info;
            if (UITimerMap.TryGetValue(id, out info))
            {
                info.DisposeTimer();
            }

            return UITimerMap.Remove(id);
        }

        public static void StartTimer(long id)
        {
            if (TimerMap.ContainsKey(id))
            {
                TimerMap[id].StartTimer();
            }
        }

        public static void StartUITimer(long id)
        {
            if (UITimerMap.ContainsKey(id))
            {
                UITimerMap[id].StartTimer();
            }
        }

        public static void StopTimer(long id)
        {
            if (TimerMap.ContainsKey(id))
            {
                TimerMap[id].StopTimer();
            }
        }

        public static void StopUITimer(long id)
        {
            if (UITimerMap.ContainsKey(id))
            {
                UITimerMap[id].StopTimer();
            }
        }

        public static int GetTimerCount()
        {
            return TimerMap.Count;
        }

        public static int GetUITimerCount()
        {
            return UITimerMap.Count;
        }

        public static string GetTimerTag(long id)
        {
            if (TimerMap.ContainsKey(id))
            {
                return TimerMap[id].GetTag();
            }
            else
            {
                return null;
            }
        }

        public static string GetUITimerTag(long id)
        {
            if (UITimerMap.ContainsKey(id))
            {
                return UITimerMap[id].GetTag();
            }
            else
            {
                return null;
            }
        }

        public static int GetTimerState(long id)
        {
            if (TimerMap.ContainsKey(id))
            {
                return TimerMap[id].GetState();
            }
            else
            {
                return STATE_DISPOSED;
            }
        }

        public static int GetUITimerState(long id)
        {
            if (UITimerMap.ContainsKey(id))
            {
                return UITimerMap[id].GetState();
            }
            else
            {
                return STATE_DISPOSED;
            }
        }

        public static long GetLastTimerID()
        {
            return LastTimerID;
        }

        public static long GetLastUITimerID()
        {
            return LastUITimerID;
        }

        public static bool TimerExists(long id)
        {
            if (TimerMap.ContainsKey(id))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public static bool UITimerExists(long id)
        {
            if (UITimerMap.ContainsKey(id))
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
