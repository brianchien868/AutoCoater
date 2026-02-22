using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using System.IO.Ports;
using System.Threading;

using CoaterLib;
using System.Net.NetworkInformation;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Security.Permissions;

namespace XtalLib
{
    // Protocol: Standard
    // Standard Command Packet (Host to XTC/3 Message)
    // Format:        <Length><Message><Checksum>
    // Length(bytes):  2       >= 1     1

    // Standard Response Packet (XTC/3 to Host Message)
    // Format:        <Length><CCB><Timer><Response Message><Checksum>
    // Length(bytes):  2       1    1      >= 1              1

    // Response Message: <Command Response>...<Command Response>|<Packet Error Code>
    // Command Response: <ACK><response>|<response error code>
    // Response Error Code: 1 byte ASCII
    // A = Illegal command
    // B = Illegal parameter value
    // C = Illegal ID
    // D = Illegal format
    // E = Data not available
    // F = Cannot do now (some commands require XTC/3 to be in Ready/Stop)
    // L = Length error (0 < length <= 57,800)
    // O = Not enough room for response size
    // P = Prior command failed
    // Packet Error Code: 1 byte ASCII
    // C = Invalid checksum
    // F = Illegal format
    // I = Invalid message
    // L = Length error (0 < length <= 57,800)
    // M = Too many commands (Only 100 allowed)

    /// <summary>
    /// Represents a XTC3S device.
    /// </summary>
    public class XTC3S : XtalContext, IXTC3S
    {
        private byte[] StatusAll = { 0x53, 0x00, 0x00 };   // S0: Process information (last byte for action value).
        private static readonly byte[] STATUS_RATE = { 0x53, 0x01 };   // S1: Current rate(Å/s).
        private static readonly byte[] STATUS_THICKNESS = { 0x53, 0x03 };   // S3: Current thickness(kÅ).
        private static readonly byte[] STATUS_LIFE = { 0x53, 0x09 };   // S9: Crystal life(byte).
        private static readonly byte[] STATUS_FREQUENCY = { 0x53, 0x0D };   // S13: Raw frequency(Int DDS units).
        private static readonly byte[] STATUS_END_OF_PROCESS = { 0x53, 0x11 }; // S17: End of process flag.

        private static readonly byte[] REMOTE_START = { 0x52, 0x00 };   // R0: Start the next layer.
        private static readonly byte[] REMOTE_STOP = { 0x52, 0x01 };   // R1: Stop the layer, put power to zero, etc.
        private static readonly byte[] REMOTE_RESET = { 0x52, 0x02 };   // R2: If in Stop, reset XTC/3 to the Ready state.
        private static readonly byte[] REMOTE_ZERO_THICK = { 0x52, 0x0C };   // R12: Zero the thickness of the current layer.
        private static readonly byte[] REMOTE_CRYSTAL_SWITCH = { 0x52, 0x0E };   // R14: If a multi-crystal sensor is attached, switch to the next position.
        private static readonly byte[] REMOTE_BEEP = { 0x52, 0x15 };   // R21: trigger beeper

        private static readonly byte[] UPDATE_RISE_TIME1 = { 0x55, 0x46, 0x00, 0x01 };   // UF0: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_SOAK_POWER1 = { 0x55, 0x46, 0x01, 0x01 };   // UF1: 0 ~ 100 (%)
        private static readonly byte[] UPDATE_SOAK_TIME1 = { 0x55, 0x46, 0x02, 0x01 };   // UF2: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_RISE_TIME2 = { 0x55, 0x46, 0x03, 0x01 };   // UF3: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_SOAK_POWER2 = { 0x55, 0x46, 0x04, 0x01 };   // UF4: 0 ~ 100 (%)
        private static readonly byte[] UPDATE_SOAK_TIME2 = { 0x55, 0x46, 0x05, 0x01 };   // UF5: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_DEPOSIT_RATE = { 0x55, 0x46, 0x08, 0x01 };   // UF8: 0.000 ~ 999.9 (Å/s)
        private static readonly byte[] UPDATE_FINAL_THICKNESS = { 0x55, 0x46, 0x09, 0x01 };   // UF9: 0.000 ~ 999.9 (kÅ)
        private static readonly byte[] UPDATE_RATE_WATCHER_ACCURACY = { 0x55, 0x46, 0x0d, 0x01 };   // UF13: 1 ~ 99 (%)
        private static readonly byte[] UPDATE_RW_HOLD_TIME = { 0x55, 0x46, 0x0e, 0x01 };   // UF14: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_TOOL_FACTOR = { 0x55, 0x46, 0x10, 0x01 };   // UF16: 10.0 ~ 500.0 (%)
        private static readonly byte[] UPDATE_TOOL_FACTOR2 = { 0x55, 0x46, 0x11, 0x01 };   // UF17: 10.0 ~ 500.0 (%)
        private static readonly byte[] UPDATE_CONTROL_GAIN = { 0x55, 0x46, 0x18, 0x01 };   // UF24: 00.01 ~ 100.0 (Å/s / %) (PID -> P)
        private static readonly byte[] UPDATE_CONTROL_TIME_CONSTANT = { 0x55, 0x46, 0x19, 0x01 };   // UF25: 0.1 ~ 100.0 (s) (PID -> I)
        private static readonly byte[] UPDATE_CONTROL_DEAD_TIME = { 0x55, 0x46, 0x1a, 0x01 };   // UF26: 0.1 ~ 100.0 (s) (PID -> D)
        private static readonly byte[] UPDATE_MAX_POWER = { 0x55, 0x46, 0x1b, 0x01 };   // UF27: 0.0 ~ 100.0 (%)
        private static readonly byte[] UPDATE_DENSITY = { 0x55, 0x46, 0x1C, 0x01 };   // UF28: 0.50 ~ 99.99 (g/cm^3)
        private static readonly byte[] UPDATE_ZRATIO = { 0x55, 0x46, 0x1D, 0x01 };   // UF29: 0.100 ~ 9.999
        private static readonly byte[] UPDATE_CONTROL_DELAY_TIME = { 0x55, 0x46, 0x22, 0x01 };   // UF34: 0 ~ 5999 (s)
        private static readonly byte[] UPDATE_ALL_PARAMETER = { 0x55, 0x46, 0xff, 0x01 }; // UF255: Update all film parameters

