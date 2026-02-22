//#define TCP_IP
#define COM_PORT

using CoaterLib;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

namespace PLCLib
{
    // Command format: [Header][Command header][Data][Check]
    // Length (bytes):  3       16                    1

    // Header: 3 bytes
    // [Start code][Data count(L)][Data count(H)]
    //  = 0x5A      = bytes of (Command header + Data + Check)

    // Command header: 16 bytes
    // [Operation status][Connection mode][Connection ID(L)][Connection ID(H)]
    // [0x110000000000][Command][Mode][0x0001][Data bytes(L)][Data bytes(H)]
    //  fixed(6 bytes)                 fixed(2 bytes)

    // Data: <= 492 bytes

    // Check: 1 byte
    // [BCC (all bytes except for start code)]

    // Status List:
    // -------------------------------------------------
    // Code | Status                       | Description
    // -------------------------------------------------
    //  00h | Ended normally               | The processing of command is completed successfully.
    //  10h | CPU error                    | Command cannot be executed because an abnormality occurred on the CPU.
    //  11h | CPU running                  | Command cannot be executed because the CPU is running.
    //  12h | Command unexecutable         | Command cannot be executed due to the key switch condition of the CPU.
    //  20h | Undefined command            | CPU received undefined command or mode.
    //  22h | Parameter error              | Setting error was found in command header part.
    //  23h | Transmission interlocked     | Transmission is interlocked by a command from other device.
    //  28h | Processing a command         | Requested command cannot be executed because other command is now being executed.
    //  2Bh | Remote loader now processing | Requested command cannot be executed because D300win loader is now processing.
    //  2Fh | Initialization not completed | Requested command cannot be executed because the system is now being initialized.
    //  40h | Data setting error           | Invalid data type or number was specified.
    //  41h | Inexistent data              | Specified data cannot be found.
    //  44h | Memory address setting error | Specified address exceeds the valid range.
    //  45h | Memory size over             | Address + the number of read/write words exceed the valid range.
    //  A0h | Command send destination     | No module exists at specified destination station number.
    //      | setting error                |
    //  A2h | No response to command       | No response data is returned from the remote module.
    //  A4h | SX bus send error            | Command cannot be communicated because an abnormality occurred on the SX bus.
    //  A5h | SX bus send NAK              | Command cannot be communicated because NAK occurred while sending data via SX bus.
    //  FFh | Specification at sending     | "Operation status" must be set to FF when issuing a request command.
    //      | request command              |

    /// <summary>
    /// Represents a MicrexSX device.
    /// </summary>
    public class MicrexSX : PLCContext, IMicrexSX
    {
        private static readonly char VALUE_DELIMITER = ',';   // value1,value2,value3...
        private static readonly char MEMORY_DELIMITER = '.';   // type.address.length

        private readonly string PLC_TIMER_TAG = "MicrexSX";

        private const int PRIORITY_HIGH = 1;
        private const int PRIORITY_NORMAL = 2;
        private const int PRIORITY_LOW = 3;
#if COM_PORT
        private const int PLC_TIMER_INTERVAL = 100;
        private const int WAIT_INTERVAL = 50;   // time to wait before next try
        private const int MAX_TRY_TIMES = 5;   // max try times for reading response
#endif

#if TCP_IP
        private const int PLC_TIMER_INTERVAL = 250;
        private const int WAIT_INTERVAL = 50;   // time to wait before next try
        private const int MAX_TRY_TIMES = 10;   // max try times for reading response
#endif
        private const int READ_ALL_INTERVAL = 250;
        //private string READ_ALL_ADDRESS = "2.200.40";
        private string[] READ_ALL_ADDRESS;
        private string[] EGUN_POWER_ON;
        private string[] EGUN_POWER_OFF;
        private string[] GUN1_ACC_ON;
        private string[] GUN1_FIL_ON;
        private string[] GUN1_OFF;
        private string[] GUN2_ACC_ON;
        private string[] GUN2_FIL_ON;
        private string[] GUN2_OFF;
        private string[] SHUTTER1_OPEN;
        private string[] SHUTTER1_CLOSE;
        private string[] SHUTTER2_OPEN;
        private string[] SHUTTER2_CLOSE;
        private string[] SHUTTER3_OPEN;
        private string[] SHUTTER3_CLOSE;
        private string[] SHUTTER4_OPEN;
        private string[] SHUTTER4_CLOSE;
        private string[] MASKER1_ON;
        private string[] MASKER1_OFF;
        private string[] MASKER2_ON;
        private string[] MASKER2_OFF;
        private string[] GAS_ON;
        private string[] GAS_OFF;
        private string[] BOAT_S1_ON;
        private string[] BOAT_S1_OFF;
        private string[] BOAT_S2_ON;
        private string[] BOAT_S2_OFF;
        private string[] BOAT_S3_ON;
        private string[] BOAT_S3_OFF;
        private string[] BOAT_S4_ON;
        private string[] BOAT_S4_OFF;
        private string[] AR_ON;
        private string[] AR_OFF;
        private string[] VENT;
        private string[] PUMP;
        private string[] CRYSTAL_SWITCH;
        private string[] CRYSTAL_CHECK;
        private string[] IONSRC_FIL_LIFE_ON;
        private string[] IONSRC_FIL_LIFE_OFF;
        private string[] BIAS_ON;
        private string[] BIAS_OFF;
        private string[] PROC_ON;
        private string[] PROC_OFF;
        private string[] CONN_SIGNAL_ON;
        private string[] CONN_SIGNAL_OFF;

        private string[] SET_GAS_FLOW;
        private string[] SET_BOAT_POWER;
        private string[] SET_GUN1_POWER;
        private string[] SET_GUN1_SWEEP;
        private string[] SET_GUN2_POWER;
        private string[] SET_GUN2_SWEEP;
        private string[] SET_GUN1_CRUCIBLE;
        private string[] SET_GUN2_CRUCIBLE;
        private string[] SET_PLC_ALARM;
        private string[] SET_CONN_CHECKTIME;
        private string[] SET_BIAS_V;
        private string[] SET_BIAS_I;
        private string[] SET_BIAS_P;

		// 20251002 added by Brian: Sweep XPYSXSYS
		private string[] SET_GUN1_XP;
		private string[] SET_GUN1_YP;
		private string[] SET_GUN1_XS;
		private string[] SET_GUN1_YS;
		private string[] SET_GUN2_XP;
		private string[] SET_GUN2_YP;
		private string[] SET_GUN2_XS;
		private string[] SET_GUN2_YS;
		private string[] GET_ALL_STATUS;
        private string[] GET_ALL_STATUS2;
        private string[] INDEX_STATUS1;
        private string[] INDEX_STATUS2;
        private string[] INDEX_STATUS3;
        private string[] INDEX_CRYSTAL_STATUS;
        private string[] INDEX_CHAMBER_VACUUM;
        private string[] INDEX_POLYCOLD_TEMP;
        private string[] INDEX_ROTATE_SPEED;
        private string[] INDEX_HEATER_TEMP;
        private string[] INDEX_GAS_FLOW;
        private string[] INDEX_PUMP_TIME;
        private string[] INDEX_GUN1_CRUCIBLE;
        private string[] INDEX_GUN2_CRUCIBLE;
        private string[] INDEX_PLC_ALARM;
        private string[] INDEX_GUN1_EMISSION;
        private string[] INDEX_GUN2_EMISSION;

        private string[] GET_STATUS1;
        private string[] GET_STATUS2;
        private string[] GET_STATUS3;
        private string[] GET_CRYSTAL_STATUS;
        private string[] GET_CHAMBER_VACUUM;
        private string[] GET_POLYCOLD_TEMP;
        private string[] GET_ROTATE_SPEED;
        private string[] GET_HEATER_TEMP;
        private string[] GET_GAS_FLOW;
        private string[] GET_PUMP_TIME;
        private string[] GET_GUN1_CRUCIBLE;
        private string[] GET_GUN2_CRUCIBLE;
        private string[] GET_PLC_ALARM;
        private string[] GET_GUN1_EMISSION;
        private string[] GET_GUN2_EMISSION;
        private string[] GET_BIAS_V;
        private string[] GET_BIAS_I;
        private string[] GET_BIAS_P;

#if COM_PORT
        private byte[] Header = { 0x5A, 0x00, 0x00 };
        private byte[] CommandHeader
            = { 0xFF, 0x7A, 0x00, 0x00, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x01, 0x00, 0x00 };

        private MicrexSXSP ComPort;
#endif
#if TCP_IP
        private byte[] Header = { 0xFB, 0x80, 0x80, 0x00 };
        private byte[] CommandHeader
            = { 0xFF, 0x7A, 0x00, 0x00, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x01, 0x00, 0x00 };
        private VCSocket Socket;
        private const string CLIENT = "192.168.0.1";
        private const int PORT = 507;
#endif
        private long lTimeStamp;   // time stamp for ProcessInfo
        private long lCommandId = 0;   // last command id

