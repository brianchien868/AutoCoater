#define MARKII
//#define MARKIII

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using System.IO.Ports;
using System.Threading;

using CoaterLib;

namespace IonSrcLib
{


    // Command format:
    // [Cmd][4-ch Checksum][CR]

    // Response format:
    // ACK:A[Response String],[8-ch Timestamp],[4-ch Checksum][CR][LF]
    // NAK:N[1-ch NAK Code],[8-ch Timestamp],[4-ch Checksum][CR][LF]
    
    // NAK Codes:
    // ------------------
    // Code | Description
    // ------------------
    //    0 | Invalid checksum
    //    1 | Invalid command
    //    2 | Parameter too high
    //    3 | Parameter too low
    //    4 | Cannot execute command (Typically wrong mode)
    //    5 | Receive buffer overflow
    //    6 | Receive framing error
    //    7 | Receive overrun error
    //    8 | Receive parity error
    //    9 | Not enough characters to be a valid command
    //    : | Non-hexadecimal character in checksum field
    //    ; | Function code number out of range
    //    < | Event type number out of range
    //    = | Too many characters to be a valid command (18 characters maximum)
    //    > | Invalid character in the event type/function code field
    //    ? | Command is not valid for this controller configuration

    /// <summary>
    /// Represents a MarkII device.
    /// </summary>
    public class MarkII : IonSrcContext, IMarkII
    {
#if MARKII
        // RA response: (Mark II)
        // Aa,bc,defghi,jklmno,ppppp,qqqqq,rrrrr,sssss,ttttt,uuuuu,vvvvv,wwwww,[Timestamp],[Checksum][CR][LF]
        //  1 3  6      13     20    26    32    38    44    50    56    62    68          77        81  82
        private static readonly int RA_RESPONSE_LENGTH = 81;   // excluding [CR][LF]
        private static readonly int RA_BEAM_ONOFF_INDEX = 6;   // 3 = ON
        private static readonly int RA_MASTER_CHANNEL_INDEX = 18;
        private static readonly int RA_ANODE_VOLTAGE_INDEX = 20;
        private static readonly int RA_ANODE_CURRENT_INDEX = 26;
        private static readonly int RA_GAS1_FLOW_INDEX = 32;
        private static readonly int RA_GAS2_FLOW_INDEX = 38;
        private static readonly int RA_CATHODE_CURRENT_INDEX = 50;
        private static readonly int RA_EMISSION_CURRENT_INDEX = 56;
        private static readonly int RA_NEUTRALIZER_CURRENT_INDEX = 62;

        // RT response: (Mark II)
        // Aaaaaa,bbbbb,ccccc,ddddd,eeeee,fffff,ggggg,hhhhh,iiiii,jjjjj,kkkkk,lllll,mmmmm,nnnnn,ooooo,ppppp,qqqqq,[Timestamp],[Checksum][CR][LF]
        //  1     7     13    19    25    31    37    43    49    55    61    67    73    79    85    91    97    103         112       116 117
        private static readonly int RT_RESPONSE_LENGTH = 116;
        private static readonly int RT_ANODE_VOLTAGE_INDEX = 1;
        private static readonly int RT_ANODE_CURRENT_INDEX = 7;
        private static readonly int RT_GAS1_START_FLOW_INDEX = 19;
        private static readonly int RT_GAS1_FLOW_LIMIT_INDEX = 25;
        private static readonly int RT_GAS1_RUN_RATIO_INDEX = 31;
        private static readonly int RT_GAS2_START_FLOW_INDEX = 43;
        private static readonly int RT_GAS2_FLOW_LIMIT_INDEX = 49;
        private static readonly int RT_GAS2_RUN_RATIO_INDEX = 55;
        private static readonly int RT_CATHODE_CURRENT_LIMIT_INDEX = 91;
        private static readonly int RT_NEUTRALIZER_CURRENT_INDEX = 97;
#endif

#if MARKIII
        // RA response: (Mark III)
        // Aa,bc,defghijk,lmnprs,ttttt,uuuuu,vvvvv,wwwww,xxxxx,yyyyy,zzzzz,11111,22222,33333,44444,[Timestamp],[Checksum][CR][LF]
        //  1 3  6        15     22    28    34    40    46    52    58    64    70    76    82    88          97        101 102
        private static readonly int RA_RESPONSE_LENGTH = 101;
        private static readonly int RA_BEAM_ONOFF_INDEX = 6;   // 3 = ON
        private static readonly int RA_MASTER_CHANNEL_INDEX = 20;
        private static readonly int RA_ANODE_VOLTAGE_INDEX = 22;
        private static readonly int RA_ANODE_CURRENT_INDEX = 28;
        private static readonly int RA_GAS1_FLOW_INDEX = 34;
        private static readonly int RA_GAS2_FLOW_INDEX = 40;
        private static readonly int RA_CATHODE_CURRENT_INDEX = 50;
        private static readonly int RA_EMISSION_CURRENT_INDEX = 58;
        private static readonly int RA_NEUTRALIZER_CURRENT_INDEX = 64;

