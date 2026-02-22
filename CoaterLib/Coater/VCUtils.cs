using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using System.Threading;

namespace CoaterLib
{
    /// <summary>
    /// A collection of common utilities.
    /// </summary>
    public class VCUtils : IVCUtils
    {
        public static readonly string BASE_DIR = "D:\\LP\\";
        public static readonly string LOG_DIR = BASE_DIR + "log\\";
        public static readonly string CONFIG_DIR = BASE_DIR + "config\\";
        public static readonly string PROCESS_DIR = BASE_DIR + "process\\";
        public static readonly string RESOURCES_DIR = BASE_DIR + "resources\\";
        private static readonly string VAC_COATER_LOG_FILE = LOG_DIR + "VACCoaterLog.txt";
        private static readonly string PLC_LOG_FILE = LOG_DIR + "PLCLog.txt";
        private static readonly string XTAL_LOG_FILE = LOG_DIR + "XtalLog.txt";
        private static readonly string IONSRC_LOG_FILE = LOG_DIR + "IonSrcLog.txt";
        private static readonly string AUTO_COATER_LOG_FILE = LOG_DIR + "AutoCoaterLog.txt";
        private static readonly string DATA_LOG_FILE = LOG_DIR + "DataLog.txt";
        private static FileStream VACCoaterLogFS;
        private static StreamWriter VACCoaterLogSW;
        private static FileStream PLCLogFS;
        private static StreamWriter PLCLogSW;
        private static FileStream XtalLogFS;
        private static StreamWriter XtalLogSW;
        private static FileStream IonSrcLogFS;
        private static StreamWriter IonSrcLogSW;
        private static FileStream AutoCoaterLogFS;
        private static StreamWriter AutoCoaterLogSW;
        private static FileStream DataLogFS;
        private static StreamWriter DataLogSW;