        private struct CommandInfo
        {
            internal long id;
            internal string command;
            internal string memory;
            internal string value;
            internal int priority;
        }

        private struct ProcessInfo
        {
            internal long timestamp;
            internal double chamberVacuum;
            internal double polycoldTemp;
            internal int rotateSpeed;
            internal double heaterTemp;
            internal double gasFlow;
            //internal double o2Flow;
            //internal double arFlow;
            internal int pumpTime;
            internal int crucible1Position;
            internal int crucible2Position;
            internal int crystalNo;
            //internal bool crystalOK;
            internal double egun1EmiCurrent;
            internal double egun2EmiCurrent;
            internal int plcAlarm;
            //internal double biasVoltage; //20240416 added by Chiao
            //internal double biasCurrent; //20240416 added by Chiao
            //internal double biasPower;  //20240416 added by Chiao
        }

        private PriorityQueue<CommandInfo> CommandQueue;   // internal command queue, sorted by priority
        private Dictionary<long, byte[]> ResponseMap;   // responses for individual commands
        private LinkedList<ProcessInfo> ProcessInfoList;   // status infos
        //private Dictionary<string, string> AddressMap;   // command - address mapping
        private Dictionary<string, string> ConfigMap;
        private Dictionary<string, string[]> AddressMap;

		// 20251002 added by Brian: 數值快取，避免重複寫入相同數值造成效能問題
		private float lastGun1XP = float.NaN;
		private float lastGun1YP = float.NaN;
		private float lastGun1XS = float.NaN;
		private float lastGun1YS = float.NaN;
		private float lastGun2XP = float.NaN;
		private float lastGun2YP = float.NaN;
		private float lastGun2XS = float.NaN;
		private float lastGun2YS = float.NaN;
		private object xpLock = new object();
		private object ypLock = new object();
		private object xsLock = new object();
		private object ysLock = new object();
		private float gun1xpOffset = 0;
		private float gun1ypOffset = 0;
		private float gun1xsRatio = 1;
		private float gun1ysRatio = 1;
		private float gun2xpOffset = 0;
		private float gun2ypOffset = 0;
		private float gun2xsRatio = 1;
		private float gun2ysRatio = 1;


		private int RACounter = 0;

        public bool[] PLCStatus;
        public int EGun1Shutter = -1;
        public int EGun2Shutter = -1;
        public int BoatShutter = -1;
        public int IonSrcShutter = -1;

		public class Preference
		{
			public string key { get; set; }
			public string value { get; set; }
		}

		// Comparer for CommandQueue.
		private class PriorityComparer : Comparer<CommandInfo>
        {
            public override int Compare(CommandInfo cmd1, CommandInfo cmd2)
            {
                return cmd1.priority - cmd2.priority;
            }
        }
		private float Gun1XPOffset
		{
			get
			{
				lock (xpLock)
				{
					return gun1xpOffset;
				}
			}
			set
			{
				lock (xpLock)
				{
					gun1xpOffset = value;
				}
			}
		}
		private float Gun1YPOffset
		{
			get
			{
				lock (ypLock)
				{
					return gun1ypOffset;
				}
			}
			set
			{
				lock (ypLock)
				{
					gun1ypOffset = value;
				}
			}
		}
		private float Gun1XSRatio
		{
			get
			{
				lock (xsLock)
				{
					return gun1xsRatio;
				}
			}
			set
			{
				lock (xsLock)
				{
					gun1xsRatio = value;
				}
			}
		}
		private float Gun1YSRatio
        {
            get
            {
                lock (ysLock)
                {
                    return gun1ysRatio;
                }
            }
            set
            {
                lock (ysLock)
                {
					gun1ysRatio = value;
                }
            }
		}

		private float Gun2XPOffset
		{
			get
			{
				lock (xpLock)
				{
					return gun2xpOffset;
				}
			}
			set
			{
				lock (xpLock)
				{
					gun2xpOffset = value;
				}
			}
		}
		private float Gun2YPOffset
		{
			get
			{
				lock (ypLock)
				{
					return gun2ypOffset;
				}
			}
			set
			{
				lock (ypLock)
				{
					gun2ypOffset = value;
				}
			}
		}
		private float Gun2XSRatio
		{
			get
			{
				lock (xsLock)
				{
					return gun2xsRatio;
				}
			}
			set
			{
				lock (xsLock)
				{
					gun2xsRatio = value;
				}
			}
		}
		private float Gun2YSRatio
		{
			get
			{
				lock (ysLock)
				{
					return gun2ysRatio;
				}
			}
			set
			{
				lock (ysLock)
				{
					gun2ysRatio = value;
				}
			}
		}

		/// <summary>
		/// Initializes a new instance of the MicrexSX class.
		/// </summary>
		/// <param name="configFile">The config file to read.</param>
		/// <param name="delimiter">The delimiter that separates key-value pairs.</param>
		public MicrexSX(string configFile, string addressFile, string egunFile, string delimiter)
        {
            CommandQueue = new PriorityQueue<CommandInfo>(new PriorityComparer());
            ResponseMap = new Dictionary<long, byte[]>();
            ProcessInfoList = new LinkedList<ProcessInfo>();
            ConfigMap = new Dictionary<string, string>();
            AddressMap = new Dictionary<string, string[]>();
            PLCStatus = new bool[48];

            PLCStopwatch = new System.Diagnostics.Stopwatch();

            CurrentState = PLCState.Close;
            ErrorCode = PLCErrorCode.None;
            ErrorMessage = string.Empty;

            ReadConfigFile(configFile, delimiter);
            ReadAddressFile(addressFile, delimiter);
            ReadSweepChannel();

		}
		//public void SavePreferences(string jsonFilePath, List<Preference> preferences)
		//{
		//	// 格式化輸出（容易閱讀）
		//	string jsonText = JsonConvert.SerializeObject(preferences, Newtonsoft.Json.Formatting.Indented);

		//	// 寫入檔案
		//	File.WriteAllText(jsonFilePath, jsonText);
		//}
		public List<Preference> LoadPreferences(string jsonFilePath)
		{
			if (!File.Exists(jsonFilePath))
				throw new FileNotFoundException("找不到指定的 JSON 檔案。");

			string jsonText = File.ReadAllText(jsonFilePath);
			List<Preference> preferences = JsonConvert.DeserializeObject<List<Preference>>(jsonText);

			return preferences;
		}
		private void ReadSweepChannel()
		{
			string path = @"D:\LP\config\Sweep.json";
			List<Preference> prefs = LoadPreferences(path);

			foreach (var p in prefs)
			{
				switch (p.key)
				{
					//case "DAChannelGun1XP":
					//	ChannelGun1XP = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun1XS":
					//	ChannelGun1XS = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun1YP":
					//	ChannelGun1YP = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun1YS":
					//	ChannelGun1YS = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun2XP":
					//	ChannelGun2XP = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun2XS":
					//	ChannelGun2XS = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun2YP":
					//	ChannelGun2YP = ushort.Parse(p.value);
					//	break;
					//case "DAChannelGun2YS":
					//	ChannelGun2YS = ushort.Parse(p.value);
						//break;
					case "Gun1XPOffset":
						Gun1XPOffset = float.Parse(p.value);
						break;
					case "Gun1YPOffset":
						Gun1YPOffset = float.Parse(p.value);
						break;
					case "Gun1XSRatio":
						Gun1XSRatio = float.Parse(p.value);
						break;
					case "Gun1YSRatio":
						Gun1YSRatio = float.Parse(p.value);
						break;
					case "Gun2XPOffset":
						Gun2XPOffset = float.Parse(p.value);
						break;
					case "Gun2YPOffset":
						Gun2YPOffset = float.Parse(p.value);
						break;
					case "Gun2XSRatio":
						Gun2XSRatio = float.Parse(p.value);
						break;
					case "Gun2YSRatio":
						Gun2YSRatio = float.Parse(p.value);
						break;
				}
			}
		}