        // RT response: (Mark III)
        // Aaaaaa,bbbbb,ccccc,ddddd,eeeee,fffff,ggggg,hhhhh,iiiii,jjjjj,kkkkk,lllll,mmmmm,nnnnn,ooooo,ppppp,qqqqq,rrrrr,sssss,ttttt,uuuuu,[Timestamp],[Checksum][CR][LF]
        //  1     7     13    19    25    31    37    43    49    55    61    67    73    79    85    91    97    103   109   115   121   127         136       141 142
        private static readonly int RT_RESPONSE_LENGTH = 141;
        private static readonly int RT_ANODE_VOLTAGE_INDEX = 1;
        private static readonly int RT_ANODE_CURRENT_INDEX = 7;
        private static readonly int RT_GAS1_START_FLOW_INDEX = 19;
        private static readonly int RT_GAS1_FLOW_LIMIT_INDEX = 25;
        private static readonly int RT_GAS1_RUN_RATIO_INDEX = 31;
        private static readonly int RT_GAS2_START_FLOW_INDEX = 43;
        private static readonly int RT_GAS2_FLOW_LIMIT_INDEX = 49;
        private static readonly int RT_GAS2_RUN_RATIO_INDEX = 55;
        private static readonly int RT_CATHODE_CURRENT_LIMIT_INDEX = 91;
        private static readonly int RT_NEUTRALIZER_CURRENT_INDEX = 97;
#endif

        // Command string.
        public static readonly string READ_ACTUAL_STATE = "RA";
        public static readonly string READ_TARGET_STATE = "RT";
        public static readonly string READ_MODEL = "RM";
        public static readonly string SET_CONTROL_MODE = "M";   // 0=Manual, 1=Auto
        public static readonly string SET_BEAM = "B";
        public static readonly string SET_ANODE_VOLTAGE = "AV";
        public static readonly string SET_ANODE_CURRENT = "AI";
        public static readonly string SET_CATHODE_CURRENT_LIMIT = "CL";
        public static readonly string SET_EMISSION_CURRENT = "EI";
        public static readonly string SET_NEUTRALIZER_CURRENT = "NI";
        public static readonly string SET_GAS1_ACTIVE = "G1A";
        public static readonly string SET_GAS1_MASTER = "G1M";
        public static readonly string SET_GAS1_PROPORTION = "G1P";
        public static readonly string SET_GAS1_START_FLOW = "G1S";
        public static readonly string SET_GAS2_ACTIVE = "G2A";
        public static readonly string SET_GAS2_MASTER = "G2M";
        public static readonly string SET_GAS2_PROPORTION = "G2P";
        public static readonly string SET_GAS2_START_FLOW = "G2S";
        public static readonly byte[] CR = { 0x0D };
        public static readonly byte[] LF = { 0x0A };
        //private static readonly byte[] CR = { 0x0D };
        //private static readonly byte[] LF = { 0x0A };

        private const int PRIORITY_HIGH = 1;
        private const int PRIORITY_NORMAL = 2;
        private const int PRIORITY_LOW = 3;
        private const int IONSRC_TIMER_INTERVAL = 50;
        private const int WAIT_INTERVAL = 50;   // timer to wait before next try
        private const int MAX_TRY_TIMES = 5;   // max try times for reading response
        private const int RA_INTERVAL = 500;   // for "RA" command
        private const int MAX_PROCESS_INFO = 5;

        private double dVoltageTolerance = 0;
        private double dCurrentTolerance = 0;
        private double dFlowTolerance = 0;
        private int iAnodeVoltageTarget;
        private double dAnodeCurrentTarget;
        private double dGas1StartFlow;
        private int iGas1FlowLimit;
        private int iGas1RunRatio;
        private double dGas2StartFlow;
        private int iGas2FlowLimit;
        private int iGas2RunRatio;
        private double dCathodeCurrentLimit;
        private double dEmissionCurrentTarget;
        private int iNeutralizerCurrentTarget;

        public int iMaster { get; private set; }
        public double dAnodeCurrent { get; private set; }
        public double dAnodeVoltage { get; private set; }
        public double dCathodeCurrent { get; private set; }
        public double dEmissionCurrent { get; private set; }
        public double dNeutralizerCurrent { get; private set; }