        /// <summary>
        /// Sets log file name and creates the file if necessary.
        /// </summary>
        /// <param name="file">The log file name.</param>
        /// <param name="device">The device type.</param>
        public static void SetLogFile(string file, DeviceType device)
        {
            if (!File.Exists(file))
            {
                return;
            }

            switch (device)
            {
                case DeviceType.VACCoater:
                    CloseLogFile(device);
                    VACCoaterLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    VACCoaterLogSW = new StreamWriter(VACCoaterLogFS);
                    break;
                case DeviceType.PLC:
                    CloseLogFile(device);
                    PLCLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    PLCLogSW = new StreamWriter(PLCLogFS);
                    break;
                case DeviceType.Xtal:
                    CloseLogFile(device);
                    XtalLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    XtalLogSW = new StreamWriter(XtalLogFS);
                    break;
                case DeviceType.IonSrc:
                    CloseLogFile(device);
                    IonSrcLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    IonSrcLogSW = new StreamWriter(IonSrcLogFS);
                    break;
                case DeviceType.AutoCoater:
                    CloseLogFile(device);
                    AutoCoaterLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    AutoCoaterLogSW = new StreamWriter(AutoCoaterLogFS);
                    break;
                case DeviceType.Data:
                    CloseLogFile(device);
                    DataLogFS = new FileStream(LOG_DIR + file, FileMode.Create);
                    DataLogSW = new StreamWriter(DataLogFS);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Closes the log file.
        /// </summary>
        /// <param name="device">The device type.</param>
        public static void CloseLogFile(DeviceType device)
        {
            switch (device)
            {
                case DeviceType.VACCoater:
                    if (VACCoaterLogSW != null)
                    {
                        VACCoaterLogSW.Close();
                        VACCoaterLogSW = null;
                    }
                    if (VACCoaterLogFS != null)
                    {
                        VACCoaterLogFS.Close();
                        VACCoaterLogFS = null;
                    }
                    break;
                case DeviceType.PLC:
                    if (PLCLogSW != null)
                    {
                        PLCLogSW.Close();
                        PLCLogSW = null;
                    }
                    if (PLCLogFS != null)
                    {
                        PLCLogFS.Close();
                        PLCLogFS = null;
                    }
                    break;
                case DeviceType.Xtal:
                    if (XtalLogSW != null)
                    {
                        XtalLogSW.Close();
                        XtalLogSW = null;
                    }
                    if (XtalLogFS != null)
                    {
                        XtalLogFS.Close();
                        XtalLogFS = null;
                    }
                    break;
                case DeviceType.IonSrc:
                    if (IonSrcLogSW != null)
                    {
                        IonSrcLogSW.Close();
                        IonSrcLogSW = null;
                    }
                    if (IonSrcLogFS != null)
                    {
                        IonSrcLogFS.Close();
                        IonSrcLogFS = null;
                    }
                    break;
                case DeviceType.AutoCoater:
                    if (AutoCoaterLogSW != null)
                    {
                        AutoCoaterLogSW.Close();
                        AutoCoaterLogSW = null;
                    }
                    if (AutoCoaterLogFS != null)
                    {
                        AutoCoaterLogFS.Close();
                        AutoCoaterLogFS = null;
                    }
                    break;
                case DeviceType.Data:
                    if (DataLogSW != null)
                    {
                        DataLogSW.Close();
                        DataLogSW = null;
                    }
                    if (DataLogFS != null)
                    {
                        DataLogFS.Close();
                        DataLogFS = null;
                    }
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Logs message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="device">The device type.</param>
        public static void Log(string message, DeviceType device)
        {
            if (message == null || message == string.Empty)
            {
                return;
            }
            
            switch (device)
            {
                case DeviceType.VACCoater:
                    // Use the default log file name.
                    if (VACCoaterLogSW == null)
                    {
                        VACCoaterLogFS = new FileStream(VAC_COATER_LOG_FILE, FileMode.Create);
                        VACCoaterLogSW = new StreamWriter(VACCoaterLogFS);
                    }
                    VACCoaterLogSW.WriteLine(DateTime.Now.ToString());
                    VACCoaterLogSW.WriteLine(message);
                    VACCoaterLogSW.WriteLine();
                    VACCoaterLogSW.Flush();
                    break;
                case DeviceType.PLC:
                    // Use the default log file name.
                    if (PLCLogSW == null)
                    {
                        PLCLogFS = new FileStream(PLC_LOG_FILE, FileMode.Create);
                        PLCLogSW = new StreamWriter(PLCLogFS);
                    }
                    PLCLogSW.WriteLine(DateTime.Now.ToString());
                    PLCLogSW.WriteLine(message);
                    PLCLogSW.WriteLine();
                    PLCLogSW.Flush();
                    break;
                case DeviceType.Xtal:
                    // Use the default log file name.
                    if (XtalLogSW == null)
                    {
                        XtalLogFS = new FileStream(XTAL_LOG_FILE, FileMode.Create);
                        XtalLogSW = new StreamWriter(XtalLogFS);
                    }
                    XtalLogSW.WriteLine(DateTime.Now.ToString());
                    XtalLogSW.WriteLine(message);
                    XtalLogSW.WriteLine();
                    XtalLogSW.Flush();
                    break;
                case DeviceType.IonSrc:
                    // Use the default log file name.
                    if (IonSrcLogSW == null)
                    {
                        IonSrcLogFS = new FileStream(IONSRC_LOG_FILE, FileMode.Create);
                        IonSrcLogSW = new StreamWriter(IonSrcLogFS);
                    }
                    IonSrcLogSW.WriteLine(DateTime.Now.ToString());
                    IonSrcLogSW.WriteLine(message);
                    IonSrcLogSW.WriteLine();
                    IonSrcLogSW.Flush();
                    break;
                case DeviceType.AutoCoater:
                    // Use the default log file name.
                    if (AutoCoaterLogSW == null)
                    {
                        AutoCoaterLogFS = new FileStream(AUTO_COATER_LOG_FILE, FileMode.Create);
                        AutoCoaterLogSW = new StreamWriter(AutoCoaterLogFS);
                    }
                    AutoCoaterLogSW.WriteLine(DateTime.Now.ToString());
                    AutoCoaterLogSW.WriteLine(message);
                    AutoCoaterLogSW.WriteLine();
                    AutoCoaterLogSW.Flush();
                    break;
                case DeviceType.Data:
                    // Use the default log file name.
                    if (DataLogSW == null)
                    {
                        DataLogFS = new FileStream(DATA_LOG_FILE, FileMode.Create);
                        DataLogSW = new StreamWriter(DataLogFS);
                    }
                    DataLogSW.WriteLine(message);
                    DataLogSW.Flush();
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Determines if the string represents an integer between min and max(inclusive).
        /// </summary>
        /// <param name="valueStr">A string that represents an integer.</param>
        /// <param name="min">minimum value.</param>
        /// <param name="max">maximum value.</param>
        /// <returns><b>true</b> if <paramref name="valueStr"/> represents a valid integer;
        /// otherwise, <b>false</b>.</returns>
        public static bool IsValidInteger(string valueStr, int min, int max)
        {
            int value;
            if (int.TryParse(valueStr, out value))
            {
                if (min == max)   // If min equals max, always return true.
                {
                    return true;
                }
                else if (min <= value && value <= max)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Determines if the string represents a floating-point value between min and max(inclusive).
        /// </summary>
        /// <param name="valueStr">A string that represents a floating-point value.</param>
        /// <param name="min">minimum value.</param>
        /// <param name="max">maximum value.</param>
        /// <returns><b>true</b> if <paramref name="valueStr"/> represents a valid floating-point value;
        /// otherwise, <b>false</b>.</returns>
        public static bool IsValidNumber(string valueStr, double min, double max)
        {
            double value;
            if (double.TryParse(valueStr, out value))
            {
                if (min == max)   // If min equals max, always return true.
                {
                    return true;
                }
                else if (min <= value && value <= max)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
    }
}
