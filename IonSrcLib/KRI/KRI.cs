//#define RF
#define END_HALL

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.IO;
using System.IO.Ports;
using System.Threading;

using CoaterLib;

namespace IonSrcLib
{
    // KRI RF (慶章)
    // RF Auto Controller: AC01-RF  (REV B)
    // AC Discharge Controller: FC1206AC  (REV B)
    // Emission Controller: EC12002  (REV 3)
    // Ion Optics Controller: IOC1520-01
    // RF Power Supply: R2001
    // ==========================================
    // Discharge Amps: 2A
    // Emission Volts: 120V
    // Emission Amps: 2A
    // Beam Volts: 1500V
    // Beam Amps: 2A
    // Accel Volts: 1500V
    // Accel Amps: 2A
    // Beam + Accel: 3000W
    // RF Power: 2000W, Reflected 200W
    // ==========================================
    // Beam Good: ±0.128A, ±12.8V
    public class KRI : IonSrcContext, IKRI
    {
        //public static readonly string VERBOSE = "VRB";
        public static readonly string SET_COMPORT = "COM:";
        public static readonly string GET_COMPORT = "COM?";
        //public static readonly string UNIT_ID = "*IDN?";
        public static readonly string RESET = "*RST";
        public static readonly string SELF_TEST = "*TST?";
        public static readonly string SET_OUTPUT = "OUT:";
        public static readonly string GET_OUTPUT = "OUT?";
        public static readonly string SET_MODE = "MDE:";
        public static readonly string GET_MODE = "MDE?";
        public static readonly string GET_BEAM = "BEAM?";
        //public static readonly string READ = "R";
        //public static readonly string GET_CONFIG = "CFG?";
        //public static readonly string LEARN = "LRN";
        public static readonly string SET_ACTIVE_PROGRAM = "P";
        public static readonly string GET_ACTIVE_PROGRAM = "P?";
        public static readonly string PROGRAM1 = "P1:";
        public static readonly string PROGRAM2 = "P2:";
        public static readonly string PROGRAM3 = "P3:";
        public static readonly string PROGRAM4 = "P4:";
        public static readonly string SET_ALL = "ALL ";
        public static readonly string GET_ALL = "ALL?";
        public static readonly string SET_GAS1 = "GS1 ";
        public static readonly string GET_GAS1 = "GS1?";
        public static readonly string SET_GAS2 = "GS2 ";
        public static readonly string GET_GAS2 = "GS2?";
        public static readonly string SET_GAS3 = "GS3 ";
        public static readonly string GET_GAS3 = "GS3?";
        public static readonly string SET_GAS4 = "GS4 ";
        public static readonly string GET_GAS4 = "GS4?";
#if RF
        public static readonly string SET_BEAM_CURRENT = "BMI ";
        public static readonly string GET_BEAM_CURRENT = "BMI?";
        public static readonly string SET_BEAM_VOLTAGE = "BMV ";
        public static readonly string GET_BEAM_VOLTAGE = "BMV?";
        public static readonly string SET_ACCELERATOR_CURRENT = "ACI ";
        public static readonly string GET_ACCELERATOR_CURRENT = "ACI?";
        public static readonly string SET_ACCELERATOR_VOLTAGE = "ACV ";
        public static readonly string GET_ACCELERATOR_VOLTAGE = "ACV?";
        public static readonly string SET_RFPOWER = "RFP ";
        public static readonly string GET_RFPOWER = "RFP?";
        public static readonly string SET_EMISSION_CURRENT = "EEI ";
        public static readonly string GET_EMISSION_CURRENT = "EEI?";
        public static readonly string SET_EMISSION_VOLTAGE = "EEV ";
        public static readonly string GET_EMISSION_VOLTAGE = "EEV?";
        public static readonly string SET_DISCHARGE_CURRENT = "LFI ";
        public static readonly string GET_DISCHARGE_CURRENT = "LFI?";
#endif

#if END_HALL
        public static readonly string SET_DISCHARGE_CURRENT = "DSI ";
        public static readonly string GET_DISCHARGE_CURRENT = "DSI?";
        public static readonly string SET_DISCHARGE_VOLTAGE = "DSV ";
        public static readonly string GET_DISCHARGE_VOLTAGE = "DSV?";
        public static readonly string SET_EMISSION_CURRENT = "EEI ";
        public static readonly string GET_EMISSION_CURRENT = "EEI?";
#endif
        public static readonly string READ_ALL = "R:ALL";
        public static readonly char CR = '\x0D';
        public static readonly char LF = '\x0A';