        private MarkIISP ComPort;
        private long lTimeStamp;   // time stamp for ProcessInfo
        private long lCommandID = 0;   // last command id

        private struct CommandInfo
        {
            internal long id;
            internal string command;
            internal string value;
            internal int priority;
        }

        private struct ProcessInfo
        {
            internal long timestamp;
            //internal int beamOnOff;
            internal int master;
            internal double anodeVoltage;
            internal double anodeCurrent;
            internal double gas1Flow;
            internal double gas2Flow;
            internal double cathodeCurrent;
            internal double emissionCurrent;
            internal double neutralizerCurrent;
        }

        private PriorityQueue<CommandInfo> CommandQueue;   // internal command queue, sorted by priority
        private Dictionary<long, string> ResponseMap;   // responses for individual commands
        private LinkedList<ProcessInfo> ProcessInfoList;   // status infos
        private Dictionary<string, string> ConfigMap;
        private Dictionary<string, string> IonSrcMap;
        private List<string> IonSrcData;

        // Comparer for CmdQueue.
        private class PriorityComparer : Comparer<CommandInfo>
        {
            public override int Compare(CommandInfo cmd1, CommandInfo cmd2)
            {
                return cmd1.priority - cmd2.priority;
            }
        }

        /// <summary>
        /// Initializes a new instance of the MarkII class.
        /// </summary>
        /// <param name="configFile">The config file to read.</param>
        /// <param name="delimiter">The delimiter that separates key-value pairs.</param>
        public MarkII(string configFile, string ionsrcFile, string delimiter)
        {
            CommandQueue = new PriorityQueue<CommandInfo>(new PriorityComparer());
            ResponseMap = new Dictionary<long, string>();
            ProcessInfoList = new LinkedList<ProcessInfo>();
            ConfigMap = new Dictionary<string, string>();
            IonSrcMap = new Dictionary<string, string>();

            IonSrcStopwatch = new System.Diagnostics.Stopwatch();
            //IonSrcTimer = new System.Timers.Timer(IONSRC_TIMER_INTERVAL);
            //IonSrcTimer.Elapsed += IonSrcTimerHandler;

            ReadConfigFile(configFile, ionsrcFile, delimiter);
            CurrentState = IonSrcState.Close;
        }

        private void ReadConfigFile(string configFile, string ionsrcFile, string delimiter)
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
                sr.Close();
                sr = null;
                fs.Close();
                fs = null;
                line = null;
                words = null;

                fs = new FileStream(ionsrcFile, FileMode.Open);
                sr = new StreamReader(fs);
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(delimiter.ToCharArray());
                    if (words.Length == 2)
                    {
                        IonSrcMap.Add(words[0], words[1]);
                    }
                }

