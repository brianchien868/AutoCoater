using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;

using PLCLib;
using XtalLib;
using IonSrcLib;

namespace Auto
{
    internal static class Device
    {
        /// <summary>
        /// Xtal states.
        /// </summary>
        internal enum XtalState
        {
            /// <summary>
            /// Close state.
            /// </summary>
            Close,

            /// <summary>
            /// Ready state.
            /// </summary>
            Ready,

            /// <summary>
            /// Idle state.
            /// </summary>
            Idle,

            /// <summary>
            /// Deposit state.
            /// </summary>
            Deposit
        }

        internal static MicrexSX PLC;
        internal static XTC3S Xtal;
        internal static MarkII IonSrc;

        private static object PLCLock = new object();
        private static object XtalLock = new object();
        private static object IonSrcLock = new object();

        internal static int PLCConnections = 0;
        internal static int XtalConnectioins = 0;
        internal static int IonSrcConnections = 0;

        internal static XtalState XtalCurrentState = XtalState.Close;

        internal static void SetPLC(string configFile, string addressFile, string egunFile, string delimiter)
        {
            lock (PLCLock)
            {
                if (PLC == null)
                {
                    PLC = new MicrexSX(configFile, addressFile, egunFile, delimiter);
                }
            }
        }

        internal static void SetXtal(string configFile, string delimiter)
        {
            lock (XtalLock)
            {
                if (Xtal == null)
                {
                    Xtal = new XTC3S(configFile, delimiter);
                }
            }
        }

        internal static void SetIonSrc(string configFile, string ionsrcFile, string delimiter)
        {
            lock (IonSrcLock)
            {
                if (IonSrc == null)
                {
                    IonSrc = new MarkII(configFile, ionsrcFile, delimiter);
                }
            }
        }
    }
}