        private const int PRIORITY_HIGH = 1;
        private const int PRIORITY_NORMAL = 2;
        private const int PRIORITY_LOW = 3;
        private const int IONSRC_TIMER_INTERVAL = 250;
        private const int WAIT_INTERVAL = 50;
        private const int MAX_TRY_TIMES = 10;
        private const int READ_ALL_INTERVAL = 500;
        private const int MAX_PROCESS_INFO = 5;

        private const double GAS1_FLOW_LIMIT = 100;
        private const double GAS2_FLOW_LIMIT = 100;
        private const double GAS3_FLOW_LIMIT = 100;
        private const double GAS4_FLOW_LIMIT = 100;
#if RF
        private const double BEAM_CURRENT_LIMIT = 2;
        private const double BEAM_VOLTAGE_LIMIT = 1500;
        private const double ACCELERATOR_CURRENT_LIMIT = 2;
        private const double ACCELERATOR_VOLTAGE_LIMIT = 1500;
        private const int RF_POWER_LIMIT = 2000;
        private const double EMISSION_CURRENT_LIMIT = 2;
        private const double EMISSION_VOLTAGE_LIMIT = 120;
        private const double DISCHARGE_CURRENT_LIMIT = 2;
#endif

#if END_HALL
        private const double DISCHARGE_CURRENT_LIMIT = 10.0;
        private const double DISCHARGE_VOLTAGE_LIMIT = 300.0;
        private const double EMISSION_CURRENT_LIMIT = 12.5;
#endif

        private double dVoltageTolerance = 0;
        private double dCurrentTolerance = 0;
        private double dFlowTolerance = 0;
        private string ActiveProgram;
        private double dGas1FlowTarget;
        private double dGas2FlowTarget;
        private double dGas3FlowTarget;
        private double dGas4FlowTarget;
#if RF
        private double dBeamCurrentTarget;
        private double dBeamVoltageTarget;
        private double dAcceleratorCurrentTarget;
        private double dAcceleratorVoltageTarget;
        private int iRFPowerTarget;
        private double dEmissionCurrentTarget;
        private double dEmissionVoltageTarget;
        private double dDischargeCurrentTarget;
        public double dBeamCurrent { get; private set; }
        public double dBeamVoltage { get; private set; }
        public double dAcceleratorCurrent { get; private set; }
        public double dAcceleratorVoltage { get; private set; }
        public int iRFPower { get; private set; }
        public double dEmissionCurrent { get; private set; }
        public double dEmissionVoltage { get; private set; }
        public double dDischargeCurrent { get; private set; }
#endif

#if END_HALL
        private double dDischargeCurrentTarget;
        private double dDischargeVoltageTarget;
        private double dEmissionCurrentTarget;
        public double dDischargeCurrent { get; private set; }
        public double dDischargeVoltage { get; private set; }
        public double dEmissionCurrent { get; private set; }
        public double dFilamentCurrent { get; private set; }
        public double dFilamentVoltage { get; private set; }
#endif

        private KRISP ComPort;
        private long lTimeStamp;
        private long lCommandID = 0;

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
            internal double gas1Flow;
            internal double gas2Flow;
#if RF
            internal double beamCurrent;
            internal double beamVoltage;
            internal double acceleratorCurrent;
            internal double acceleratorVoltage;
            internal int rfPower;
            internal double emissionCurrent;
            internal double emissionVoltage;
            internal double dischargeCurrent;
#endif

#if END_HALL
            internal double dischargeCurrent;
            internal double dischargeVoltage;
            internal double emissionCurrent;
            internal double filamentCurrent;
            internal double filamentVoltage;
#endif
        }

        private PriorityQueue<CommandInfo> CommandQueue;
        private Dictionary<long, string> ResponseMap;
        private LinkedList<ProcessInfo> ProcessInfoList;
        private Dictionary<string, string> ConfigMap;
        private Dictionary<string, string> IonSrcMap;
        private List<string> IonSrcData;