        private static readonly byte[] QUERY_FINAL_THICKNESS = { 0x51, 0x46, 0x09, 0x01 };   // QF9: 0.000 ~ 999.9 (kÅ)
        private static readonly byte[] QUERY_TOOL_FACTOR = { 0x51, 0x46, 0x10, 0x01 };   // QF16: 10.0 ~ 500.0 (%)
        private static readonly byte[] QUERY_DENSITY = { 0x51, 0x46, 0x1C, 0x01 };   // QF28: 0.50 ~ 99.99 (g/cm^3)
        private static readonly byte[] QUERY_ZRATIO = { 0x51, 0x46, 0x1D, 0x01 };   // QF29: 0.100 ~ 9.999
        //private static readonly byte[] QUERY_MAX_POWER = { 0x51, 0x46, 0x1B, 0x01 };   // QF27: 0.0 ~ 100.0 (%)

        // S0 response:
        // <CrystalStatus><State><ActiveSensor><ActiveCrystal><Rate><Thickness><Power><RateDeviation><Frequency>
        //  1              1      1             1              4     4          4      4              4
        private static readonly int S0_CRYSTAL_STATUS_INDEX = 0;
        private static readonly int S0_CURRENT_STATE_INDEX = 1; //0=Ready, 1=CrucibleSwitch, 2=Rise1..., 7=Deposit..., 12=Idle
        private static readonly int S0_RATE_INDEX = 4;
        private static readonly int S0_THICKNESS_INDEX = 8;
        private static readonly int S0_FREQUENCY_INDEX = 20;

        // Command acknowledged character, ASCII character value 0x06, Control F from keyboard.
        private static readonly byte ACK = 0x06;
        private static readonly int MEASUREMENT_INTERVAL = 250;   // measurement interval(ms) for XTC/3.
        private static readonly double FREQ_DDS_MULTIPLIER = 0.0034924596;   // multiply to convert to hertz.

        private readonly string XTAL_TIMER_TAG = "XTC3S";

        private const int PRIORITY_HIGH = 1;
        private const int PRIORITY_NORMAL = 2;
        private const int PRIORITY_LOW = 3;
        private const int XTAL_TIMER_INTERVAL = 250;
        private const int WAIT_INTERVAL = 50;   // time to wait before next try
        private const int MAX_TRY_TIMES = 10;

        private double dRateTolerance = 0;
        private double dThicknessTolerance = 0;
        private double dFrequencyTolerance = 0;

        private XTC3SSP ComPort;
        private long lTimeStamp;   // time stamp for ProcessInfo
        private long lCommandId = 0;   // last command id
        private byte bActionValue;   // required for S0

        private struct CommandInfo
        {
            internal long id;
            internal byte[] command;
            internal byte[] value;
            internal int priority;
        }

        private struct ProcessInfo
        {
            internal long timestamp;
            internal bool crystalFail;
            internal double rate;
            internal double thickness;
            internal double frequency;
            internal double life;
            //internal bool deposit;
            //internal bool idle;
            //internal bool isEndOfProcess;
        }

        private PriorityQueue<CommandInfo> CommandQueue;   // internal command queue, sorted by priority
        private Dictionary<long, byte[]> ResponseMap;   // responses for individual commands
        private LinkedList<ProcessInfo> ProcessInfoList;   // status infos
        private Dictionary<string, string> ConfigMap;

        // Comparer for CmdQueue.
        private class PriorityComparer : Comparer<CommandInfo>
        {
            public override int Compare(CommandInfo cmd1, CommandInfo cmd2)
            {
                return cmd1.priority - cmd2.priority;
            }
        }

        /// <summary>
        /// Initializes a new instance of the XTC3S class.
        /// </summary>
        /// <param name="configFile">The config file to read.</param>
        /// <param name="delimiter">The delimiter that separates key-value pairs.</param>
        public XTC3S(string configFile, string delimiter)
        {
            CommandQueue = new PriorityQueue<CommandInfo>(new PriorityComparer());
            ResponseMap = new Dictionary<long, byte[]>();
            ProcessInfoList = new LinkedList<ProcessInfo>();
            ConfigMap = new Dictionary<string, string>();

            XtalStopwatch = new System.Diagnostics.Stopwatch();

            CurrentState = XtalState.Close;
            ErrorCode = XtalErrorCode.None;
            ErrorMessage = string.Empty;

            ReadConfigFile(configFile, delimiter);
        }

        private void ReadConfigFile(string configFile, string delimiter)
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(configFile, FileMode.Open);
                sr = new StreamReader(fs);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(delimiter.ToCharArray());
                    if (words.Length == 2)
                    {
                        ConfigMap.Add(words[0], words[1]);
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("XTC3S -> ReadConfigFile(): " + ex.ToString(), DeviceType.Xtal);
            }
            finally
            {
                if (sr != null)
                {
                    sr.Close();
                    sr = null;
                }
                if (fs != null)
                {
                    fs.Close();
                    fs = null;
                }
            }
        }