                // Read IonSrc data.
                string value = string.Empty;
                int total = 0;
                if (ConfigMap.TryGetValue("TotalIonSrc", out value) && int.TryParse(value, out total))
                {
                    IonSrcData = new List<string>(total + 1);
                    for (int i = 0; i < total + 1; i++)
                    {
                        IonSrcData.Add(string.Empty);
                    }
                    foreach (KeyValuePair<string, string> pair in IonSrcMap)
                    {
                        if (pair.Key.StartsWith("IonSrc"))
                        {
                            string[] tokens = pair.Value.Split(' ');
                            int index = 0;
                            if (int.TryParse(tokens[0], out index))
                            {
                                IonSrcData[index] = pair.Value;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MarkII -> ReadConfigFile(): " + ex.ToString(), DeviceType.IonSrc);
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

        //private void IonSrcTimerHandler(object source, System.Timers.ElapsedEventArgs e)
        //{
        //    // Set iSyncPoint to 1 only if it is currently 0, which means no event handler running.
        //    //int count = 0;
        //    //while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
        //    //{
        //    //    Thread.Sleep(WAIT_INTERVAL);
        //    //    count++;
        //    //}
        //    //if (count >= MAX_TRY_TIMES)
        //    //{
        //    //    return;
        //    //}
        //    if (Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    DoProcess();

        //    iSyncPoint = 0;
        //}

        // Shut off IonSrcTimer.
        //private void StopIonSrcTimer()
        //{
        //    IonSrcTimer.Enabled = false;
        //    // Set iSyncPoint to -1 only if it is currently 0, which means no event handler running.
        //    while (Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
        //    {
        //        Thread.Sleep(WAIT_INTERVAL);
        //    }
        //}

        /// <summary>
        /// Whether the connection port is open.
        /// </summary>
        public override bool IsIonSrcOpen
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

        public override void OpenIonSrc()
        {
            CurrentState.Open(this);
        }

        public override void CloseIonSrc()
        {
            CurrentState.Close(this);
        }

        public override void StartIonSrc()
        {
            CurrentState.Start(this);
        }

        public override void StopIonSrc()
        {
            CurrentState.Stop(this);
        }

        public override void SetupIonSrc(double[] parameters)
        {
            CurrentState.Setup(this, parameters);
        }

        /// <summary>
        /// Opens a new MarkII connection.
        /// </summary>
        protected override void Open()
        {
            if (IsIonSrcOpen)
            {
                return;
            }

            string spMode = string.Empty;
            string portName = string.Empty;
            string baudRate = string.Empty;
            string readTimeout = string.Empty;
            string writeTimeout = string.Empty;
            string voltageTolerance = string.Empty;
            string currentTolerance = string.Empty;
            string flowTolerance = string.Empty;

            int iValue;
            if (ConfigMap.TryGetValue("SPMode", out spMode))
            {
                ComPort = new MarkIISP(spMode);
            }
            else
            {
                ComPort = new MarkIISP(ConnectionMode.Simulation);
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
            if (ConfigMap.TryGetValue("VoltageTolerance", out voltageTolerance))
            {
                double.TryParse(voltageTolerance, out dVoltageTolerance);
            }
            if (ConfigMap.TryGetValue("CurrentTolerance", out currentTolerance))
            {
                double.TryParse(currentTolerance, out dCurrentTolerance);
            }
            if (ConfigMap.TryGetValue("FlowTolerance", out flowTolerance))
            {
                double.TryParse(flowTolerance, out dFlowTolerance);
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

                ErrorCode = IonSrcErrorCode.None;
                ErrorMessage = string.Empty;
                //iSyncPoint = 0;
                IonSrcStopwatch.Start();
                //IonSrcTimer.Start();
                IonSrcTimerID = TimerManager.AddTimer("MarkII", IONSRC_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(IonSrcTimerID);

                ReadTargetState();
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.ConnectError;
                ErrorMessage = ex.Message;
                Alarm();
                Close();
                VCUtils.Log("MarkII -> Open(): " + ex.ToString(), DeviceType.IonSrc);
            }
        }

        /// <summary>
        /// Closes the connection.
        /// </summary>
        protected override void Close()
        {
            //if (IonSrcTimer.Enabled)
            //{
            //    // Shut off IonSrcTimer.
            //    Thread t = new Thread(StopIonSrcTimer);
            //    t.Start();
            //    // Wait until the control thread is done.
            //    t.Join();
            //}
            TimerManager.StopTimer(IonSrcTimerID);
            TimerManager.RemoveTimer(IonSrcTimerID);
            IonSrcStopwatch.Reset();

            CommandQueue.Clear();
            ResponseMap.Clear();
            ProcessInfoList.Clear();

            if (IsIonSrcOpen)
            {
                //ComPort.Flush();
                ComPort.Close();
            }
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
            if (!IsIonSrcOpen)
            {
                return -1;
            }

            if (command == null)
            {
                return -1;
            }

            CommandInfo info;
            info.id = Interlocked.Increment(ref lCommandID);
            info.command = command;
            info.value = value;
            info.priority = priority;
            CommandQueue.Enqueue(info);

            return info.id;
        }

        // Do main process.
        private void DoProcess()
        {
            // Increase lTimeStamp every RA_INTERVAL milliseconds.
            lTimeStamp = IonSrcStopwatch.ElapsedMilliseconds / RA_INTERVAL;

            // Get first command from CmdQueue.
            long id = 0;
            string command = null;
            string value = null;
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
            SendCommand(command, value);

            string response = ReceiveResponse();
            if (CheckData(response))
            {
                ResponseMap.Add(id, response);
            }
            else
            {
                ErrorCode = IonSrcErrorCode.DataError;
                Alarm();
            }
        }

        private void Preprocess(string command)
        {
            // TODO
        }

        private void SendCommand(string command, string value)
        {
            //try
            //{
            //    ComPort.DiscardInBuffer();
            //    ComPort.DiscardOutBuffer();

            //    string message = command + value + Checksum(command + value) + CR;
            //    byte[] messageBytes = Encoding.ASCII.GetBytes(message);

            //    ComPort.Write(messageBytes, 0, messageBytes.Length);
            //}
            //catch (Exception ex)
            //{
            //    ErrorCode = IonSrcErrorCode.SendError;
            //    ErrorMessage = ex.Message;
            //    Alarm();
            //    VCUtils.Log("MarkII -> SendCommand(): " + ex.ToString(), DeviceType.IonSrc);
            //}
            try
            {
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();

                byte[] commandBytes = Encoding.ASCII.GetBytes(command);
                byte[] valueBytes = null;
                if (value != null)
                {
                    valueBytes = Encoding.ASCII.GetBytes(value);
                }

                byte[] message;
                if (valueBytes != null)
                {
                    int len = commandBytes.Length + valueBytes.Length;
                    message = new byte[len];
                    Buffer.BlockCopy(commandBytes, 0, message, 0, commandBytes.Length);
                    Buffer.BlockCopy(valueBytes, 0, message, commandBytes.Length, valueBytes.Length);
                }
                else
                {
                    int len = commandBytes.Length;
                    message = new byte[len];
                    Buffer.BlockCopy(commandBytes, 0, message, 0, commandBytes.Length);
                }
                byte[] checksum = Encoding.ASCII.GetBytes(Checksum(message, 0, message.Length));

                byte[] packet = new byte[message.Length + checksum.Length + CR.Length];
                Buffer.BlockCopy(message, 0, packet, 0, message.Length);
                Buffer.BlockCopy(checksum, 0, packet, message.Length, checksum.Length);
                Buffer.BlockCopy(CR, 0, packet, message.Length + checksum.Length, CR.Length);

                ComPort.Write(packet, 0, packet.Length);
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.SendError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("MarkII -> SendCommand(): " + ex.ToString(), DeviceType.IonSrc);
            }
        }

        // Calculate checksum.
        //private string Checksum(string message)
        //{
        //    byte[] asciiBytes = Encoding.ASCII.GetBytes(message);

        //    UInt64 cs = 0;
        //    for (int i = 0; i < (asciiBytes.Length / 2); i++)
        //    {
        //        cs += BitConverter.ToUInt16(asciiBytes, (i * 2));
        //    }
        //    if (asciiBytes.Length % 2 != 0)
        //    {
        //        cs += asciiBytes[asciiBytes.Length - 1];
        //    }
        //    cs = (cs >> 16) + (cs & 0xFFFF);
        //    cs += (cs >> 16);

        //    return ((UInt16)~cs).ToString("X4");
        //}
        private string Checksum(byte[] asciiBytes, int offset, int count)
        {
            UInt64 cs = 0;
            try
            {
                for (int i = 0; i < (count / 2); i++)
                {
                    cs += BitConverter.ToUInt16(asciiBytes, offset + (i * 2));
                }
                if (count % 2 != 0)
                {
                    cs += asciiBytes[offset + count - 1];
                }
                cs = (cs >> 16) + (cs & 0xFFFF);
                cs += (cs >> 16);
            }
            catch (Exception ex)
            {
                VCUtils.Log("MarkII -> Checksum(): " + ex.ToString(), DeviceType.IonSrc);
            }

            return ((UInt16)~cs).ToString("X4");
        }

        private string ReceiveResponse()
        {
            StringBuilder response = new StringBuilder();
            int count = 0;
            byte byteRead = 0x00;

            try
            {
                int value = 0;
                while (byteRead != LF[0] && count < MAX_TRY_TIMES)
                {
                    value = ComPort.ReadByte();
                    if (value != -1)
                    {
                        byteRead = (byte)value;
                        response.Append((char)byteRead);
                    }
                    else
                    {
                        Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }

                if (byteRead == LF[0])
                {
                    response.Remove(response.Length - 2, 2);
                }

                return response.ToString();
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.ReceiveError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("MarkII -> ReceiveResponse(): " + ex.ToString(), DeviceType.IonSrc);
            }

            return null;
        }

        private bool CheckData(string data)
        {
            // Check data length.
            if (data == null || data.Length < RA_RESPONSE_LENGTH)
            {
                ErrorMessage = "Data length error: " + data;
                return false;
            }
            
            // Verify checksum.
            //if (Checksum(data.Substring(0, data.Length - 4)) != data.Substring(data.Length - 4, 4))
            //{
            //    ErrorMessage = "Checksum error: " + data;
            //    return false;
            //}
            
            byte[] asciiBytes = new byte[data.Length - 4];
            Encoding.ASCII.GetBytes(data, 0, data.Length - 4, asciiBytes, 0);
            if (!Checksum(asciiBytes, 0, asciiBytes.Length).Equals(data.Substring(data.Length - 4, 4)))
            {
                ErrorMessage = "Checksum error";
                return false;
            }

            // Check for ACK.
            if (data[0] == 'A')
            {
                return true;
            }
            else
            {
                ErrorMessage = "ACK error: " + data;
                return false;
            }
        }

        /// <summary>
        /// Gets the response message associated with the command id.
        /// </summary>
        /// <param name="id">The command id returned by SetCommand().</param>
        /// <returns>The response message, <b>null</b> if an error has occurred.</returns>
        public override string GetResponse(long id)
        {
            if (!IsIonSrcOpen)
            {
                return null;
            }

            int count = 0;
            string response = null;
            while (!ResponseMap.ContainsKey(id) && count < MAX_TRY_TIMES)
            {
                Thread.Sleep(WAIT_INTERVAL);
                count++;
            }
            if (ResponseMap.ContainsKey(id))
            {
                response = ResponseMap[id];
                ResponseMap.Remove(id);
                return response;
            }
            else
            {
                return null;
            }
        }

        // Read process info.
        private void ReadAllStatus()
        {
            SendCommand(READ_ACTUAL_STATE, null);
            string response = ReceiveResponse();
            //long id = SetCommand(READ_ACTUAL_STATE, null, PRIORITY_NORMAL);
            //string response = GetResponse(id);
            
            if (CheckData(response))
            {
                ProcessInfo info;
                info.timestamp = lTimeStamp;
                //info.beamOnOff = int.Parse(response.Substring(RA_BEAM_ONOFF_INDEX, 1));
                info.master = int.Parse(response.Substring(RA_MASTER_CHANNEL_INDEX, 1));
                info.anodeVoltage = double.Parse(response.Substring(RA_ANODE_VOLTAGE_INDEX, 5));
                info.anodeCurrent = double.Parse(response.Substring(RA_ANODE_CURRENT_INDEX, 5));
                info.gas1Flow = double.Parse(response.Substring(RA_GAS1_FLOW_INDEX, 5));
                info.gas2Flow = double.Parse(response.Substring(RA_GAS2_FLOW_INDEX, 5));
                info.cathodeCurrent = double.Parse(response.Substring(RA_CATHODE_CURRENT_INDEX, 5));
                info.emissionCurrent = double.Parse(response.Substring(RA_EMISSION_CURRENT_INDEX, 5));
                info.neutralizerCurrent = double.Parse(response.Substring(RA_NEUTRALIZER_CURRENT_INDEX, 5));
                
                if (CheckProcessInfo(info))
                {
                    iMaster = info.master;
                    dGas1Flow = info.gas1Flow;
                    dGas2Flow = info.gas2Flow;
                    dAnodeVoltage = info.anodeVoltage;
                    dAnodeCurrent = info.anodeCurrent;
                    dCathodeCurrent = info.cathodeCurrent;
                    dEmissionCurrent = info.emissionCurrent;
                    dNeutralizerCurrent = info.neutralizerCurrent;

                    ProcessInfoList.AddFirst(info);
                    //if (ProcessInfoList.Count > MAX_PROCESS_INFO)
                    //{
                    //    ProcessInfoList.RemoveLast();
                    //}
                }
                else
                {
                    ErrorCode = IonSrcErrorCode.DataError;
                    Alarm();
                }
            }
            else
            {
                ErrorCode = IonSrcErrorCode.DataError;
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
            if (dVoltageTolerance != 0.0)
            {
                if (Math.Abs(newInfo.anodeVoltage - oldInfo.anodeVoltage) > (newInfo.timestamp - oldInfo.timestamp) * dVoltageTolerance)
                {
                    message.AppendLine("Anode voltage error");
                }
            }
            if (dCurrentTolerance != 0.0)
            {
                if (Math.Abs(newInfo.anodeCurrent - oldInfo.anodeCurrent) > (newInfo.timestamp - oldInfo.timestamp) * dCurrentTolerance)
                {
                    message.AppendLine("Anode current error");
                }
                if (Math.Abs(newInfo.cathodeCurrent - oldInfo.cathodeCurrent) > (newInfo.timestamp - oldInfo.timestamp) * dCurrentTolerance)
                {
                    message.AppendLine("Cathode current error");
                }
                //if (Math.Abs(newInfo.emissionCurrent - oldInfo.emissionCurrent) > (newInfo.timestamp - oldInfo.timestamp) * dCurrentTolerance)
                //{
                //    message.AppendLine("Emission current error");
                //}
                if (Math.Abs(newInfo.neutralizerCurrent - oldInfo.neutralizerCurrent) > (newInfo.timestamp - oldInfo.timestamp) * dCurrentTolerance)
                {
                    message.AppendLine("Neutralizer current error");
                }
            }
            if (dFlowTolerance != 0.0)
            {
                if (Math.Abs(newInfo.gas1Flow - oldInfo.gas1Flow) > (newInfo.timestamp - oldInfo.timestamp) * dFlowTolerance)
                {
                    message.AppendLine("Gas1 flow error");
                }
                if (Math.Abs(newInfo.gas2Flow - oldInfo.gas2Flow) > (newInfo.timestamp - oldInfo.timestamp) * dFlowTolerance)
                {
                    message.AppendLine("Gas2 flow error");
                }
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
                status = info.anodeVoltage + "," + info.anodeCurrent + ","
                    + info.gas1Flow + "," + info.gas2Flow + "," + info.cathodeCurrent + ","
                    + info.neutralizerCurrent;
            }

            return status;
        }

        /// <summary>
        /// Turns the beam on or off when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="onoff"><b>0</b> for off, <b>1</b> for on.</param>
        protected override void SetBeam(int onoff)
        {
            SetCommand(SET_BEAM, onoff.ToString(), PRIORITY_HIGH);
        }

        public void SetOutput(int state)
        {
            SetBeam(state);
        }

        /// <summary>
        /// Sets the control mode.
        /// </summary>
        /// <param name="mode"><b>0</b> for manual, <b>1</b> for auto.</param>
        public void SetControlMode(int mode)
        {
            SetCommand(SET_CONTROL_MODE, mode.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 1 as the master gas channel.
        /// </summary>
        public void SetGas1Master()
        {
            SetCommand(SET_GAS1_MASTER, null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 1 start flow when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="flow">The start flow.</param>
        public void SetGas1StartFlow(double flow)
        {
            SetCommand(SET_GAS1_START_FLOW, flow.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 1 flow as a proportion of the master gas channel flow
        /// when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="ratio">The proportion in percentage.</param>
        public void SetGas1Proportion(int ratio)
        {
            SetCommand(SET_GAS1_PROPORTION, ratio.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 2 as the master gas channel.
        /// </summary>
        public void SetGas2Master()
        {
            SetCommand(SET_GAS2_MASTER, null, PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 2 start flow when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="flow">The start flow.</param>
        public void SetGas2StartFlow(double flow)
        {
            SetCommand(SET_GAS2_START_FLOW, flow.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets source gas channel 2 flow as a proportion of the master gas channel flow
        /// when the controller is in the AUTO mode.
        /// </summary>
        /// <param name="ratio">The proportion in percentage.</param>
        public void SetGas2Proportion(int ratio)
        {
            SetCommand(SET_GAS2_PROPORTION, ratio.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets the target voltage for the anode.
        /// </summary>
        /// <param name="voltage">The anode voltage.</param>
        public void SetAnodeVoltage(int voltage)
        {
            SetCommand(SET_ANODE_VOLTAGE, voltage.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets the anode current when the controller's AI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The anode current.</param>
        public void SetAnodeCurrent(double current)
        {
            SetCommand(SET_ANODE_CURRENT, current.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets the maximum AC current that the cathode module can supply to the filament.
        /// </summary>
        /// <param name="current">The cathode current limit.</param>
        public void SetCathodeCurrentLimit(double current)
        {
            SetCommand(SET_CATHODE_CURRENT_LIMIT, current.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets the emission current when the controller's EI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The emission current.</param>
        public void SetEmissionCurrent(double current)
        {
            SetCommand(SET_EMISSION_CURRENT, current.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Sets the neutralizer current when the controller's NI SETPOINT feature is active in the AUTO mode.
        /// </summary>
        /// <param name="current">The neutralizer current.</param>
        public void SetNeutralizerCurrent(double current)
        {
            SetCommand(SET_NEUTRALIZER_CURRENT, current.ToString(), PRIORITY_HIGH);
        }

        /// <summary>
        /// Gets the source gas channel 1 flow limit.
        /// </summary>
        /// <returns>The flow limit.</returns>
        public int GetGas1FlowLimit()
        {
            return iGas1FlowLimit;
        }

        /// <summary>
        /// Gets the source gas channel 1 start flow.
        /// </summary>
        /// <returns>The start flow.</returns>
        public double GetGas1StartFlow()
        {
            return dGas1StartFlow;
        }

        /// <summary>
        /// Gets the source gas channel 1 run ratio.
        /// </summary>
        /// <returns>The run ratio.</returns>
        public int GetGas1RunRatio()
        {
            return iGas1RunRatio;
        }

        /// <summary>
        /// Gets the source gas channel 2 flow limit.
        /// </summary>
        /// <returns>The flow limit.</returns>
        public int GetGas2FlowLimit()
        {
            return iGas2FlowLimit;
        }

        /// <summary>
        /// Gets the source gas channel 2 start flow.
        /// </summary>
        /// <returns>The start flow.</returns>
        public double GetGas2StartFlow()
        {
            return dGas2StartFlow;
        }

        /// <summary>
        /// Gets the source gas channel 2 run ratio.
        /// </summary>
        /// <returns>The run ratio.</returns>
        public int GetGas2RunRatio()
        {
            return iGas2RunRatio;
        }

        /// <summary>
        /// Gets the anode voltage target.
        /// </summary>
        /// <returns>The anode voltage target.</returns>
        public int GetAnodeVoltageTarget()
        {
            return iAnodeVoltageTarget;
        }

        /// <summary>
        /// Gets the anode current target.
        /// </summary>
        /// <returns>The anode current target.</returns>
        public double GetAnodeCurrentTarget()
        {
            return dAnodeCurrentTarget;
        }

        /// <summary>
        /// Gets the cathode current limit.
        /// </summary>
        /// <returns>The cathode current limit.</returns>
        public double GetCathodeCurrentLimit()
        {
            return dCathodeCurrentLimit;
        }

        /// <summary>
        /// Gets the emission current target.
        /// </summary>
        /// <returns>The emission current target.</returns>
        public double GetEmissionCurrentTarget()
        {
            return dEmissionCurrentTarget;
        }

        /// <summary>
        /// Gets the neutralizer current target.
        /// </summary>
        /// <returns>The neutralizer current target.</returns>
        public int GetNeutralizerCurrentTarget()
        {
            return iNeutralizerCurrentTarget;
        }

        public override string GetIonSrcData(int index)
        {
            return IonSrcData[index];
        }

        public override double GetGas1Flow()
        {
            return dGas1Flow;
        }

        public override double GetGas2Flow()
        {
            return dGas2Flow;
        }

        public override void UpdateIonSrcParameters(double[] parameters)
        {
            if (parameters.Length == 5)
            {
                dGas1StartFlow = (int)parameters[0];
                dGas2StartFlow = (int)parameters[1];
                iAnodeVoltageTarget = (int)parameters[2];
                dAnodeCurrentTarget = parameters[3];
                dEmissionCurrentTarget = parameters[4];

                SetGas1StartFlow((int)(dGas1StartFlow*100));
                SetGas2StartFlow((int)(dGas2StartFlow*100));
                SetAnodeVoltage(iAnodeVoltageTarget);
                SetAnodeCurrent(dAnodeCurrentTarget);
                SetEmissionCurrent(dEmissionCurrentTarget);
            }
        }

        /// <summary>
        /// Gets the error code.
        /// </summary>
        /// <returns>The error code.</returns>
        public override IonSrcErrorCode GetErrorCode()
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

        // Read the target state.
        private void ReadTargetState()
        {
            long id = SetCommand(READ_TARGET_STATE, null, PRIORITY_NORMAL);
            string target = GetResponse(id);
            if (target != null)
            {
                int.TryParse(target.Substring(RT_ANODE_VOLTAGE_INDEX, 5), out iAnodeVoltageTarget);
                double.TryParse(target.Substring(RT_ANODE_CURRENT_INDEX, 5), out dAnodeCurrentTarget);
                double.TryParse(target.Substring(RT_GAS1_START_FLOW_INDEX, 5), out dGas1StartFlow);
                int.TryParse(target.Substring(RT_GAS1_FLOW_LIMIT_INDEX, 5), out iGas1FlowLimit);
                int.TryParse(target.Substring(RT_GAS1_RUN_RATIO_INDEX, 5), out iGas1RunRatio);
                double.TryParse(target.Substring(RT_GAS2_START_FLOW_INDEX, 5), out dGas2StartFlow);
                int.TryParse(target.Substring(RT_GAS2_FLOW_LIMIT_INDEX, 5), out iGas2FlowLimit);
                int.TryParse(target.Substring(RT_GAS2_RUN_RATIO_INDEX, 5), out iGas2RunRatio);
                double.TryParse(target.Substring(RT_CATHODE_CURRENT_LIMIT_INDEX, 5), out dCathodeCurrentLimit);
                double.TryParse(target.Substring(RT_NEUTRALIZER_CURRENT_INDEX, 5), out dEmissionCurrentTarget);
                int.TryParse(target.Substring(RT_NEUTRALIZER_CURRENT_INDEX, 5), out iNeutralizerCurrentTarget);
            }
        }
    }
}