		private void ReadConfigFile(string configFile, string delimiter)
        {
            // Read config file.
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

                string value;
                int iValue;
                if (ConfigMap.TryGetValue("EGun1Shutter", out value)
                    && int.TryParse(value, out iValue))
                {
                    EGun1Shutter = iValue;
                }
                if (ConfigMap.TryGetValue("EGun2Shutter", out value)
                    && int.TryParse(value, out iValue))
                {
                    EGun2Shutter = iValue;
                }
                if (ConfigMap.TryGetValue("BoatShutter", out value)
                    && int.TryParse(value, out iValue))
                {
                    BoatShutter = iValue;
                }
                if (ConfigMap.TryGetValue("IonSrcShutter", out value)
                    && int.TryParse(value, out iValue))
                {
                    IonSrcShutter = iValue;
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> ReadConfigFile(): " + ex.ToString(), DeviceType.PLC);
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

        private void ReadAddressFile(string addressFile, string delimiter)
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(addressFile, FileMode.Open);
                sr = new StreamReader(fs);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(delimiter.ToCharArray());
                    if (words.Length == 2)
                    {
                        AddressMap.Add(words[0], new string[] { words[1] });
                    }
                    else if (words.Length == 3)
                    {
                        AddressMap.Add(words[0], new string[] { words[1], words[2] });
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> ReadAddressFile(): " + ex.ToString(), DeviceType.PLC);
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
        /// Determines whether the connection port is open.
        /// </summary>
        public override bool IsPLCOpen
        {
#if COM_PORT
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
#endif

#if TCP_IP
            get
            {
                if (Socket != null && Socket.IsConnected())
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
#endif
        }

        public override void OpenPLC()
        {
            CurrentState.Open(this);
        }

        public override void ClosePLC()
        {
            CurrentState.Close(this);
        }

        public override void PLCPump(bool skip)
        {
            CurrentState.Pump(this, skip);
        }

        public override void PLCVent()
        {
            CurrentState.Vent(this);
        }

        public override void StartPLC()
        {
            CurrentState.Start(this);
        }

        public override void StopPLC()
        {
            CurrentState.Stop(this);
        }

        public override void SetupPLC(double[] parameters)
        {
            CurrentState.Setup(this, parameters);
        }

        /// <summary>
        /// Opens a new MicrexSX connection.
        /// </summary>
        public override void Open()
        {
            if (IsPLCOpen)
            {
                return;
            }
			// 20251002 added by Brian: 重置數值快取，確保 DAC 重新初始化後會寫入初始值
			lastGun1XP = float.NaN;
			lastGun1YP = float.NaN;
			lastGun1XS = float.NaN;
			lastGun1YS = float.NaN;
			lastGun2XP = float.NaN;
			lastGun2YP = float.NaN;
			lastGun2XS = float.NaN;
			lastGun2YS = float.NaN;

#if COM_PORT
			string spMode = string.Empty;
            string portName = string.Empty;
            string baudRate = string.Empty;
            string readTimeout = string.Empty;
            string writeTimeout = string.Empty;

            int iValue;
            if (ConfigMap.TryGetValue("SPMode", out spMode))
            {
                ComPort = new MicrexSXSP(spMode);
            }
            else
            {
                ComPort = new MicrexSXSP(ConnectionMode.Simulation);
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
#endif

#if TCP_IP
            Socket = new VCSocket();
#endif

            try
            {
#if COM_PORT
                ComPort.Handshake = Handshake.None;
                ComPort.Parity = Parity.Even;
                ComPort.DataBits = 8;
                ComPort.StopBits = StopBits.One;

                ComPort.Open();
                //ComPort.Flush();
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();
#endif

#if TCP_IP
                Socket.Connect(CLIENT, PORT);
#endif

                ErrorCode = PLCErrorCode.None;
                ErrorMessage = string.Empty;
                PLCStopwatch.Start();
                PLCTimerID = TimerManager.AddTimer(PLC_TIMER_TAG, PLC_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(PLCTimerID);
                RACounter = 0;
            }
            catch (Exception ex)
            {
                ErrorCode = PLCErrorCode.ConnectError;
                ErrorMessage = ex.Message;
                Alarm();
                Close();
                VCUtils.Log("MicrexSX -> Open(): " + ex.ToString(), DeviceType.PLC);
            }
        }

        /// <summary>
        /// Closes the connection.
        /// </summary>
        public override void Close()
        {
            TimerManager.StopTimer(PLCTimerID);
            TimerManager.RemoveTimer(PLCTimerID);
            PLCStopwatch.Reset();

            CommandQueue.Clear();
            ResponseMap.Clear();
            ProcessInfoList.Clear();
            //AddressMap.Clear();

            if (IsPLCOpen)
            {
                //ComPort.Flush();
#if COM_PORT
                ComPort.Close();
#endif

#if TCP_IP
                Socket.Disconnect();
#endif
            }
        }

        public override void Pump()
        {
            //SetCommand("Write", "2.400.1", "24", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("PUMP", out PUMP))
            {
                SetCommand("Write", PUMP[0], PUMP[1], PRIORITY_HIGH);
            }
        }

        public override void Vent()
        {
            //SetCommand("Write", "2.400.1", "23", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("VENT", out VENT))
            {
                SetCommand("Write", VENT[0], VENT[1], PRIORITY_HIGH);
            }
        }

        /// <summary>
        /// Sets the command to be executed.
        /// </summary>
        /// <param name="command">The command name.</param>
        /// <param name="memory">The memory address associated with the command.</param>
        /// <param name="value">The value to be written (for write command).</param>
        /// <param name="priority">The priority for executing the command.</param>
        /// <returns>The positive ID number for the command, <b>-1</b> if an error has occurred.</returns>
        public override long SetCommand(string command, string memory, string value, int priority)
        {
            if (!IsPLCOpen)
            {
                return -1;
            }

            // Unknown command type.
            if (!command.StartsWith("Read") && !command.StartsWith("Write"))
            {
                return -1;
            }

            if (memory == null || !CheckMemoryAddress(memory))
            {
                return -1;
            }

            CommandInfo info;
            info.id = Interlocked.Increment(ref lCommandId);
            info.command = command;
            info.memory = memory;
            info.value = value;
            info.priority = priority;
            //lock (CommandLock)
            //{
            //    CommandQueue.Enqueue(info);
            //}
            CommandQueue.Enqueue(info);

            return info.id;
        }

        // Check memory address format.
        private bool CheckMemoryAddress(string memory)
        {
            int type;
            string[] mems = memory.Split(MEMORY_DELIMITER);
            if (mems.Length == 3 && int.TryParse(mems[0], out type)
                && VCUtils.IsValidInteger(mems[1], 0, 1999)
                && VCUtils.IsValidInteger(mems[2], 1, 1000))
            {
                if (type == 2 || type == 4 || type == 8)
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

        // Do main process.
        private void DoProcess()
        {
            // Increase lTimeStamp every PROCESS_INFO_INTERVAL milliseconds.
            lTimeStamp = PLCStopwatch.ElapsedMilliseconds / READ_ALL_INTERVAL;
            RACounter++;
            if ((RACounter % 20 == 0) && AddressMap.TryGetValue("GET_HEATER_TEMP", out GET_HEATER_TEMP))
            {
                SetCommand("Read", GET_HEATER_TEMP[0], null, PRIORITY_NORMAL);
                RACounter = 0;
            }

            // Get first command from CmdQueue.
            long id = 0;
            string command = null;
            string memory = null;
            string value = null;
            int priority = 0;
            if (CommandQueue.Count > 0)
            {
                CommandInfo info = CommandQueue.Dequeue();
                id = info.id;
                command = info.command;
                memory = info.memory;
                value = info.value;
                priority = info.priority;
            }
            // Read all status if ProcessInfoList is empty or timestamp is increased.
            else if (ProcessInfoList.Count == 0 || ProcessInfoList.First.Value.timestamp < lTimeStamp)
            {
                if (ProcessInfoList.Count > 0 && ProcessInfoList.Last.Value.timestamp <= lTimeStamp - 4)
                {
                    ProcessInfoList.RemoveLast();
                }
                ReadAllStatus();
                return;
            }

            // No command to execute.
            if (command == null || command == string.Empty)
            {
                return;
            }

            Preprocess(command);
            SendCommand(command, memory, value);

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
                if (command.StartsWith("Read"))
                {
                    ResponseMap.Add(id, response);
                }
            }
            else
            {
                ErrorCode = PLCErrorCode.DataError;
                Alarm();
            }
        }

        private void Preprocess(string command)
        {
            // TODO
        }

        private void SendCommand(string command, string memory, string value)
        {
            try
            {
#if COM_PORT
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();
#endif

                byte[] data = null;
                int type, address, length;
                string[] mems = memory.Split(MEMORY_DELIMITER);
                type = int.Parse(mems[0]);
                address = int.Parse(mems[1]);
                length = int.Parse(mems[2]);

                int dataLength = 6 + length * 2;   // length of [Data]
                int dataCount = (16 + dataLength + 1);   // length of [CommandHeader] + [Data] + [Check]
                byte[] dataCountBytes = BitConverter.GetBytes(dataCount);
                byte[] dataLengthBytes = BitConverter.GetBytes(dataLength);
                byte[] addressBytes = BitConverter.GetBytes(address);
                byte[] lengthBytes = BitConverter.GetBytes(length);
                if (command.StartsWith("Read"))
                {
                    data = new byte[6];
#if COM_PORT
                    Header[1] = 0x17;   // Data count(L)
                    Header[2] = 0x00;   // Data count(H)
#endif
                    CommandHeader[10] = 0x00;   // Command
                    CommandHeader[11] = 0x00;   // Mode
                    CommandHeader[14] = 0x06;   // Data bytes(L)
                    CommandHeader[15] = 0x00;   // Data bytes(H)
                }
                else if (command.StartsWith("Write"))
                {
                    data = new byte[dataLength];
#if COM_PORT
                    Header[1] = dataCountBytes[0];   // Data count(L)
                    Header[2] = dataCountBytes[1];   // Data count(H)
#endif
                    CommandHeader[10] = 0x01;   // Command
                    CommandHeader[11] = 0x00;   // Mode
                    CommandHeader[14] = dataLengthBytes[0];   // Data bytes(L)
                    CommandHeader[15] = dataLengthBytes[1];   // Data bytes(H)

                    string[] values = value.Split(VALUE_DELIMITER);
                    byte[] valuesBytes = new byte[values.Length * 2];
                    for (int i = 0; i < values.Length; i++)
                    {
                        Int16 intValue;
                        if (Int16.TryParse(values[i], out intValue))
                        {
                            byte[] intBytes = BitConverter.GetBytes(intValue);
                            valuesBytes[i * 2] = intBytes[0];
                            valuesBytes[i * 2 + 1] = intBytes[1];
                        }
                    }

                    for (int i = 0; i < valuesBytes.Length; i++)
                    {
                        data[6 + i] = valuesBytes[i];
                    }
                }
                else   // invalid command
                {
                    return;
                }

                data[0] = (byte)type;   // memory type
                data[1] = addressBytes[0];   // memory address(L)
                data[2] = addressBytes[1];   // memory address(M)
                data[3] = addressBytes[2];   // memory address(H)
                data[4] = lengthBytes[0];   // numbers of words(L)
                data[5] = lengthBytes[1];   // numbers of words(H)

#if COM_PORT
                byte[] packet = new byte[Header.Length + CommandHeader.Length + data.Length + 1];
                Buffer.BlockCopy(Header, 0, packet, 0, Header.Length);
                Buffer.BlockCopy(CommandHeader, 0, packet, Header.Length, CommandHeader.Length);
                Buffer.BlockCopy(data, 0, packet, Header.Length + CommandHeader.Length, data.Length);
                packet[packet.Length - 1] = Checksum(packet, 1, packet.Length - 2);
                ComPort.Write(packet, 0, packet.Length);
#endif

#if TCP_IP
                byte[] packet = new byte[Header.Length + CommandHeader.Length + data.Length];
                Buffer.BlockCopy(Header, 0, packet, 0, Header.Length);
                Buffer.BlockCopy(CommandHeader, 0, packet, Header.Length, CommandHeader.Length);
                Buffer.BlockCopy(data, 0, packet, Header.Length + CommandHeader.Length, data.Length);
                Socket.Send(packet, 0, packet.Length);
#endif
            }
            catch (Exception ex)
            {
                ErrorCode = PLCErrorCode.SendError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("MicrexSX -> SendCommand(): " + ex.ToString(), DeviceType.PLC);
            }
        }

        // Calculate checksum.
        private byte Checksum(byte[] asciiBytes, int offset, int count)
        {
            int checksum = 0;
            for (int i = offset; i < offset + count; i++)
            {
                checksum += asciiBytes[i];
            }

            return (byte)(0x00 - checksum);
        }

        private byte[] ReceiveResponse()
        {
            byte[] header = new byte[Header.Length];
            byte[] commandHeader = new byte[CommandHeader.Length];
            byte[] packet = null;
            int count = 0;
            int bytesRead = 0;

            try
            {
                // Read header.
                int value = 0;
                while (bytesRead < header.Length && count < MAX_TRY_TIMES)
                {
#if COM_PORT
                    value = ComPort.ReadByte();
#endif

#if TCP_IP
                    value = Socket.ReceiveByte();
#endif
                    if (value != -1)
                    {
                        header[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }
                if (count == MAX_TRY_TIMES)
                {
                    return null;
                }

                // Read command header.
                value = 0;
                bytesRead = 0;
                while (bytesRead < commandHeader.Length && count < MAX_TRY_TIMES)
                {
#if COM_PORT
                    value = ComPort.ReadByte();
#endif

#if TCP_IP
                    value = Socket.ReceiveByte();
#endif
                    if (value != -1)
                    {
                        commandHeader[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }
                if (count == MAX_TRY_TIMES)
                {
                    return null;
                }

                // Read remaining part.
#if COM_PORT
                int len = header.Length + header[2] * 256 + header[1];
#endif

#if TCP_IP
                int len = header.Length + commandHeader.Length + commandHeader[commandHeader.Length - 1] * 256 + commandHeader[commandHeader.Length - 2];
#endif
                packet = new byte[len];
                Buffer.BlockCopy(header, 0, packet, 0, header.Length);
                Buffer.BlockCopy(commandHeader, 0, packet, header.Length, commandHeader.Length);
                bytesRead = header.Length + commandHeader.Length;
                while (bytesRead < packet.Length && count < MAX_TRY_TIMES)
                {
#if COM_PORT
                    value = ComPort.ReadByte();
#endif

#if TCP_IP
                    value = Socket.ReceiveByte();
#endif
                    if (value != -1)
                    {
                        packet[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }

                return packet;
            }
            catch (Exception ex)
            {
                ErrorCode = PLCErrorCode.ReceiveError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("MicrexSX -> ReceiveResponse(): " + ex.ToString(), DeviceType.PLC);
            }

            return null;
        }

        private bool CheckData(byte[] data)
        {
#if COM_PORT
            // Check data length.
            if (data == null || data.Length < Header.Length || data.Length != (Header.Length + data[2] * 256 + data[1]))
            {
                ErrorMessage = "Data length error";
                return false;
            }

            // Check process status.
            if (data[Header.Length] != 0)
            {
                ErrorMessage = "Process status error";
                return false;
            }

            // Verify checksum.
            if (data[data.Length - 1] != Checksum(data, 1, data.Length - 2))
            {
                ErrorMessage = "Checksum error";
                return false;
            }
#endif

#if TCP_IP
            // Check data length.
            if (data == null || data.Length < Header.Length + CommandHeader.Length
                || data.Length != (Header.Length + CommandHeader.Length + data[Header.Length + CommandHeader.Length - 1] * 256 + data[Header.Length + CommandHeader.Length - 2]))
            {
                ErrorMessage = "Data length error";
                return false;
            }

            // Check process status.
            if (data[Header.Length] != 0)
            {
                ErrorMessage = "Process status error";
                return false;
            }
#endif

            return true;
        }

        /// <summary>
        /// Gets the response message associated with id.
        /// </summary>
        /// <param name="id">The command id returned by SetCommand().</param>
        /// <returns>The response message, <b>null</b> if an error has occurred.</returns>
        public override string GetResponse(long id)
        {
            if (!IsPLCOpen)
            {
                return null;
            }

            try
            {
                int count = 0;
                byte[] response = null;
                while (!ResponseMap.ContainsKey(id) && count < MAX_TRY_TIMES)
                {
                    Thread.Sleep(WAIT_INTERVAL);
                    count++;
                }
                if (ResponseMap.ContainsKey(id))
                {
#if COM_PORT
                    if (ResponseMap[id][13] == 0 && ResponseMap[id][14] == 0)   // read command
                    {
                        response = new byte[(ResponseMap[id][24] * 256 + ResponseMap[id][23]) * 2];
                        Buffer.BlockCopy(ResponseMap[id], 25, response, 0, response.Length);
                    }
                    else if (ResponseMap[id][13] == 1 && ResponseMap[id][14] == 0)   // write command
                    {
                        response = new byte[] { ResponseMap[id][3] };
                    }
#endif

#if TCP_IP
                if (ResponseMap[id][14] == 0 && ResponseMap[id][15] == 0)   // read command
                {
                    int len = (ResponseMap[id][25] * 256 + ResponseMap[id][24]) * 2;
                    response = new byte[len];
                    Buffer.BlockCopy(ResponseMap[id], 26, response, 0, response.Length);
                }
                else if (ResponseMap[id][14] == 1 && ResponseMap[id][15] == 0)   // write command
                {
                    response = new byte[] { ResponseMap[id][4] };
                }
#endif
                    ResponseMap.Remove(id);
                }
                else
                {
                    return null;
                }

                string value = string.Empty;
                if (response.Length == 2)   // read command
                {
                    value = BitConverter.ToString(response, 1, 1) + BitConverter.ToString(response, 0, 1);
                }
                else if (response.Length >= 2)   // read command
                {
                    for (int i = 0; i < response.Length; i += 2)
                    {
                        value += (BitConverter.ToString(response, i + 1, 1) + BitConverter.ToString(response, i, 1));
                        if (i != response.Length - 2)
                        {
                            value += ",";
                        }
                    }
                }
                else if (response.Length == 1)   // write command
                {
                    value = BitConverter.ToString(response);
                }

                return value;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetResponse(): " + ex.ToString(), DeviceType.PLC);
            }

            return string.Empty;
        }

        // Read process info.
        private void ReadAllStatus()
        {
            //SendCommand("ReadAll", READ_ALL_ADDRESS, null);
            if (AddressMap.TryGetValue("GET_ALL_STATUS", out GET_ALL_STATUS))
            {
                SendCommand("Read", GET_ALL_STATUS[0], null);
            }

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
#if COM_PORT
                byte[] status = new byte[(response[24] * 256 + response[23]) * 2];
                Buffer.BlockCopy(response, 25, status, 0, status.Length);
#endif

#if TCP_IP
                byte[] status = new byte[(response[25] * 256 + response[24]) * 2];
                Buffer.BlockCopy(response, 26, status, 0, status.Length);
#endif
                //UInt16 status1, status2, status3;
                //status1 = BitConverter.ToUInt16(status, 0);
                //status2 = BitConverter.ToUInt16(status, 16);
                //status3 = BitConverter.ToUInt16(status, 32);
                //for (int i = 0; i <= 15; i++)
                //{
                //    if (((UInt16)Math.Pow(2, i) & status1)!= 0)
                //    {
                //        PLCStatus[i] = true;
                //    }
                //    else
                //    {
                //        PLCStatus[i] = false;
                //    }
                //}

                //for (int i = 16; i <= 31; i++)
                //{
                //    if (((UInt16)Math.Pow(2, i) & status1) != 0)
                //    {
                //        PLCStatus[i] = true;
                //    }
                //    else
                //    {
                //        PLCStatus[i] = false;
                //    }
                //}

                //for (int i = 32; i <= 47; i++)
                //{
                //    if (((UInt16)Math.Pow(2, i) & status1) != 0)
                //    {
                //        PLCStatus[i] = true;
                //    }
                //    else
                //    {
                //        PLCStatus[i] = false;
                //    }
                //}

                ProcessInfo info;
                info.timestamp = lTimeStamp;
                info.chamberVacuum = ReadVacuum(status, 208); //200+(208/2)=304
                info.polycoldTemp = BitConverter.ToInt16(status, 40) / 10.0; //220
                info.rotateSpeed = BitConverter.ToInt16(status, 42); //221
                info.heaterTemp = BitConverter.ToInt16(status, 44); //222
                info.gasFlow = BitConverter.ToInt16(status, 50) / 10.0; //225
                info.pumpTime = ReadPumpTime(status, 56); //228 229
                info.crucible1Position = BitConverter.ToInt16(status, 60); //230
                info.crucible2Position = BitConverter.ToInt16(status, 62); //231
                info.crystalNo = BitConverter.ToInt16(status, 18);  //209
                //info.crystalOK = (BitConverter.ToUInt16(status, 18) == Math.Pow(2, (info.crystalNo - 1) * 2)) ? true : false;
                info.plcAlarm = BitConverter.ToInt16(status, 72); //236
                info.egun1EmiCurrent = BitConverter.ToInt16(status, 74); //237
                info.egun2EmiCurrent = BitConverter.ToInt16(status, 76); //238
                //info.biasVoltage = BitConverter.ToInt16(status, 18) / 10.0; 
                //info.biasCurrent = BitConverter.ToInt16(status, 20) / 10.0; 
                //info.biasPower = BitConverter.ToInt16(status, 22) / 10.0; 

                if (CheckProcessInfo(info))
                {
                    dChamberVacuum = info.chamberVacuum;
                    dPolycoldTemp = info.polycoldTemp;
                    dRotateSpeed = info.rotateSpeed;
                    dGasFlow = info.gasFlow;
                    iPumpTime = info.pumpTime;
                    iCrucible1Position = info.crucible1Position;
                    iCrucible2Position = info.crucible2Position;
                    iCrystalNo = info.crystalNo;
                    dHeaterTemp = info.heaterTemp;
                    dEGun1EmiCurrent = info.egun1EmiCurrent;
                    dEGun2EmiCurrent = info.egun2EmiCurrent;
                    iPLCAlarm = info.plcAlarm;
                    //dBiasVoltage = info.biasVoltage;
                    //dBiasCurrent = info.biasCurrent;
                    //dBiasPower = info.biasPower;

                    ProcessInfoList.AddFirst(info);
                }
                else
                {
                    ErrorCode = PLCErrorCode.DataError;
                    Alarm();
                }
            }
            else
            {
                ErrorCode = PLCErrorCode.DataError;
                Alarm();
            }
        }

        private double ReadVacuum(byte[] value, int offset)
        {
            uint vacuum = 0;
            //int index = 0;
            vacuum = BitConverter.ToUInt16(value, offset);
            //index = BitConverter.ToInt16(value, offset + 2);

            //return (vacuum / 10.0) * Math.Pow(10, index);
            return vacuum * Math.Pow(10, -7);
        }
        private int ReadPumpTime(byte[] value, int offset)
        {
            uint sec = 0;
            uint min = 0;

            try
            {
                sec = BitConverter.ToUInt16(value, offset);
                min = BitConverter.ToUInt16(value, offset + 2);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> ReadPumpTime(): " + ex.ToString(), DeviceType.PLC);
            }

            return (int)((min * 65536 + sec) / (60 * 1000));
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
                status = info.chamberVacuum + "," + info.polycoldTemp + "," + info.rotateSpeed + "," + info.heaterTemp
                    + "," + info.gasFlow + "," + info.pumpTime
                    + "," + info.crucible1Position + "," + info.crucible2Position + "," + info.crystalNo
                    + "," + info.egun1EmiCurrent + "," + info.egun2EmiCurrent;
            }

            return status;
        }

        public override double GetChamberVacuum()
        {
            //long id = SetCommand("Read", "2.216.2", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_CHAMBER_VACUUM", out GET_CHAMBER_VACUUM))
            {
                id = SetCommand("Read", GET_CHAMBER_VACUUM[0], null, PRIORITY_NORMAL);
            }

            uint vacuum;
            //int index;
            string value = GetResponse(id);

            if (value != null)
            {
                //string[] tokens = value.Split(VALUE_DELIMITER);
                //if (tokens.Length == 2)
                //{
                //    vacuum = Convert.ToUInt16(tokens[0], 16);
                //    index = Convert.ToInt16(tokens[1], 16);
                //    return (vacuum / 10.0) * Math.Pow(10, index);
                //}
                try
                {
                    vacuum = Convert.ToUInt16(value, 16);
                    return vacuum * Math.Pow(10, -7);
                }
                catch (Exception ex)
                {
                    VCUtils.Log("MicrexSX -> GetChamberVacuum(): " + ex.ToString(), DeviceType.PLC);
                }
            }

            return 0;
        }

        public override double GetPolycoldTemp()
        {
            //long id = SetCommand("Read", "2.220.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_POLYCOLD_TEMP", out GET_POLYCOLD_TEMP))
            {
                id = SetCommand("Read", GET_POLYCOLD_TEMP[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id)) / 10.0;
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetPolycoldTemp(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetHeaterTemp()
        {
            //long id = SetCommand("Read", "2.222.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_HEATER_TEMP", out GET_HEATER_TEMP))
            {
                id = SetCommand("Read", GET_HEATER_TEMP[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id)) / 10.0;
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetHeaterTemp(): " + ex.ToString(), DeviceType.PLC);
            }
            dHeaterTemp = value;

            return value;
        }

        public override double GetRotateSpeed()
        {
            //long id = SetCommand("Read", "2.221.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_ROTATE_SPEED", out GET_ROTATE_SPEED))
            {
                id = SetCommand("Read", GET_ROTATE_SPEED[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id));
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetRotateSpeed(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetChamberGasFlow()
        {
            //long id = SetCommand("Read", "2.225.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_GAS_FLOW", out GET_GAS_FLOW))
            {
                id = SetCommand("Read", GET_GAS_FLOW[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id)) / 10.0;
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetChamberGasFlow(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetO2Flow()
        {
            long id = SetCommand("Read", "2.226.1", null, PRIORITY_NORMAL);
            //return int.Parse(GetResponse(id)) / 10.0;
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetO2Flow(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetArFlow()
        {
            long id = SetCommand("Read", "2.227.1", null, PRIORITY_NORMAL);
            //return int.Parse(GetResponse(id)) / 10.0;
            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetArFlow(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetEGunEmiCurrent(int gun)
        {
            if (gun == EGun1Shutter)
            {
                return GetGun1EmiCurrent();
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                return GetGun2EmiCurrent();
            }
            else
            {
                return 0;
            }
        }

        public override double GetGun1EmiCurrent()
        {
            //long id = SetCommand("Read", "2.237.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_GUN1_EMISSION", out GET_GUN1_EMISSION))
            {
                id = SetCommand("Read", GET_GUN1_EMISSION[0], null, PRIORITY_NORMAL);
            }

            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetGun1EmiCurrent(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override double GetGun2EmiCurrent()
        {
            //long id = SetCommand("Read", "2.238.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_GUN2_EMISSION", out GET_GUN2_EMISSION))
            {
                id = SetCommand("Read", GET_GUN2_EMISSION[0], null, PRIORITY_NORMAL);
            }

            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetGun2EmiCurrent(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }
        public override double GetBiasVoltage()
        {
            //long id = SetCommand("Read", "1.259.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_BIAS_V", out GET_BIAS_V))
            {
                id = SetCommand("Read", GET_BIAS_V[0], null, PRIORITY_NORMAL);
            }

            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetBiasVoltage(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }
        public override double GetBiasCurrent()
        {
            //long id = SetCommand("Read", "1.260.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_BIAS_I", out GET_BIAS_I))
            {
                id = SetCommand("Read", GET_BIAS_I[0], null, PRIORITY_NORMAL);
            }

            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0; ;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetBiasCurrent(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }
        public override double GetBiasPower()
        {
            //long id = SetCommand("Read", "1.261.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_BIAS_P", out GET_BIAS_P))
            {
                id = SetCommand("Read", GET_BIAS_P[0], null, PRIORITY_NORMAL);
            }

            double value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16) / 10.0; ;
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetBiasPower(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override int GetPumpTime()
        {
            //long id = SetCommand("Read", "2.228.2", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_PUMP_TIME", out GET_PUMP_TIME))
            {
                id = SetCommand("Read", GET_PUMP_TIME[0], null, PRIORITY_NORMAL);
            }

            uint sec, min;
            string value = GetResponse(id);

            if (value != null)
            {
                string[] tokens = value.Split(VALUE_DELIMITER);
                if (tokens.Length == 2)
                {
                    try
                    {
                        sec = Convert.ToUInt16(tokens[0], 16);
                        min = Convert.ToUInt16(tokens[1], 16);
                        iPumpTime = (int)((min * 65536 + sec) / (60 * 1000));
                        return iPumpTime;
                    }
                    catch (Exception ex)
                    {
                        VCUtils.Log("MicrexSX -> GetPumpTime(): " + ex.ToString(), DeviceType.PLC);
                    }
                }
            }

            return 0;
        }

        public override int GetCruciblePosition(int gun)
        {
            if (gun == EGun1Shutter)
            {
                return GetCrucible1Position();
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                return GetCrucible2Position();
            }
            else
            {
                return 0;
            }
        }

        public override int GetCrucible1Position()
        {
            //long id = SetCommand("Read", "2.230.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_GUN1_CRUCIBLE", out GET_GUN1_CRUCIBLE))
            {
                id = SetCommand("Read", GET_GUN1_CRUCIBLE[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id));
            int value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetCrucible1Position(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override int GetCrucible2Position()
        {
            //long id = SetCommand("Read", "2.231.1", null, PRIORITY_NORMAL);
            long id = -1;
            if (AddressMap.TryGetValue("GET_GUN2_CRUCIBLE", out GET_GUN2_CRUCIBLE))
            {
                id = SetCommand("Read", GET_GUN2_CRUCIBLE[0], null, PRIORITY_NORMAL);
            }
            //return int.Parse(GetResponse(id));
            int value = 0;
            try
            {
                value = Convert.ToInt16(GetResponse(id), 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexSX -> GetCrucible2Position(): " + ex.ToString(), DeviceType.PLC);
            }

            return value;
        }

        public override void SetChamberGasFlow(double flow)
        {
            //SetCommand("Write", "2.300.1", ((int)flow * 10).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GAS_FLOW", out SET_GAS_FLOW))
            {
                SetCommand("Write", SET_GAS_FLOW[0], ((int)flow * 10).ToString(), PRIORITY_HIGH);
            }
        }

        public void SetO2Flow(double flow)
        {
            SetCommand("Write", "2.301.1", ((int)flow).ToString(), PRIORITY_HIGH);
        }

        public void SetArFlow(double flow)
        {
            SetCommand("Write", "2.302.1", ((int)flow).ToString(), PRIORITY_HIGH);
        }

        public override void SetEGunPower(int gun, double power)
        {
            if (gun == 0 || gun == EGun2Shutter)
            {
                SetGun2Power(power);
            }
            else if (gun == EGun1Shutter)
            {
                SetGun1Power(power);
            }
            else if (gun == BoatShutter)
            {
                SetBoatPower(power);
            }
        }

        public override void SetBoatPower(double power)
        {
            power *= 1638.4;
            //SetCommand("Write", "4.404.1", ((int)power).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_BOAT_POWER", out SET_BOAT_POWER))
            {
                SetCommand("Write", SET_BOAT_POWER[0], ((int)power).ToString(), PRIORITY_HIGH);
            }
        }
        public override void SetBiasVoltage(double voltage)
        {
            if (AddressMap.TryGetValue("SET_BIAS_V", out SET_BIAS_V))
            {
                SetCommand("Write", SET_BIAS_V[0], ((int)voltage* 10.0).ToString(), PRIORITY_HIGH);
            }
        }
		//public override void SetBiasCurrent(double current)
		//{
		//    if (AddressMap.TryGetValue("SET_BIAS_I", out SET_BIAS_I))
		//    {
		//        SetCommand("Write", SET_BIAS_I[0], ((int)current).ToString(), PRIORITY_HIGH);
		//    }
		//}
		//public override void SetBiasPower(double power)
		//{
		//    if (AddressMap.TryGetValue("SET_BIAS_P", out SET_BIAS_P))
		//    {
		//        SetCommand("Write", SET_BIAS_P[0], ((int)power).ToString(), PRIORITY_HIGH);
		//    }
		//}
		public void SetGun1XP(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value + Gun1XPOffset;
			if (float.IsNaN(lastGun1XP) || Math.Abs(lastGun1XP - targetValue) > 0.001f)
             {
                if (AddressMap.TryGetValue("SET_GUN1_XP", out SET_GUN1_XP))
                {   
                    SetCommand("Write", SET_GUN1_XP[0], targetValue.ToString(), PRIORITY_HIGH);
                    lastGun1XP = value;
                }
             }
		}

		public void SetGun1YP(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value + Gun1YPOffset;
			if (float.IsNaN(lastGun1YP) || Math.Abs(lastGun1YP - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN1_YP", out SET_GUN1_YP))
				{
					SetCommand("Write", SET_GUN1_YP[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun1YP = targetValue;
				}
			}

		}
		public void SetGun1XS(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value * Gun1XSRatio;
			if (float.IsNaN(lastGun1XS) || Math.Abs(lastGun1XS - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN1_XS", out SET_GUN1_XS))
				{
					SetCommand("Write", SET_GUN1_XS[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun1XS = targetValue;
				}
			}
		}
        //
		public void SetGun1YS(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value * Gun1YSRatio;
			if (float.IsNaN(lastGun1YS) || Math.Abs(lastGun1YS - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN1_YS", out SET_GUN1_YS))
				{
					SetCommand("Write", SET_GUN1_YS[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun1YS = targetValue;
				}
			}
		}

		public void SetGun2XP(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value + Gun2XPOffset;
			if (float.IsNaN(lastGun2XP) || Math.Abs(lastGun2XP - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN2_XP", out SET_GUN2_XP))
				{
					SetCommand("Write", SET_GUN2_XP[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun2XP = targetValue;
				}
			}

		}

		public void SetGun2YP(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value + Gun2YPOffset;
			if (float.IsNaN(lastGun2YP) || Math.Abs(lastGun2YP - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN2_YP", out SET_GUN2_YP))
				{
					SetCommand("Write", SET_GUN2_YP[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun2YP = targetValue;
				}
			}

		}

		public void SetGun2XS(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value * Gun2XSRatio;
			if (float.IsNaN(lastGun2XS) || Math.Abs(lastGun2XS - targetValue) > 0.001f)
			{
				if (AddressMap.TryGetValue("SET_GUN2_XS", out SET_GUN2_XS))
				{
					SetCommand("Write", SET_GUN2_XS[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun2XS = targetValue;
				}
			}

		}
		public void SetGun2YS(float value)
		{
			// 20251002 added by Brian: 只在數值改變時才寫入硬體，避免重複 I/O 造成停頓
			float targetValue = value * Gun2YSRatio;

			{
				if (AddressMap.TryGetValue("SET_GUN2_YS", out SET_GUN2_YS))
				{
					SetCommand("Write", SET_GUN2_YS[0], targetValue.ToString(), PRIORITY_HIGH);
					lastGun2YS = targetValue;
				}
			}

		}
		public override void SetEGunSweep(int gun, int sweep)
        {
            if (gun == EGun1Shutter)
            {
                SetGun1Sweep(sweep);
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                SetGun2Sweep(sweep);
            }
        }

        public override void SetGun1Sweep(int sweep)
        {
            //SetCommand("Write", "4.401.1", ((int)sweep).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN1_SWEEP", out SET_GUN1_SWEEP))
            {
                SetCommand("Write", SET_GUN1_SWEEP[0], sweep.ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetGun2Sweep(int sweep)
        {
            //SetCommand("Write", "4.401.1", ((int)sweep).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN2_SWEEP", out SET_GUN2_SWEEP))
            {
                SetCommand("Write", SET_GUN2_SWEEP[0], sweep.ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetGun1Power(double power)
        {
            power *= 800.0;
            //SetCommand("Write", "4.370.1", ((int)-power).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN1_POWER", out SET_GUN1_POWER))
            {
                SetCommand("Write", SET_GUN1_POWER[0], ((int)-power).ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetGun2Power(double power)
        {
            power *= 800.0;
            //SetCommand("Write", "4.370.1", ((int)-power).ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN2_POWER", out SET_GUN2_POWER))
            {
                SetCommand("Write", SET_GUN2_POWER[0], ((int)-power).ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetCruciblePosition(int gun, int position)
        {
            if (gun == EGun1Shutter)
            {
                SetCrucible1Position(position);
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                SetCrucible2Position(position);
            }
        }

        public override void SetCrucible1Position(int position)
        {
            //SetCommand("Write", "4.101.1", position.ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN1_CRUCIBLE", out SET_GUN1_CRUCIBLE))
            {
                SetCommand("Write", SET_GUN1_CRUCIBLE[0], position.ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetCrucible2Position(int position)
        {
            //SetCommand("Write", "4.102.1", position.ToString(), PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SET_GUN2_CRUCIBLE", out SET_GUN2_CRUCIBLE))
            {
                SetCommand("Write", SET_GUN2_CRUCIBLE[0], position.ToString(), PRIORITY_HIGH);
            }
        }

        public override void SetPlcAlarm(int code)
        {
            if (AddressMap.TryGetValue("SET_PLC_ALARM", out SET_PLC_ALARM))
            {
                SetCommand("Write", SET_PLC_ALARM[0], code.ToString(), PRIORITY_HIGH);
            }
        }
        public override void SetConnChecktime(int sec)
        {
            if (AddressMap.TryGetValue("SET_CONN_CHECKTIME", out SET_CONN_CHECKTIME))
            {
                SetCommand("Write", SET_CONN_CHECKTIME[0], sec.ToString(), PRIORITY_HIGH);
            }
        }
        public override void EGunPowerOn()
        {
            //SetCommand("Write", "2.400.1", "1", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("EGUN_POWER_ON", out EGUN_POWER_ON))
            {
                SetCommand("Write", EGUN_POWER_ON[0], EGUN_POWER_ON[1], PRIORITY_HIGH);
            }
        }

        public override void EGunPowerOff()
        {
            //SetCommand("Write", "2.400.1", "2", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("EGUN_POWER_OFF", out EGUN_POWER_OFF))
            {
                SetCommand("Write", EGUN_POWER_OFF[0], EGUN_POWER_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void EGunACCOn(int gun)
        {
            if (gun == BoatShutter && EGun1Shutter == 0) // 當gun等於BoatShutter = 1 且EGun1Shutter = 0時，開啟ACC by Brian 20250612
            {
                Gun2ACCOn();
            }
            else if (gun == EGun1Shutter)
            {
                Gun1ACCOn();
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                Gun2ACCOn();
            }
           
        }

        public override void EGunFILOn(int gun)
        {
            if (gun == BoatShutter && EGun1Shutter == 0) // 當gun等於BoatShutter = 1 且EGun1Shutter = 0時，開啟Gun2FILOn by Brian 20250612
            {
                Gun2FILOn();
            }
            else if (gun == EGun1Shutter)
            {
                Gun1FILOn();
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                Gun2FILOn();
            }

        }

        public override void EGunOff(int gun)
        {
            if (gun == BoatShutter && EGun2Shutter == 2) // 當gun等於BoatShutter = 1 且EGun1Shutter =0時，關閉Gun2 by Brian 20250612
            {
                Gun2Off();
            }
            else if (gun == EGun1Shutter)
            {
                Gun1Off();
            }
            else if (gun == EGun2Shutter || gun == 0)
            {
                Gun2Off();
            }
  
        }

        public override void Gun1ACCOn()
        {
            //SetCommand("Write", "2.400.1", "3", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN1_ACC_ON", out GUN1_ACC_ON))
            {
                SetCommand("Write", GUN1_ACC_ON[0], GUN1_ACC_ON[1], PRIORITY_HIGH);
            }
        }

        public override void Gun1FILOn()
        {
            //SetCommand("Write", "2.400.1", "4", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN1_FIL_ON", out GUN1_FIL_ON))
            {
                SetCommand("Write", GUN1_FIL_ON[0], GUN1_FIL_ON[1], PRIORITY_HIGH);
            }
        }

        public override void Gun1Off()
        {
            //SetCommand("Write", "2.400.1", "5", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN1_OFF", out GUN1_OFF))
            {
                SetCommand("Write", GUN1_OFF[0], GUN1_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void Gun2ACCOn()
        {
            //SetCommand("Write", "2.400.1", "6", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN2_ACC_ON", out GUN2_ACC_ON))
            {
                SetCommand("Write", GUN2_ACC_ON[0], GUN2_ACC_ON[1], PRIORITY_HIGH);
            }
        }

        public override void Gun2FILOn()
        {
            //SetCommand("Write", "2.400.1", "7", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN2_FIL_ON", out GUN2_FIL_ON))
            {
                SetCommand("Write", GUN2_FIL_ON[0], GUN2_FIL_ON[1], PRIORITY_HIGH);
            }
        }

        public override void Gun2Off()
        {
            //SetCommand("Write", "2.400.1", "8", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("GUN2_OFF", out GUN1_OFF))
            {
                SetCommand("Write", GUN1_OFF[0], GUN1_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS1On()
        {
            //SetCommand("Write", "2.400.1", "25", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S1_ON", out BOAT_S1_ON))
            {
                SetCommand("Write", BOAT_S1_ON[0], BOAT_S1_ON[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS1Off()
        {
            //SetCommand("Write", "2.400.1", "26", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S1_OFF", out BOAT_S1_OFF))
            {
                SetCommand("Write", BOAT_S1_OFF[0], BOAT_S1_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS2On()
        {
            //SetCommand("Write", "2.400.1", "27", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S2_ON", out BOAT_S2_ON))
            {
                SetCommand("Write", BOAT_S2_ON[0], BOAT_S2_ON[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS2Off()
        {
            //SetCommand("Write", "2.400.1", "28", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S2_OFF", out BOAT_S2_OFF))
            {
                SetCommand("Write", BOAT_S2_OFF[0], BOAT_S2_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS3On()
        {
            //SetCommand("Write", "2.400.1", "35", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S3_ON", out BOAT_S3_ON))
            {
                SetCommand("Write", BOAT_S3_ON[0], BOAT_S3_ON[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS3Off()
        {
            //SetCommand("Write", "2.400.1", "36", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S3_OFF", out BOAT_S3_OFF))
            {
                SetCommand("Write", BOAT_S3_OFF[0], BOAT_S3_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS4On()
        {
            //SetCommand("Write", "2.400.1", "42", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S4_ON", out BOAT_S4_ON))
            {
                SetCommand("Write", BOAT_S4_ON[0], BOAT_S4_ON[1], PRIORITY_HIGH);
            }
        }

        public override void BoatS4Off()
        {
            //SetCommand("Write", "2.400.1", "43", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("BOAT_S4_OFF", out BOAT_S4_OFF))
            {
                SetCommand("Write", BOAT_S4_OFF[0], BOAT_S4_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void ShutterOpen(int shutter)
        {
            if (shutter == 1)
            {
                Shutter1On();
            }
            else if (shutter == 2)
            {
                Shutter2On();
            }
            else if (shutter == 3)
            {
                Shutter3On();
            }
            else if (shutter == 4)
            {
                Shutter4On();
            }
            else if (shutter == 0)
            {
                switch (EGun2Shutter)
                {
                    case 1:
                        Shutter1On();
                        break;
                    case 2:
                        Shutter2On();
                        break;
                    case 3:
                        Shutter3On();
                        break;
                    case 4:
                        Shutter4On();
                        break;
                }
            }
        }

        public override void ShutterClose(int shutter)
        {
            if (shutter == 1)
            {
                Shutter1Off();
            }
            else if (shutter == 2)
            {
                Shutter2Off();
            }
            else if (shutter == 3)
            {
                Shutter3Off();
            }
            else if (shutter == 4)
            {
                Shutter4Off();
            }
            else if (shutter == 0)
            {
                switch (EGun2Shutter)
                {
                    case 1:
                        Shutter1Off();
                        break;
                    case 2:
                        Shutter2Off();
                        break;
                    case 3:
                        Shutter3Off();
                        break;
                    case 4:
                        Shutter4Off();
                        break;
                }
            }
        }

        public override void Shutter1On()
        {
            //SetCommand("Write", "2.400.1", "29", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER1_OPEN", out SHUTTER1_OPEN))
            {
                SetCommand("Write", SHUTTER1_OPEN[0], SHUTTER1_OPEN[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter1Off()
        {
            //SetCommand("Write", "2.400.1", "30", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER1_CLOSE", out SHUTTER1_CLOSE))
            {
                SetCommand("Write", SHUTTER1_CLOSE[0], SHUTTER1_CLOSE[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter2On()
        {
            //SetCommand("Write", "2.400.1", "11", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER2_OPEN", out SHUTTER2_OPEN))
            {
                SetCommand("Write", SHUTTER2_OPEN[0], SHUTTER2_OPEN[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter2Off()
        {
            //SetCommand("Write", "2.400.1", "12", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER2_CLOSE", out SHUTTER2_CLOSE))
            {
                SetCommand("Write", SHUTTER2_CLOSE[0], SHUTTER2_CLOSE[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter3On()
        {
            //SetCommand("Write", "2.400.1", "19", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER3_OPEN", out SHUTTER3_OPEN))
            {
                SetCommand("Write", SHUTTER3_OPEN[0], SHUTTER3_OPEN[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter3Off()
        {
            //SetCommand("Write", "2.400.1", "20", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER3_CLOSE", out SHUTTER3_CLOSE))
            {
                SetCommand("Write", SHUTTER3_CLOSE[0], SHUTTER3_CLOSE[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter4On()
        {
            //SetCommand("Write", "2.400.1", "29", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER4_OPEN", out SHUTTER4_OPEN))
            {
                SetCommand("Write", SHUTTER4_OPEN[0], SHUTTER4_OPEN[1], PRIORITY_HIGH);
            }
        }

        public override void Shutter4Off()
        {
            //SetCommand("Write", "2.400.1", "30", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("SHUTTER4_CLOSE", out SHUTTER4_CLOSE))
            {
                SetCommand("Write", SHUTTER4_CLOSE[0], SHUTTER4_CLOSE[1], PRIORITY_HIGH);
            }
        }

        public override void ChamberGasOn(int channel)
        {
            //SetCommand("Write", "2.400.1", "13", PRIORITY_HIGH);
            if (channel == 0 || channel == 1)
            {
                if (AddressMap.TryGetValue("GAS_ON", out GAS_ON))
                {
                    SetCommand("Write", GAS_ON[0], GAS_ON[1], PRIORITY_HIGH);
                }
            }
            else if (channel == 2)
            {
                SetCommand("Write", "2.400.1", "46", PRIORITY_HIGH);
            }
        }

        public override void ChamberGasOff(int channel)
        {
            //SetCommand("Write", "2.400.1", "14", PRIORITY_HIGH);
            if (channel == 0 || channel == 1)
            {
                if (AddressMap.TryGetValue("GAS_OFF", out GAS_OFF))
                {
                    SetCommand("Write", GAS_OFF[0], GAS_OFF[1], PRIORITY_HIGH);
                }
            }
            else if (channel == 2)
            {
                SetCommand("Write", "2.400.1", "47", PRIORITY_HIGH);
            }
        }

        public override void IonSrcGasOn()
        {
            //SetCommand("Write", "2.400.1", "31", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("AR_ON", out AR_ON))
            {
                SetCommand("Write", AR_ON[0], AR_ON[1], PRIORITY_HIGH);
            }
        }

        public override void IonSrcGasOff()
        {
            //SetCommand("Write", "2.400.1", "32", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("AR_OFF", out AR_OFF))
            {
                SetCommand("Write", AR_OFF[0], AR_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void Masker1On()
        {
            //SetCommand("Write", "2.400.1", "15", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("MASKER1_ON", out MASKER1_ON))
            {
                SetCommand("Write", MASKER1_ON[0], MASKER1_ON[1], PRIORITY_HIGH);
            }
        }

        public override void Masker1Off()
        {
            //SetCommand("Write", "2.400.1", "16", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("MASKER1_OFF", out MASKER1_OFF))
            {
                SetCommand("Write", MASKER1_OFF[0], MASKER1_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void Masker2On()
        {
            //SetCommand("Write", "2.400.1", "17", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("MASKER2_ON", out MASKER2_ON))
            {
                SetCommand("Write", MASKER2_ON[0], MASKER2_ON[1], PRIORITY_HIGH);
            }
        }
        public override void BiasOn()
        {
            if (AddressMap.TryGetValue("BIAS_ON", out BIAS_ON))
            {
                SetCommand("Write", BIAS_ON[0], BIAS_ON[1], PRIORITY_HIGH);
            }
        }
        public override void BiasOff()
        {
            if (AddressMap.TryGetValue("BIAS_OFF", out BIAS_OFF))
            {
                SetCommand("Write", BIAS_OFF[0], BIAS_OFF[1], PRIORITY_HIGH);
            }
        }
        public override void Masker2Off()
        {
            //SetCommand("Write", "2.400.1", "18", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("MASKER2_OFF", out MASKER2_OFF))
            {
                SetCommand("Write", MASKER2_OFF[0], MASKER2_OFF[1], PRIORITY_HIGH);
            }
        }

        public void CrystalSwitch()
        {
            //SetCommand("Write", "2.400.1", "33", PRIORITY_HIGH);
            if (AddressMap.TryGetValue("CRYSTAL_SWITCH", out CRYSTAL_SWITCH))
            {
                SetCommand("Write", CRYSTAL_SWITCH[0], CRYSTAL_SWITCH[1], PRIORITY_HIGH);
            }
        }

        public void SetIonSrcFilLifeOn()
        {
            if (AddressMap.TryGetValue("IONSRC_FIL_LIFE_ON", out IONSRC_FIL_LIFE_ON))
            {
                SetCommand("Write", IONSRC_FIL_LIFE_ON[0], IONSRC_FIL_LIFE_ON[1], PRIORITY_HIGH);
            }
        }

        public void SetIonSrcFilLifeOff()
        {
            if (AddressMap.TryGetValue("IONSRC_FIL_LIFE_OFF", out IONSRC_FIL_LIFE_OFF))
            {
                SetCommand("Write", IONSRC_FIL_LIFE_OFF[0], IONSRC_FIL_LIFE_OFF[1], PRIORITY_HIGH);
            }
        }
        public override void ProcOn()
        {
            if(AddressMap.TryGetValue("PROC_ON", out PROC_ON))
            {
                SetCommand("Write", PROC_ON[0], PROC_ON[1], PRIORITY_HIGH);
            }
        }

        public override void ProcOff()
        {
            if (AddressMap.TryGetValue("PROC_OFF", out PROC_OFF))
            {
                SetCommand("Write", PROC_OFF[0], PROC_OFF[1], PRIORITY_HIGH);
            }
        }
        public override void ConnSignalOn()
        {
            if (AddressMap.TryGetValue("CONN_SIGNAL_ON", out CONN_SIGNAL_ON))
            {
                SetCommand("Write", CONN_SIGNAL_ON[0], CONN_SIGNAL_ON[1], PRIORITY_HIGH);
            }
        }
        public override void ConnSignalOff()
        {
            if (AddressMap.TryGetValue("CONN_SIGNAL_OFF", out CONN_SIGNAL_OFF))
            {
                SetCommand("Write", CONN_SIGNAL_OFF[0], CONN_SIGNAL_OFF[1], PRIORITY_HIGH);
            }
        }

        public override void UpdatePLCParameters(double[] parameters)
        {
            //
        }

        /// <summary>
        /// Gets the error code.
        /// </summary>
        /// <returns>The error code.</returns>
        public override PLCErrorCode GetErrorCode()
        {
            return ErrorCode;
        }

        /// <summary>
        /// Gets the error message.
        /// </summary>
        /// <returns>The error message.</returns>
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