        private class PriorityComparer : Comparer<CommandInfo>
        {
            public override int Compare(CommandInfo cmd1, CommandInfo cmd2)
            {
                return cmd1.priority - cmd2.priority;
            }
        }

        public KRI(string configFile, string ionsrcFile, string delimiter)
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
                if (IonSrcMap.TryGetValue("TotalIonSrc", out value) && int.TryParse(value, out total))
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
                VCUtils.Log("KRI -> ReadConfigFile(): " + ex.ToString(), DeviceType.IonSrc);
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
        //    int count = 0;
        //    // Set iSyncPoint to 1 only if it is currently 0, which means no event handler running.
        //    while (count < MAX_TRY_TIMES && Interlocked.CompareExchange(ref iSyncPoint, 1, 0) != 0)
        //    {
        //        Thread.Sleep(WAIT_INTERVAL);
        //        count++;
        //    }
        //    if (count >= MAX_TRY_TIMES)
        //    {
        //        return;
        //    }

        //    DoProcess();

        //    iSyncPoint = 0;
        //}

        // Shut off IonSrcTimer.
        //private void StopIonSrcTimer()
        //{
        //    IonSrcTimer.Stop();
        //    // Set iSyncPoint to -1 only if it is currently 0, which means no event handler running.
        //    while (Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
        //    {
        //        Thread.Sleep(WAIT_INTERVAL);
        //    }
        //}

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
        /// Opens a new KRI connection.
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
                ComPort = new KRISP(spMode);
            }
            else
            {
                ComPort = new KRISP(ConnectionMode.Simulation);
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

                SendCommand(SET_COMPORT, "0");
                ReceiveResponse();
                SendCommand(SET_COMPORT, "1");
                ReceiveResponse();
                SendCommand(GET_ACTIVE_PROGRAM, null);
                string program = ReceiveResponse();
                switch (program.Trim())
                {
                    case "1":
                        ActiveProgram = PROGRAM1;
                        break;
                    case "2":
                        ActiveProgram = PROGRAM2;
                        break;
                    case "3":
                        ActiveProgram = PROGRAM3;
                        break;
                    case "4":
                        ActiveProgram = PROGRAM4;
                        break;
                    default:
                        ErrorCode = IonSrcErrorCode.ConnectError;
                        ErrorMessage = "Can't get active program number!";
                        Alarm();
                        break;
                }

                ErrorCode = IonSrcErrorCode.None;
                ErrorMessage = string.Empty;
                //iSyncPoint = 0;
                IonSrcStopwatch.Start();
                //IonSrcTimer.Start();
                IonSrcTimerID = TimerManager.AddTimer("KRI", IONSRC_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(IonSrcTimerID);

                ReadTargetState();
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.ConnectError;
                ErrorMessage = ex.Message;
                Alarm();
                Close();
                VCUtils.Log("KRI -> Open(): " + ex.ToString(), DeviceType.IonSrc);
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
                SendCommand(SET_COMPORT, "0");
                ReceiveResponse();
                ComPort.Close();
            }
        }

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
            // Increase lTimeStamp every READ_ALL_INTERVAL milliseconds.
            lTimeStamp = IonSrcStopwatch.ElapsedMilliseconds / READ_ALL_INTERVAL;

            // Get first command from CommandQueue.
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
            try
            {
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();

                string message = command + value + CR + LF;
                byte[] messageBytes = Encoding.ASCII.GetBytes(message);
                ComPort.Write(messageBytes, 0, messageBytes.Length);
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.SendError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("KRI -> SendCommand(): " + ex.ToString(), DeviceType.IonSrc);
            }
        }

        private string ReceiveResponse()
        {
            StringBuilder response = new StringBuilder();
            int count = 0;
            byte byteRead = 0x00;

            try
            {
                int value = 0;
                while (byteRead != Convert.ToByte(CR) && count < MAX_TRY_TIMES)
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

                if (byteRead == Convert.ToByte(CR))
                {
                    response.Remove(response.Length - 1, 1);
                }

                return response.ToString();
            }
            catch (Exception ex)
            {
                ErrorCode = IonSrcErrorCode.ReceiveError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("KRI -> ReceiveResponse(): " + ex.ToString(), DeviceType.IonSrc);
            }

            return null;
        }

        private bool CheckData(string data)
        {
            if (data == null)
            {
                ErrorMessage = "Data length error";
                return false;
            }
            else
            {
                return true;
            }
        }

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

        private void ReadAllStatus()
        {
            SendCommand(READ_ALL, null);

            string response = ReceiveResponse();
            if (CheckData(response))
            {
                string[] status = response.Split(',');

                if (status.Length < 9)
                {
                    return;
                }

                ProcessInfo info;
                info.timestamp = lTimeStamp;
                info.gas1Flow = double.Parse(status[0]);
                info.gas2Flow = double.Parse(status[1]);
#if RF
                info.beamCurrent = double.Parse(status[4]);
                info.beamVoltage = double.Parse(status[5]);
                info.acceleratorCurrent = double.Parse(status[6]);
                info.acceleratorVoltage = double.Parse(status[7]);
                info.rfPower = int.Parse(status[8]);
                info.emissionCurrent = double.Parse(status[9]);
                info.emissionVoltage = double.Parse(status[10]);
                info.dischargeCurrent = double.Parse(status[11]);
#endif

#if END_HALL
                info.dischargeVoltage = double.Parse(status[4]);
                info.dischargeCurrent = double.Parse(status[5]);
                info.emissionCurrent = double.Parse(status[6]);
                info.filamentVoltage = double.Parse(status[7]);
                info.filamentCurrent = double.Parse(status[8]);
#endif

                if (CheckProcessInfo(info))
                {
                    dGas1Flow = info.gas1Flow;
                    dGas2Flow = info.gas2Flow;
#if RF
                    dBeamCurrent = info.beamCurrent;
                    dBeamVoltage = info.beamVoltage;
                    dAcceleratorCurrent = info.acceleratorCurrent;
                    dAcceleratorVoltage = info.acceleratorVoltage;
                    iRFPower = info.rfPower;
                    dEmissionCurrent = info.emissionCurrent;
                    dEmissionVoltage = info.emissionVoltage;
                    dDischargeCurrent = info.dischargeCurrent;
#endif

#if END_HALL
                    dDischargeVoltage = info.dischargeVoltage;
                    dDischargeCurrent = info.dischargeCurrent;
                    dEmissionCurrent = info.emissionCurrent;
                    dFilamentCurrent = info.filamentCurrent;
                    dFilamentVoltage = info.filamentVoltage;
#endif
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

        public override string GetAllStatus()
        {
            string status = string.Empty;
            if (ProcessInfoList.Count > 0)
            {
                ProcessInfo info = ProcessInfoList.First.Value;
                status = info.gas1Flow + "," + info.gas2Flow + ","
#if RF
                    + info.beamCurrent + "," + info.beamVoltage + ","
                    + info.acceleratorCurrent + "," + info.acceleratorVoltage + ","
                    + info.rfPower + ","
                    + info.emissionCurrent + "," + info.emissionVoltage + ","
                    + info.dischargeCurrent;
#endif

#if END_HALL
                    +info.dischargeCurrent + "," + info.dischargeVoltage + ","
                    +info.emissionCurrent + ","
                    +info.filamentCurrent + "," + info.filamentVoltage;
#endif
            }

            return status;
        }

        protected override void SetBeam(int onoff)
        {
            if (onoff == 1)
            {
                SetOutput("1");
            }
            else if (onoff == 0)
            {
                SetOutput("0");
            }
        }

        public void SetComPort(string state)
        {
            SetCommand(SET_COMPORT, state, PRIORITY_HIGH);
        }

        public string GetComPort()
        {
            long id = SetCommand(GET_COMPORT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void Reset()
        {
            SetCommand(RESET, null, PRIORITY_HIGH);
        }

        public void SelfTest()
        {
            SetCommand(SELF_TEST, null, PRIORITY_HIGH);
        }

        public void SetOutput(string state)
        {
            SetCommand(SET_OUTPUT, state, PRIORITY_HIGH);
        }

        public string GetOutput()
        {
            long id = SetCommand(GET_OUTPUT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetMode(string mode)
        {
            SetCommand(SET_MODE, mode, PRIORITY_HIGH);
        }

        public string GetMode()
        {
            long id = SetCommand(GET_MODE, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public string GetBeam()
        {
            long id = SetCommand(GET_BEAM, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetActiveProgram(string program)
        {
            SetCommand(SET_ACTIVE_PROGRAM, program, PRIORITY_HIGH);
        }

        public string GetActiveProgram()
        {
            long id = SetCommand(GET_ACTIVE_PROGRAM, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetGas1Flow(string flow)
        {
            if (VCUtils.IsValidNumber(flow, 0, GAS1_FLOW_LIMIT))
            {
                SetCommand(ActiveProgram + SET_GAS1, flow, PRIORITY_HIGH);
            }
        }

        public string GetGas1FlowTarget()
        {
            long id = SetCommand(ActiveProgram + GET_GAS1, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetGas2Flow(string flow)
        {
            if (VCUtils.IsValidNumber(flow, 0, GAS2_FLOW_LIMIT))
            {
                SetCommand(ActiveProgram + SET_GAS2, flow, PRIORITY_HIGH);
            }
        }

        public string GetGas2FlowTarget()
        {
            long id = SetCommand(ActiveProgram + GET_GAS2, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetGas3Flow(string flow)
        {
            if (VCUtils.IsValidNumber(flow, 0, GAS3_FLOW_LIMIT))
            {
                SetCommand(ActiveProgram + SET_GAS3, flow, PRIORITY_HIGH);
            }
        }

        public string GetGas3FlowTarget()
        {
            long id = SetCommand(ActiveProgram + GET_GAS3, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetGas4Flow(string flow)
        {
            if (VCUtils.IsValidNumber(flow, 0, GAS4_FLOW_LIMIT))
            {
                SetCommand(ActiveProgram + SET_GAS4, flow, PRIORITY_HIGH);
            }
        }

        public string GetGas4FlowTarget()
        {
            long id = SetCommand(ActiveProgram + GET_GAS4, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

#if RF
        public void SetBeamCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, BEAM_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_BEAM_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetBeamCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_BEAM_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetBeamVoltage(string voltage)
        {
            if (VCUtils.IsValidNumber(voltage, 0, BEAM_VOLTAGE_LIMIT))
            {
                SetCommand(ActiveProgram + SET_BEAM_VOLTAGE, voltage, PRIORITY_HIGH);
            }
        }

        public string GetBeamVoltageTarget()
        {
            long id = SetCommand(ActiveProgram + GET_BEAM_VOLTAGE, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetAcceleratorCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, ACCELERATOR_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_ACCELERATOR_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetAcceleratorCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_ACCELERATOR_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetAcceleratorVoltage(string voltage)
        {
            if (VCUtils.IsValidNumber(voltage, 0, ACCELERATOR_VOLTAGE_LIMIT))
            {
                SetCommand(ActiveProgram + SET_ACCELERATOR_VOLTAGE, voltage, PRIORITY_HIGH);
            }
        }

        public string GetAcceleratorVoltageTarget()
        {
            long id = SetCommand(ActiveProgram + GET_ACCELERATOR_VOLTAGE, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetRFPower(string power)
        {
            if (VCUtils.IsValidInteger(power, 0, RF_POWER_LIMIT))
            {
                SetCommand(ActiveProgram + SET_RFPOWER, power, PRIORITY_HIGH);
            }
        }

        public string GetRFPowerTarget()
        {
            long id = SetCommand(ActiveProgram + GET_RFPOWER, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetEmissionCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, EMISSION_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_EMISSION_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetEmissionCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_EMISSION_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetEmissionVoltage(string voltage)
        {
            if (VCUtils.IsValidNumber(voltage, 0, EMISSION_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_EMISSION_VOLTAGE, voltage, PRIORITY_HIGH);
            }
        }

        public string GetEmissionVoltageTarget()
        {
            long id = SetCommand(ActiveProgram + GET_EMISSION_VOLTAGE, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetDischargeCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, DISCHARGE_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_DISCHARGE_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetDischargeCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_DISCHARGE_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }
#endif

#if END_HALL
        public void SetDischargeCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, DISCHARGE_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_DISCHARGE_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetDischargeCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_DISCHARGE_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetDischargeVoltage(string voltage)
        {
            if (VCUtils.IsValidNumber(voltage, 0, DISCHARGE_VOLTAGE_LIMIT))
            {
                SetCommand(ActiveProgram + SET_DISCHARGE_VOLTAGE, voltage, PRIORITY_HIGH);
            }
        }

        public string GetDischargeVoltageTarget()
        {
            long id = SetCommand(ActiveProgram + GET_DISCHARGE_VOLTAGE, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }

        public void SetEmissionCurrent(string current)
        {
            if (VCUtils.IsValidNumber(current, 0, EMISSION_CURRENT_LIMIT))
            {
                SetCommand(ActiveProgram + SET_EMISSION_CURRENT, current, PRIORITY_HIGH);
            }
        }

        public string GetEmissionCurrentTarget()
        {
            long id = SetCommand(ActiveProgram + GET_EMISSION_CURRENT, null, PRIORITY_NORMAL);
            return GetResponse(id);
        }
#endif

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
            if (parameters.Length == 12)
            {
                dGas1FlowTarget = parameters[0];
                dGas2FlowTarget = parameters[1];
                dGas3FlowTarget = parameters[2];
                dGas4FlowTarget = parameters[3];
#if RF
                dBeamCurrentTarget = parameters[4];
                dBeamVoltageTarget = parameters[5];
                dAcceleratorCurrentTarget = parameters[6];
                dAcceleratorVoltageTarget = parameters[7];
                iRFPowerTarget = (int)parameters[8];
                dEmissionCurrentTarget = parameters[9];
                dEmissionVoltageTarget = parameters[10];
                dDischargeCurrentTarget = parameters[11];
#endif

#if END_HALL
                dDischargeVoltageTarget = parameters[4];
                dDischargeCurrentTarget = parameters[5];
                dEmissionCurrentTarget = parameters[6];
#endif

                SetGas1Flow(dGas1FlowTarget.ToString());
                SetGas2Flow(dGas2FlowTarget.ToString());
                SetGas3Flow(dGas3FlowTarget.ToString());
                SetGas4Flow(dGas4FlowTarget.ToString());
#if RF
                SetBeamCurrent(dBeamCurrentTarget.ToString());
                SetBeamVoltage(dBeamVoltageTarget.ToString());
                SetAcceleratorCurrent(dAcceleratorCurrentTarget.ToString());
                SetAcceleratorVoltage(dAcceleratorVoltageTarget.ToString());
                SetRFPower(iRFPowerTarget.ToString());
                SetEmissionCurrent(dEmissionCurrentTarget.ToString());
                SetEmissionVoltage(dEmissionVoltageTarget.ToString());
                SetDischargeCurrent(dDischargeCurrentTarget.ToString());
#endif

#if END_HALL
                SetDischargeVoltage(dDischargeVoltageTarget.ToString());
                SetDischargeCurrent(dDischargeCurrentTarget.ToString());
                SetEmissionCurrent(dEmissionCurrentTarget.ToString());
#endif
            }
        }

        public override IonSrcErrorCode GetErrorCode()
        {
            return ErrorCode;
        }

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

        private void ReadTargetState()
        {
            long id = SetCommand(ActiveProgram + GET_ALL, null, PRIORITY_NORMAL);
            string target = GetResponse(id);
            if (target != null)
            {
                string[] tokens = target.Split(',');
                if (tokens.Length < 12)
                {
                    return;
                }

                double.TryParse(tokens[0], out dGas1FlowTarget);
                double.TryParse(tokens[1], out dGas2FlowTarget);
                double.TryParse(tokens[2], out dGas3FlowTarget);
                double.TryParse(tokens[3], out dGas4FlowTarget);
#if RF
                double.TryParse(tokens[4], out dBeamCurrentTarget);
                double.TryParse(tokens[5], out dBeamVoltageTarget);
                double.TryParse(tokens[6], out dAcceleratorCurrentTarget);
                double.TryParse(tokens[7], out dAcceleratorVoltageTarget);
                int.TryParse(tokens[8], out iRFPowerTarget);
                double.TryParse(tokens[9], out dEmissionCurrentTarget);
                double.TryParse(tokens[10], out dEmissionVoltageTarget);
                double.TryParse(tokens[11], out dDischargeCurrentTarget);
#endif

#if END_HALL
                double.TryParse(tokens[4], out dDischargeVoltageTarget);
                double.TryParse(tokens[5], out dDischargeCurrentTarget);
                double.TryParse(tokens[6], out dEmissionCurrentTarget);
#endif
            }
        }
    }
}