        /// <summary>
        /// Whether the connection port is open.
        /// </summary>
        public override bool IsXtalOpen
        {
            get
            {
                if (ComPort != null && ComPort.IsOpen)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        public override void OpenXtal()
        {
            CurrentState.Open(this);
        }

        public override void CloseXtal()
        {
            CurrentState.Close(this);
        }

        public override void StartXtal()
        {
            CurrentState.Start(this);
        }

        public override void ZeroThickness()
        {
            CurrentState.ZeroThickness(this);
        }

        public override void StopXtal()
        {
            CurrentState.Stop(this);
        }

        public override void SetupXtal(int film, double[] parameters)
        {
            CurrentState.Setup(this, film, parameters);
        }

        public override void InDeposit()
        {
            CurrentState.InDeposit(this);
        }

        /// <summary>
        /// Opens a new XTC3S connection.
        /// </summary>
        public override void Open()
        {
            if (IsXtalOpen)
            {
                return;
            }

            string spMode = string.Empty;
            string portName = string.Empty;
            string baudRate = string.Empty;
            string readTimeout = string.Empty;
            string writeTimeout = string.Empty;
            string rateTolerance = string.Empty;
            string thicknessTolerance = string.Empty;
            string frequencyTolerance = string.Empty;

            int iValue;
            if (ConfigMap.TryGetValue("SPMode", out spMode))
            {
                ComPort = new XTC3SSP(spMode);
            }
            else
            {
                ComPort = new XTC3SSP(ConnectionMode.Simulation);
            }
            if (ConfigMap.TryGetValue("PortName", out portName))
            {
                ComPort.PortName = portName;
            }
            if (ConfigMap.TryGetValue("BaudRate", out baudRate)
                && int.TryParse(baudRate, out iValue))
            {
                ComPort.BaudRate = iValue;
            }
            if (ConfigMap.TryGetValue("ReadTimeout", out readTimeout)
                && int.TryParse(readTimeout, out iValue))
            {
                ComPort.ReadTimeout = iValue;
            }
            if (ConfigMap.TryGetValue("WriteTimeout", out writeTimeout)
                && int.TryParse(writeTimeout, out iValue))
            {
                ComPort.WriteTimeout = iValue;
            }
            if (ConfigMap.TryGetValue("RateTolerance", out rateTolerance))
            {
                double.TryParse(rateTolerance, out dRateTolerance);
            }
            if (ConfigMap.TryGetValue("ThicknessTolerance", out thicknessTolerance))
            {
                double.TryParse(thicknessTolerance, out dThicknessTolerance);
            }
            if (ConfigMap.TryGetValue("FrequencyTolerance", out frequencyTolerance))
            {
                double.TryParse(frequencyTolerance, out dFrequencyTolerance);
            }

            try
            {
                ComPort.Handshake = Handshake.None;
                ComPort.Parity = Parity.None;
                ComPort.DataBits = 8;
                ComPort.StopBits = StopBits.One;

                ComPort.Open();
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();
                //ComPort.Flush();

                GetActionValue();
                //Thread.Sleep(500);

                ErrorCode = XtalErrorCode.None;
                ErrorMessage = string.Empty;
                XtalStopwatch.Start();
                XtalTimerID = TimerManager.AddTimer(XTAL_TIMER_TAG, XTAL_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(XtalTimerID);
                //RemoteStop();
                //RemoteReset();
            }
            catch (Exception ex)
            {
                ErrorCode = XtalErrorCode.ConnectError;
                ErrorMessage = ex.Message;
                Alarm();
                Close();
                VCUtils.Log("XTC3S -> Open(): " + ex.ToString(), DeviceType.Xtal);
            }
        }

        // Get timer tick (action value) for S0.
        private void GetActionValue()
        {
            SendCommand(STATUS_RATE, null);

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
                bActionValue = response[3];
            }
            else
            {
                VCUtils.Log("XTC3S -> GetActionValue(): " + ErrorMessage, DeviceType.Xtal);
                throw new InvalidDataException();
            }
        }

        /// <summary>
        /// Closes the connection.
        /// </summary>
        public override void Close()
        {
            TimerManager.StopTimer(XtalTimerID);
            TimerManager.RemoveTimer(XtalTimerID);
            XtalStopwatch.Reset();

            CommandQueue.Clear();
            ResponseMap.Clear();
            ProcessInfoList.Clear();

            if (IsXtalOpen)
            {
                //ComPort.Flush();
                ComPort.Close();
            }
        }
        private byte[] ConvertValue(string value, bool isFloat) // either float or int [20250314 added by chiao]
        {
            double dValue;
            int iValue;
            byte[] valueBytesConverted = null;

            if (isFloat)
            {
                if (double.TryParse(value, out dValue))
                {
                    valueBytesConverted = BitConverter.GetBytes((float)dValue);

                }
                else
                {
                    valueBytesConverted = BitConverter.GetBytes(0.0f);
                }
            }
            else
            {
                if (int.TryParse(value, out iValue))
                {
                    valueBytesConverted = BitConverter.GetBytes((int)iValue);
                }
                else
                {
                    valueBytesConverted = BitConverter.GetBytes(0);
                }
            }
            return valueBytesConverted;
        }
        /// <summary>
        /// Sets the command to be executed.
        /// </summary>
        /// <param name="command">The command name.</param>
        /// <param name="value">The value to be written.</param>
        /// <param name="priority">The priority for executing the command.</param>
        /// <returns>The positive ID number for the command, <b>-1</b> if an error has occurred.</returns>
        public override long SetCommand(string command, string value, int priority)
        {
            if (!IsXtalOpen)
            {
                return -1;
            }

            byte[] commandBytes = null;
            byte[] valueBytes = null;
            double dValue;
            int iValue;
            switch (command)
            {
                case "S0":
                    commandBytes = StatusAll;
                    StatusAll[StatusAll.Length - 1] = (byte)((bActionValue + lTimeStamp) % 256);
                    break;
                case "S1":
                    commandBytes = STATUS_RATE;
                    break;
                case "S3":
                    commandBytes = STATUS_THICKNESS;
                    break;
                case "S9":
                    commandBytes = STATUS_LIFE;
                    break;
                case "S13":
                    commandBytes = STATUS_FREQUENCY;
                    break;
                case "S17":
                    commandBytes = STATUS_END_OF_PROCESS;
                    break;
                case "R0":
                    commandBytes = REMOTE_START;
                    break;
                case "R1":
                    commandBytes = REMOTE_STOP;
                    break;
                case "R2":
                    commandBytes = REMOTE_RESET;
                    break;
                case "R12":
                    commandBytes = REMOTE_ZERO_THICK;
                    break;
                case "R21":
                    commandBytes = REMOTE_BEEP;
                    break;
                case "UF0":
                    commandBytes = UPDATE_RISE_TIME1;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF1":
                    commandBytes = UPDATE_SOAK_POWER1;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF2":
                    commandBytes = UPDATE_SOAK_TIME1;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF3":
                    commandBytes = UPDATE_RISE_TIME2;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF4":
                    commandBytes = UPDATE_SOAK_POWER2;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF5":
                    commandBytes = UPDATE_SOAK_TIME2;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF8":
                    commandBytes = UPDATE_DEPOSIT_RATE;
                    if (double.TryParse(value, out dValue))
                    {
                        valueBytes = BitConverter.GetBytes((float)dValue);
                    }
                    else
                    {
                        valueBytes = BitConverter.GetBytes(0.0f);
                    }
                    break;
                case "UF9":
                    commandBytes = UPDATE_FINAL_THICKNESS;
                    if (double.TryParse(value, out dValue))
                    {
                        valueBytes = BitConverter.GetBytes((float)dValue);
                    }
                    else
                    {
                        valueBytes = BitConverter.GetBytes(0.0f);
                    }
                    break;
                case "UF13":
                    commandBytes = UPDATE_RATE_WATCHER_ACCURACY;
                    valueBytes = ConvertValue(value, false); 
                    break;
                case "UF14":
                    commandBytes = UPDATE_RW_HOLD_TIME;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF16":
                    commandBytes = UPDATE_TOOL_FACTOR;
                    if (double.TryParse(value, out dValue))
                    {
                        valueBytes = BitConverter.GetBytes((float)dValue);
                    }
                    else
                    {
                        valueBytes = BitConverter.GetBytes(0.0f);
                    }
                    break;
                case "UF17":
                    commandBytes = UPDATE_TOOL_FACTOR2;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF24":
                    commandBytes = UPDATE_CONTROL_GAIN;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF25":
                    commandBytes = UPDATE_CONTROL_TIME_CONSTANT;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF26":
                    commandBytes = UPDATE_CONTROL_DEAD_TIME;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF27":
                    commandBytes = UPDATE_MAX_POWER;
                    valueBytes = ConvertValue(value, true);
                    break;
                case "UF28":
                    commandBytes = UPDATE_DENSITY;
                    if (double.TryParse(value, out dValue))
                    {
                        valueBytes = BitConverter.GetBytes((float)dValue);
                    }
                    else
                    {
                        valueBytes = BitConverter.GetBytes(0.0f);
                    }
                    break;
                case "UF29":
                    commandBytes = UPDATE_ZRATIO;
                    if (double.TryParse(value, out dValue))
                    {
                        valueBytes = BitConverter.GetBytes((float)dValue);
                    }
                    else
                    {
                        valueBytes = BitConverter.GetBytes(0.0f);
                    }
                    break;
                case "UF34":
                    commandBytes = UPDATE_CONTROL_DELAY_TIME;
                    valueBytes = ConvertValue(value, false);
                    break;
                case "UF255":
                    commandBytes = UPDATE_ALL_PARAMETER;
                    // test only
                    string input = "0,0.0f,0,0,0.0f,0,0,0.0f,0.000f,0.000f,0.000f," +
                        "0.0f,0,1,0,1,10.0f,10.0f,0,0,0," +
                        "0,1,0,00.01f,0.1f,0.1f,0.0f,0.50f,0.100f,0," +
                        "0,0,10.0f,0,0,0,0";

                    string[] stringValues = input.Split(',');
                    float[] fValues = new float[stringValues.Length];
                    for (int i = 0; i < stringValues.Length; i++)
                    {
                        fValues[i] = float.Parse(stringValues[i].TrimEnd('f')); // 去除f
                    }

                    byte[] byteArray = new byte[fValues.Length * 4];
                    byte[] bytes = new byte[4]; ;
                    // 將 double 轉換為 byte 並放入 byteArray 中
                    for (int i = 0; i < fValues.Length; i++)
                    {
                        if (i == 1 || i == 4 || i == 7 || i == 8 || i == 9 || i == 10 || i == 11 || i == 16 || i == 17 || i == 24 || i == 25 || i == 26 || i == 27 || i == 28 || i == 29 || i == 33)
                            bytes = BitConverter.GetBytes((float)fValues[i]);
                        else
                            bytes = BitConverter.GetBytes((int)fValues[i]);

                        Array.Copy(bytes, 0, byteArray, i * 4, 4);
                    }
                    valueBytes = byteArray;
                    break;
                case "QF9":
                    commandBytes = QUERY_FINAL_THICKNESS;
                    break;
                case "QF16":
                    commandBytes = QUERY_TOOL_FACTOR;
                    break;
                case "QF28":
                    commandBytes = QUERY_DENSITY;
                    break;
                case "QF29":
                    commandBytes = QUERY_ZRATIO;
                    break;
                default:
                    break;
            }

            // Invalid command.
            if (commandBytes == null)
            {
                return -1;
            }

            CommandInfo info;
            info.id = Interlocked.Increment(ref lCommandId);
            info.command = commandBytes;
            info.value = valueBytes;
            info.priority = priority;
            CommandQueue.Enqueue(info);

            return info.id;
        }

        // Do main process.
        private void DoProcess()
        {
            lTimeStamp = XtalStopwatch.ElapsedMilliseconds / MEASUREMENT_INTERVAL;

            // Get first command from CmdQueue.
            long id = 0;
            byte[] command = null;
            byte[] value = null;
            int priority = 0;
            if (CommandQueue.Count > 0)
            {
                CommandInfo info = CommandQueue.Dequeue();
                id = info.id;
                command = info.command;
                value = info.value;
                priority = info.priority;
            }
            // Read all status if ProcessInfoList is empty or timestamp is increased.
            else if (ProcessInfoList.Count == 0 || ProcessInfoList.First.Value.timestamp < lTimeStamp - 1)
            {
                if (ProcessInfoList.Count > 0 && ProcessInfoList.Last.Value.timestamp <= lTimeStamp - 4)
                {
                    ProcessInfoList.RemoveLast();
                }
                ReadAllStatus();
                return;
            }

            // No command to execute.
            if (command == null)
            {
                return;
            }

            Preprocess(command);
            SendCommand(command, value);

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
                ResponseMap.Add(id, response);
            }
            else
            {
                ErrorCode = XtalErrorCode.DataError;
                Alarm();
            }
        }

        private void Preprocess(byte[] command)
        {
            // R: 0x52;  S: 0x53;  UF: 0x5546
            string cmdStr = null;
            if (command[0] == 0x52 || command[0] == 0x53)
            {
                cmdStr = string.Empty + command[0] + command[1];
            }
            else if (command[0] == 0x55 && command[1] == 0x46)
            {
                cmdStr = string.Empty + command[0] + command[1] + command[2];
            }
            else
            {
                cmdStr = string.Empty;
            }

            switch (cmdStr)
            {
                case "R0":
                case "R1":
                case "R2":
                case "R12":
                    ProcessInfoList.Clear();
                    break;
                default:
                    break;
            }
        }

        // Standard Command Packet (Host to XTC/3 Message)
        // Format:        <Length><Message><Checksum>
        // Length(bytes):  2       >= 1     1
        private void SendCommand(byte[] command, byte[] value)
        {
            try
            {
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();

                byte[] length = new byte[2];
                byte[] message = null;
                if (value != null)
                {
                    int len = command.Length + value.Length;
                    length[0] = (byte)(len % 256);
                    length[1] = (byte)((len / 256) % 256);
                    message = new byte[len];
                    Buffer.BlockCopy(command, 0, message, 0, command.Length);
                    Buffer.BlockCopy(value, 0, message, command.Length, value.Length);
                }
                else
                {
                    int len = command.Length;
                    length[0] = (byte)(len % 256);
                    length[1] = (byte)((len / 256) % 256);
                    message = new byte[len];
                    Buffer.BlockCopy(command, 0, message, 0, command.Length);
                }
                byte[] checksum = new byte[1] { Checksum(message, 0, message.Length) };

                byte[] packet = new byte[message.Length + 3];
                Buffer.BlockCopy(length, 0, packet, 0, length.Length);
                Buffer.BlockCopy(message, 0, packet, length.Length, message.Length);
                Buffer.BlockCopy(checksum, 0, packet, length.Length + message.Length, checksum.Length);

                ComPort.Write(packet, 0, packet.Length);
            }
            catch (Exception ex)
            {
                ErrorCode = XtalErrorCode.SendError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("XTC3S -> SendCommand(): " + ex.ToString(), DeviceType.Xtal);
            }
        }

        // Sum of all bytes, modulo 256.
        private byte Checksum(byte[] message, int offset, int count)
        {
            int sum = 0;
            for (int i = offset; i < offset + count && i < message.Length; i++)
            {
                sum += message[i];
            }

            return (byte)(sum % 256);
        }

        // Standard Response Packet (XTC/3 to Host Message)
        // Format:        <Length><CCB><Timer><Response Message><Checksum>
        // Length(bytes):  2       1    1      >= 1              1
        private byte[] ReceiveResponse()
        {
            byte[] length = new byte[2];
            byte[] packet = null;
            int bytesRead = 0;
            int count = 0;

            try
            {
                int value = 0;
                while (bytesRead < 2 && count < MAX_TRY_TIMES)
                {
                    value = ComPort.ReadByte();
                    if (value != -1)
                    {
                        length[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }

                int len = length[1] * 256 + length[0];
                packet = new byte[len + 3];
                packet[0] = length[0];
                packet[1] = length[1];
                while (bytesRead < packet.Length && count < MAX_TRY_TIMES)
                {
                    value = ComPort.ReadByte();
                    if (value != -1)
                    {
                        packet[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }

                return packet;
            }
            catch (Exception ex)
            {
                ErrorCode = XtalErrorCode.ReceiveError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("XTC3S -> ReceiveResponse(): " + ex.ToString(), DeviceType.Xtal);
            }

            return null;
        }

        private bool CheckData(byte[] data)
        {
            // Check data length.
            if (data == null || data.Length < 6 || data.Length != (data[1] * 256 + data[0]) + 3)
            {
                ErrorMessage = "Data length error!" + Environment.NewLine
                    + "Length: " + ((data == null) ? "null" : data.Length.ToString());
                return false;
            }

            // Verify checksum.
            byte sum = Checksum(data, 2, data.Length - 3);
            if (sum != data[data.Length - 1])
            {
                ErrorMessage = "Checksum error!" + Environment.NewLine
                    + "Received: " + data[data.Length - 1] + Environment.NewLine
                    + "Calculated: " + sum;
                return false;
            }

            // Check CCB and packet error code.
            if (data[2] == 0x80)
            {
                ErrorMessage = "Packet error!" + Environment.NewLine
                    + "Code: " + data[4];
                return false;
            }

            // Check ACK and response error code.
            if (data[4] == ACK)
            {
                return true;
            }
            else
            {
                ErrorMessage = "Response error!" + Environment.NewLine
                    + "Code: " + data[4];
                return false;
            }
        }

        /// <summary>
        /// Gets the Response message associated with the command id.
        /// </summary>
        /// <param name="id">The command id returned by SetCommand()</param>
        /// <returns>The response message, <b>null</b> if an error has occurred.</returns>
        public override string GetResponse(long id)
        {
            if (!IsXtalOpen)
            {
                return null;
            }

            int count = 0;
            byte[] response = null;
            while (!ResponseMap.ContainsKey(id) && count < MAX_TRY_TIMES)
            {
                Thread.Sleep(WAIT_INTERVAL);
                count++;
            }
            if (ResponseMap.ContainsKey(id))
            {
                response = ResponseMap[id];
                ResponseMap.Remove(id);
            }
            else
            {
                return null;
            }

            if (response.Length > 6)
            {
                byte[] message = new byte[response.Length - 6];
                Buffer.BlockCopy(response, 5, message, 0, message.Length);

                return Convert.ToBase64String(message);
            }
            else
            {
                return null;
            }
        }

        // Read process info.
        private void ReadAllStatus()
        {
            StatusAll[StatusAll.Length - 1] = (byte)((bActionValue + lTimeStamp) % 256);
            SendCommand(StatusAll, null);

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
                ProcessInfo info;
                info.timestamp = lTimeStamp;
                info.crystalFail = (response[S0_CRYSTAL_STATUS_INDEX + 5] & (byte)0x01) == 1 ? true : false;
                info.rate = BitConverter.ToSingle(response, S0_RATE_INDEX + 5);
                info.thickness = BitConverter.ToSingle(response, S0_THICKNESS_INDEX + 5);
                info.frequency = BitConverter.ToInt32(response, S0_FREQUENCY_INDEX + 5) * FREQ_DDS_MULTIPLIER;
                info.life = (info.frequency / 10000.0) % 100.0;
                //info.deposit = (response[S0_CURRENT_STATE_INDEX + 5]) == 7 ? true : false;
                //info.idle = (response[S0_CURRENT_STATE_INDEX + 5]) == 12 ? true : false;
                if (CheckProcessInfo(info))
                {
                    CrystalFail = info.crystalFail;
                    dCurrentRate = info.rate;
                    dCurrentThickness = info.thickness;
                    dCurrentFrequency = info.frequency;
                    dCurrentLife = info.life;
                    //bDepositState = info.deposit;
                    //bIdleState = info.idle;
                    ProcessInfoList.AddFirst(info);
                }
                else
                {
                    ErrorCode = XtalErrorCode.DataError;
                    Alarm();
                }
            }
            else
            {
                ErrorCode = XtalErrorCode.DataError;
                Alarm();
            }
        }

        private bool CheckProcessInfo(ProcessInfo newInfo)
        {
            if (ProcessInfoList.Count == 0)
            {
                return true;
            }

            ProcessInfo oldInfo = ProcessInfoList.First.Value;
            StringBuilder message = new StringBuilder();
            if (newInfo.timestamp <= oldInfo.timestamp)
            {
                message.AppendLine("Time stamp error");
            }
            if (dRateTolerance != 0
                && Math.Abs((newInfo.rate - oldInfo.rate)) > (newInfo.timestamp - oldInfo.timestamp) * dRateTolerance)
            {
                message.AppendLine("Rate error");
            }
            if (dThicknessTolerance != 0
                && Math.Abs((newInfo.thickness - oldInfo.thickness)) > (newInfo.timestamp - oldInfo.timestamp) * dThicknessTolerance)
            {
                message.AppendLine("Thickness error");
            }
            if (dFrequencyTolerance != 0
                && Math.Abs((newInfo.frequency - oldInfo.frequency)) > (newInfo.timestamp - oldInfo.timestamp) * dFrequencyTolerance)
            {
                message.AppendLine("Frequency error");
            }

            if (message.Length > 0)
            {
                ErrorMessage = message.ToString();
                return false;
            }
            else
            {
                return true;
            }
        }

        /// <summary>
        /// Gets the status message.
        /// </summary>
        /// <returns>The status message, or an empty string if no information is available.</returns>
        public override string GetAllStatus()
        {
            string status = string.Empty;
            if (ProcessInfoList.Count > 0)
            {
                ProcessInfo info = ProcessInfoList.First.Value;
                status = info.crystalFail + "," + info.rate + "," + info.thickness + "," + info.frequency + "," + info.life;
            }

            return status;
        }

        public override bool IsCrystalFail()
        {
            if (ProcessInfoList.Count > 0)
            {
                return ProcessInfoList.First.Value.crystalFail;
            }

            long id = SetCommand("S14", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    return value[0] == 1 ? true : false;
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> IsCrystalFail(): " + ex.ToString(), DeviceType.Xtal);
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the current rate.
        /// </summary>
        /// <returns>The current rate.</returns>
        public override double GetRate()
        {
            if (ProcessInfoList.Count > 0)
            {
                return ProcessInfoList.First.Value.rate;
            }

            long id = SetCommand("S1", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    return BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> GetRate(): " + ex.ToString(), DeviceType.Xtal);
                    return 0;
                }
            }
            else
            {
                return 0;
            }
        }

        /// <summary>
        /// Gets the current thickness.
        /// </summary>
        /// <returns>The current thickness.</returns>
        public override double GetThickness()
        {
            if (ProcessInfoList.Count > 0)
            {
                return ProcessInfoList.First.Value.thickness;
            }

            long id = SetCommand("S3", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    return BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> GetThickness(): " + ex.ToString(), DeviceType.Xtal);
                    return 0;
                }
            }
            else
            {
                return 0;
            }
        }

        /// <summary>
        /// Gets the crystal life.
        /// </summary>
        /// <returns>The crystal life.</returns>
        public override double GetLife()
        {
            // Get the xtal life from raw frequency.
            return (GetFrequency() / 10000.0) % 100.0;
        }

        /// <summary>
        /// Gets the raw frequency.
        /// </summary>
        /// <returns>The raw frequency.</returns>
        public override double GetFrequency()
        {
            if (ProcessInfoList.Count > 0)
            {
                return ProcessInfoList.First.Value.frequency;
            }

            long id = SetCommand("S13", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    return BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> GetFrequency(): " + ex.ToString(), DeviceType.Xtal);
                    return 0;
                }
            }
            else
            {
                return 0;
            }
        }

        /// <summary>
        /// Gets End of process flag
        /// </summary>
        /// <returns>1 = true, 0 = false</returns>
        public override bool GetEndOfProcess()
        {
            long id = SetCommand("S17", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    return value[0] == 1 ? true : false;
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> GetEndOfProcess(): " + ex.ToString(), DeviceType.Xtal);
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Starts the next layer of the active process.
        /// </summary>
        public override void RemoteStart()
        {
            SetCommand("R0", null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Stops the layer, puts power to zero, closes shutters, etc.
        /// </summary>
        public override void RemoteStop()
        {
            SetCommand("R1", null, PRIORITY_HIGH);
        }

        /// <summary>
        /// If in Stop, resets to the Ready state, at the beginning of the process.
        /// </summary>
        public override void RemoteReset()
        {
            SetCommand("R2", null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Zeroes the thickness of the current layer.
        /// </summary>
        public override void RemoteZeroThick()
        {
            SetCommand("R12", null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Sounds an audible beep.
        /// </summary>
        public override void RemoteBeep()
        {
            SetCommand("R21", null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Updates the rise time 1.
        /// </summary>
        /// <param name="riseTime1"></param>
        public override void UpdateRiseTime1(int riseTime1)
        {
            if (riseTime1 >= 0 && riseTime1 <= 5999)
            {
                SetCommand("UF0", riseTime1.ToString(), PRIORITY_HIGH);
                iRiseTime1 = riseTime1;
            }
        }

        /// <summary>
        /// Updates the soak power 1.
        /// </summary>
        /// <param name="soakPower1"></param>
        public override void UpdateSoakPower1(double soakPower1)
        {
            if(soakPower1 >= 0.0 && soakPower1 <= 100.0)
            {
                SetCommand("UF1", soakPower1.ToString(), PRIORITY_HIGH);
                dSoakPower1 = soakPower1;
            }
        }

        /// <summary>
        /// Updates the soak time 1.
        /// </summary>
        /// <param name="soakTime1"></param>
        public override void UpdateSoakTime1(int soakTime1)
        {
            if(soakTime1 >= 0 && soakTime1 <= 5999)
            {
                SetCommand("UF2", soakTime1 .ToString(), PRIORITY_HIGH);
                iSoakTime1 = soakTime1;
            }
        }

        /// <summary>
        /// Updates the rise time 2.
        /// </summary>
        /// <param name="riseTime2"></param>
        public override void UpdateRiseTime2(int riseTime2)
        {
            if (riseTime2 >= 0 && riseTime2 <= 5999)
            {
                SetCommand("UF3", riseTime2.ToString(), PRIORITY_HIGH);
                iRiseTime2 = riseTime2;
            }
        }

        /// <summary>
        /// Updates the soak power 2.
        /// </summary>
        /// <param name="soakPower2"></param>
        public override void UpdateSoakPower2(double soakPower2)
        {
            if (soakPower2 >= 0.0 && soakPower2 <= 100.0)
            {
                SetCommand("UF4", soakPower2.ToString(), PRIORITY_HIGH);
                dSoakPower2 = soakPower2;
            }
        }

        /// <summary>
        /// Updates the soak time 2.
        /// </summary>
        /// <param name="soakTime2"></param>
        public override void UpdateSoakTime2(int soakTime2)
        {
            if (soakTime2 >= 0 && soakTime2 <= 5999)
            {
                SetCommand("UF5", soakTime2.ToString(), PRIORITY_HIGH);
                iSoakTime2 = soakTime2;
            }
        }

        /// <summary>
        /// Updates the deposit rate.
        /// </summary>
        /// <param name="rate">The deposit rate.</param>
        public override void UpdateDepositRate(double rate)
        {
            if (rate >= 0.0 && rate <= 999.9)
            {
                SetCommand("UF8", rate.ToString(), PRIORITY_HIGH);
                dDepositRate = rate;
            }
        }

        /// <summary>
        /// Updates the final thickness.
        /// </summary>
        /// <param name="thickness">The final thickness.</param>
        public override void UpdateFinalThickness(double thickness)
        {
            if (thickness >= 0.0 && thickness <= 999.9)
            {
                SetCommand("UF9", thickness.ToString(), PRIORITY_HIGH);
                dFinalThickness = thickness;
            }
        }
        /// <summary>
        /// Update Rate Watcher Accuracy.
        /// </summary>
        /// <param name="accuracy"></param>
        public override void UpdateRateWatcherAccuracy(int accuracy)
        {
            if(accuracy >= 1 && accuracy <= 99)
            {
                SetCommand("UF13", accuracy.ToString(), PRIORITY_HIGH);
                iRateWatcherAccuracy = accuracy;
            }
        }

        /// <summary>
        /// Update RW Hold Time.
        /// </summary>
        /// <param name="holdTime"></param>
        public override void UpdateRWHoldTime(int holdTime)
        {
            if(holdTime >= 0 && holdTime <= 5999)
            {
                SetCommand("UF14", holdTime.ToString(), PRIORITY_HIGH);
                iRWHoldTime = holdTime;
            }
        }
        /// <summary>
        /// Update the tool factor2.
        /// </summary>
        /// <param name="toolFactor2"></param>
        public override void UpdateToolFactor2(double toolFactor2)
        {
            if (toolFactor2 >= 10.0 && toolFactor2 <= 500.0)
            {
                SetCommand("UF17", toolFactor2.ToString(), PRIORITY_HIGH);
                dToolFactor2 = toolFactor2;
            }
        }

        /// <summary>
        /// Update the Control Gain.
        /// </summary>
        /// <param name="controlGain"></param>
        public override void UpdateControlGain(double controlGain)
        {
            if(controlGain >= 00.01 && controlGain <= 100.0)
            {
                SetCommand("UF24", controlGain.ToString(), PRIORITY_HIGH);
                dControlGain = controlGain;
            }
        }
        /// <summary>
        /// Update the Control Time Constant.
        /// </summary>
        /// <param name="second"></param>
        public override void UpdateControlTimeConstant(double second)
        {
            if(second >= 0.1 && second <= 100.0)
            {
                SetCommand("UF25", second.ToString(), PRIORITY_HIGH);
                dControlTimeConstant = second;
            }
        }
        /// <summary>
        /// Update the Control Dead Time
        /// </summary>
        /// <param name="second"></param>
        public override void UpdateControlDeadTime(double second)
        {
            if( second >= 0.1 && second <= 100.0)
            {
                SetCommand("UF26", second.ToString(), PRIORITY_HIGH);
                dControlDeadTime = second;
            }
        }
        /// <summary>
        /// Update the Max Power.
        /// </summary>
        /// <param name="maxPower"></param>
        public override void UpdateMaxPower(double maxPower)
        {
            if(maxPower >= 0.0 &&  maxPower <= 100.0)
            {
                SetCommand("UF27", maxPower.ToString(), PRIORITY_HIGH);
                dMaxPower = maxPower;
            }
        }
        public override void UpdateControlDelayTime(int time)
        {
            if(time >= 0 && time <= 5999)
            {
                SetCommand("UF34", time.ToString(), PRIORITY_HIGH);
                iControlDelayTime = time;
            }
        }
        /// <summary>
        /// Updates the tool factor.
        /// </summary>
        /// <param name="toolFactor">The tool factor.</param>
        public override void UpdateToolFactor(double toolFactor)
        {
            if (toolFactor >= 10.0 && toolFactor <= 500.0)
            {
                SetCommand("UF16", toolFactor.ToString(), PRIORITY_HIGH);
                dToolFactor = toolFactor;
            }
        }

        /// <summary>
        /// Updates the density.
        /// </summary>
        /// <param name="density">The density.</param>
        public override void UpdateDensity(double density)
        {
            if (density >= 0.50 && density <= 99.99)
            {
                SetCommand("UF28", density.ToString(), PRIORITY_HIGH);
                dDensity = density;
            }
        }

        /// <summary>
        /// Updates the Z-Ratio.
        /// </summary>
        /// <param name="zratio">The Z-Ratio.</param>
        public override void UpdateZRatio(double zratio)
        {
            if (zratio >= 0.100 && zratio <= 9.999)
            {
                SetCommand("UF29", zratio.ToString(), PRIORITY_HIGH);
                dZRatio = zratio;
            }
        }

        /// <summary>
        /// Updates all film parameters.
        /// </summary>
        /// <param name="xtalParams">All the film parameters.</param>
        public override void UpdateAllParams(double[] filmParams)
        {
            string strParams = string.Join(",", filmParams);
            SetCommand("UF255", strParams, PRIORITY_HIGH);
        }
        /// <summary>
        /// Query the final thickness.
        /// </summary>
        /// <returns>The final thickness.</returns>
        public override double QueryFinalThickness()
        {
            long id = SetCommand("QF9", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    dFinalThickness = BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> QueryFinalThickness(): " + ex.ToString(), DeviceType.Xtal);
                }

                return dFinalThickness;
            }
            else
            {
                return dFinalThickness;
            }
        }

        /// <summary>
        /// Query the tool factor.
        /// </summary>
        /// <returns>The tool factor.</returns>
        public override double QueryToolFactor()
        {
            long id = SetCommand("QF16", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    dToolFactor = BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> QueryToolFactor(): " + ex.ToString(), DeviceType.Xtal);
                }

                return dToolFactor;
            }
            else
            {
                return dToolFactor;
            }
        }

        public override double QueryDensity()
        {
            long id = SetCommand("QF28", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    dDensity = BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> QueryDensity(): " + ex.ToString(), DeviceType.Xtal);
                }

                return dDensity;
            }
            else
            {
                return dDensity;
            }
        }

        public override double QueryZRatio()
        {
            long id = SetCommand("QF29", null, PRIORITY_NORMAL);
            string response = GetResponse(id);
            if (response != null)
            {
                try
                {
                    byte[] value = Convert.FromBase64String(response);
                    dZRatio = BitConverter.ToSingle(value, 0);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("XTC3S -> QueryZRatio(): " + ex.ToString(), DeviceType.Xtal);
                }

                return dZRatio;
            }
            else
            {
                return dZRatio;
            }
        }

        public override void UpdateXtalParameters(int film, double[] parameters)
        {
            if (parameters.Length == 5)
            {
                dDepositRate = parameters[0];
                dDensity = parameters[1];
                dZRatio = parameters[2];
                dToolFactor = parameters[3];
                dFinalThickness = parameters[4];

                UpdateDensity(parameters[1]);
                UpdateZRatio(parameters[2]);
                UpdateFinalThickness(parameters[4]);
            }
        }

        /// <summary>
        /// Gets the error code.
        /// </summary>
        /// <returns>The error code.</returns>
        public override XtalErrorCode GetErrorCode()
        {
            return ErrorCode;
        }

        /// <summary>
        /// Gets the error message.
        /// </summary>
        /// <returns>The error message for the error code.</returns>
        public override string GetErrorMessage()
        {
            return ErrorMessage;
        }

        private void Alarm()
        {
            if (ErrorHandler != null)
            {
                ErrorHandler(ErrorCode, ErrorMessage);
            }
        }
    }
}
