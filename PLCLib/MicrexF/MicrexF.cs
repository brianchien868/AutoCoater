using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using System.IO.Ports;
using System.Threading;

using CoaterLib;

namespace PLCLib
{
    /// <summary>
    /// Represents a MicrexF device.
    /// </summary>
    public class MicrexF : PLCContext, IMicrexF
    {
        //private static readonly char VALUE_DELIMITER = ',';   // value1,value2,value3...
        //private static readonly char MEMORY_DELIMITER = '.';   // type.address.length

        private const int PRIORITY_HIGH = 1;
        private const int PRIORITY_NORMAL = 2;
        private const int PRIORITY_LOW = 3;
        private const int PLC_TIMER_INTERVAL = 250;
        private const int WAIT_INTERVAL = 50;   // time to wait before next try
        private const int MAX_TRY_TIMES = 5;   // max try times for reading response
        private const int READ_ALL_INTERVAL = 250;
        private const int MAX_PROCESS_INFO = 5;
        private const string READ_ALL_ADDRESS = "2.600.1";

        private const string WRITE_COMMAND = ":0100000E08";
        private const string READ_COMMAND = ":0000000E04";
        private const string COMMAND_MEMORY = "000400";
        private const byte CR = 0x0D;
        private const byte LF = 0x0A;
        
        private MicrexFSP ComPort;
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
            internal double heaterTemp;
            internal double chamberGasFlow;
        }

        private PriorityQueue<CommandInfo> CommandQueue;   // internal command queue, sorted by priority
        private Dictionary<long, byte[]> ResponseMap;   // responses for individual commands
        private LinkedList<ProcessInfo> ProcessInfoList;   // status infos
        //private Dictionary<string, string> AddressMap;   // command - address mapping
        private Dictionary<string, string> ConfigMap;
        private List<string> EGunData;
        
        // Comparer for CmdQueue.
        private class PriorityComparer : Comparer<CommandInfo>
        {
            public override int Compare(CommandInfo cmd1, CommandInfo cmd2)
            {
                return cmd1.priority - cmd2.priority;
            }
        }

        /// <summary>
        /// Initializes a new instance of the MicrexF class.
        /// </summary>
        /// <param name="configFile">The config file to read.</param>
        /// <param name="delimiter">The delimiter that separates key-value pairs.</param>
        public MicrexF(string configFile, string delimiter)
        {
            CommandQueue = new PriorityQueue<CommandInfo>(new PriorityComparer());
            ResponseMap = new Dictionary<long, byte[]>();
            ProcessInfoList = new LinkedList<ProcessInfo>();
            //AddressMap = new Dictionary<string, string>();
            ConfigMap = new Dictionary<string, string>();

            PLCStopwatch = new System.Diagnostics.Stopwatch();
            //PLCTimer = new System.Timers.Timer(PLC_TIMER_INTERVAL);
            //PLCTimer.Elapsed += PLCTimerHandler;

            ReadConfigFile(configFile, delimiter);
            CurrentState = PLCState.Close;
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

                // Read EGun data.
                //  index:      0   1   2   3   4   5   6   7   8   9  10  11  12        13     14   15      16      17
                // column: DataNo TR1 TS1 TR2 TS2 TR3 TS3 PW1 PW2 PW3 SC1 SC2 SC3 ShutterNo Masker Rate Density ZFactor
                string value = string.Empty;
                int total = 0;
                if (ConfigMap.TryGetValue("TotalEGun", out value) && int.TryParse(value, out total))
                {
                    EGunData = new List<string>(total + 1);
                    for (int i = 0; i < total + 1; i++)
                    {
                        EGunData.Add(string.Empty);
                    }
                    foreach (KeyValuePair<string, string> pair in ConfigMap)
                    {
                        if (pair.Key.StartsWith("EGun"))
                        {
                            string[] tokens = pair.Value.Split(' ');
                            int index = 0;
                            if (int.TryParse(tokens[0], out index))
                            {
                                EGunData[index] = pair.Value;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MicrexF -> ReadConfigFile(): " + ex.ToString(), DeviceType.PLC);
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

        //private void PLCTimerHandler(Object source, System.Timers.ElapsedEventArgs e)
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

        // Shut off PLCTimer.
        //private void StopPLCTimer()
        //{
        //    PLCTimer.Stop();
        //    // Set iSyncPoint to -1 only if it is currently 0, which means no event handler running.
        //    while (Interlocked.CompareExchange(ref iSyncPoint, -1, 0) != 0)
        //    {
        //        Thread.Sleep(WAIT_INTERVAL);
        //    }
        //}

        /// <summary>
        /// Determines whether the connection port is open.
        /// </summary>
        public override bool IsPLCOpen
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
        /// Opens a new MicrexF connection.
        /// </summary>
        public override void Open()
        {
            if (IsPLCOpen)
            {
                return;
            }

            string spMode = string.Empty;
            string portName = string.Empty;
            string baudRate = string.Empty;
            string readTimeout = string.Empty;
            string writeTimeout = string.Empty;

            int iValue;
            if (ConfigMap.TryGetValue("SPMode", out spMode))
            {
                ComPort = new MicrexFSP(spMode);
            }
            else
            {
                ComPort = new MicrexFSP(ConnectionMode.Simulation);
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

            try
            {
                ComPort.Handshake = Handshake.None;
                ComPort.Parity = Parity.Even;
                ComPort.DataBits = 8;
                ComPort.StopBits = StopBits.One;
                
                ComPort.Open();
                ComPort.Flush();

                ErrorCode = PLCErrorCode.None;
                ErrorMessage = string.Empty;
                //iSyncPoint = 0;
                PLCStopwatch.Start();
                //PLCTimer.Start();
                PLCTimerID = TimerManager.AddTimer("MicrexF", PLC_TIMER_INTERVAL, DoProcess);
                TimerManager.StartTimer(PLCTimerID);
            }
            catch (Exception ex)
            {
                ErrorCode = PLCErrorCode.ConnectError;
                ErrorMessage = ex.Message;
                Alarm();
                Close();
                VCUtils.Log("MicrexF -> Open(): " + ex.ToString(), DeviceType.PLC);
            }
        }

        /// <summary>
        /// Closes the connection.
        /// </summary>
        public override void Close()
        {
            //if (PLCTimer.Enabled)
            //{
            //    // Shut off PLCTimer.
            //    Thread t = new Thread(StopPLCTimer);
            //    t.Start();
            //    // Wait until the control thread is done.
            //    t.Join();
            //}
            TimerManager.StopTimer(PLCTimerID);
            TimerManager.RemoveTimer(PLCTimerID);
            PLCStopwatch.Reset();

            CommandQueue.Clear();
            ResponseMap.Clear();
            ProcessInfoList.Clear();
            //AddressMap.Clear();

            if (IsPLCOpen)
            {
                ComPort.Flush();
                ComPort.Close();
            }
        }

        public override void Pump()
        {
            SetCommand("Write", "2.400.1", "24", PRIORITY_HIGH);
        }

        public override void Vent()
        {
            //SetCommand("Write", "2.400.1", "23", PRIORITY_WRITE);
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "01000000", PRIORITY_HIGH);
        }

        //protected override void StartEGun(int gun)
        //{
        //    EGunPowerOn();
        //    Thread.Sleep(4000);
        //    if (gun == 1)
        //    {
        //        Gun1ACCOn();
        //        Thread.Sleep(2000);
        //        Gun1FILOn();
        //    }
        //    else if (gun == 2)
        //    {
        //        Gun2ACCOn();
        //        Thread.Sleep(2000);
        //        Gun2FILOn();
        //    }
        //}

        public override void SetEGunPower(int gun, double power)
        {
            if (gun == 1)
            {
                SetGun1Power(power);
            }
            else if (gun == 2)
            {
                SetGun2Power(power);
            }
        }

        //protected override void StopEGun(int gun)
        //{
        //    if (gun == 1)
        //    {
        //        Gun1Off();
        //    }
        //    else if (gun == 2)
        //    {
        //        Gun2Off();
        //    }
        //    Thread.Sleep(2000);
        //    EGunPowerOff();
        //}

        public override void UpdatePLCParameters(double[] parameters)
        {
            throw new NotImplementedException();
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
            if (command != READ_COMMAND && command != WRITE_COMMAND)
            {
                return -1;
            }

            if (memory == null || !memory.EndsWith(COMMAND_MEMORY))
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

        // Do main process.
        private void DoProcess()
        {
            // Increase lTimeStamp every PROCESS_INFO_INTERVAL milliseconds.
            lTimeStamp = PLCStopwatch.ElapsedMilliseconds / READ_ALL_INTERVAL;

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
                //ReadAllStatus();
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
                ResponseMap.Add(id, response);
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
                ComPort.DiscardInBuffer();
                ComPort.DiscardOutBuffer();

                //byte[] unicodeBytes = null;
                byte[] commandBytes = null;
                byte[] memoryBytes = null;
                byte[] valueBytes = null;
                byte[] packet = null;
                int length = 0;

                length = int.Parse(command.Substring(9, 2));
                packet = new byte[13 + length * 2];

                //unicodeBytes = Encoding.Unicode.GetBytes(command);
                //commandBytes = Encoding.Convert(Encoding.Unicode, Encoding.ASCII, unicodeBytes);
                commandBytes = Encoding.ASCII.GetBytes(command);
                Buffer.BlockCopy(commandBytes, 0, packet, 0, commandBytes.Length);

                //unicodeBytes = Encoding.Unicode.GetBytes(memory);
                //memoryBytes = Encoding.Convert(Encoding.Unicode, Encoding.ASCII, unicodeBytes);
                memoryBytes = Encoding.ASCII.GetBytes(memory);
                Buffer.BlockCopy(memoryBytes, 0, packet, commandBytes.Length, memoryBytes.Length);

                //unicodeBytes = Encoding.Unicode.GetBytes(value);
                //valueBytes = Encoding.Convert(Encoding.Unicode, Encoding.ASCII, unicodeBytes);
                valueBytes = Encoding.ASCII.GetBytes(value);
                Buffer.BlockCopy(valueBytes, 0, packet, commandBytes.Length + memoryBytes.Length, valueBytes.Length); 

                packet[packet.Length - 2] = CR;
                packet[packet.Length - 1] = LF;
                
                ComPort.Write(packet, 0, packet.Length);
            }
            catch (Exception ex)
            {
                ErrorCode = PLCErrorCode.SendError;
                ErrorMessage = ex.Message;
                Alarm();
                VCUtils.Log("MicrexF -> SendCommand(): " + ex.ToString(), DeviceType.PLC);
            }
        }

        private byte[] ReceiveResponse()
        {
            byte[] command = new byte[11];
            byte[] packet = null;
            int count = 0;
            int bytesRead = 0;

            try
            {
                int value = 0;
                while (bytesRead < 11 && count < MAX_TRY_TIMES)
                {
                    value = ComPort.ReadByte();
                    if (value != -1)
                    {
                        command[bytesRead++] = (byte)value;
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(WAIT_INTERVAL);
                        count++;
                    }
                }
                if (count == MAX_TRY_TIMES)
                {
                    return null;
                }

                int length = int.Parse(BitConverter.ToString(command, 9, 2));
                packet = new byte[13 + length * 2];
                Buffer.BlockCopy(command, 0, packet, 0, command.Length);
                while (bytesRead < packet.Length && count < MAX_TRY_TIMES)
                {
                    value = ComPort.ReadByte();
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
                VCUtils.Log("MicrexF -> ReceiveResponse(): " + ex.ToString(), DeviceType.PLC);
            }

            return null;
        }

        private bool CheckData(byte[] data)
        {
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

            int count = 0;
            byte[] response = null;
            while (!ResponseMap.ContainsKey(id) && count < MAX_TRY_TIMES)
            {
                Thread.Sleep(WAIT_INTERVAL);
                count++;
            }
            if (ResponseMap.ContainsKey(id))
            {
                if (ResponseMap[id][13] == 0 && ResponseMap[id][14] == 0)   // read command
                {
                    response = new byte[(ResponseMap[id][24] * 256 + ResponseMap[id][23]) * 2];
                    Buffer.BlockCopy(ResponseMap[id], 25, response, 0, response.Length);
                }
                else if (ResponseMap[id][13] == 1 && ResponseMap[id][14] == 0)   // write command
                {
                    response = new byte[] { ResponseMap[id][3] };
                }
                ResponseMap.Remove(id);
            }
            else
            {
                return null;
            }

            string value = string.Empty;
            if (response.Length == 2)   // read command
            {
                value += BitConverter.ToUInt16(response, 0).ToString();
            }
            else if (response.Length >= 2)   // read command
            {
                for (int i = 0; i < response.Length; i += 2)
                {
                    value += BitConverter.ToUInt16(response, i).ToString();
                    if (i % 20 != 18)
                    {
                        value += ",";
                    }
                    else
                    {
                        value += (";" + Environment.NewLine);
                    }
                }
            }
            else if (response.Length == 1)   // write command
            {
                value = BitConverter.ToString(response);
            }

            return value;
        }

        // Read process info.
        private void ReadAllStatus()
        {
            SendCommand(READ_COMMAND, READ_ALL_ADDRESS, null);

            byte[] response = ReceiveResponse();
            if (CheckData(response))
            {
                byte[] status = new byte[(response[24] * 256 + response[23]) * 2];
                Buffer.BlockCopy(response, 25, status, 0, status.Length);
                ProcessInfo info;
                info.timestamp = lTimeStamp;
                info.chamberVacuum = BitConverter.ToUInt16(status, 0);
                info.heaterTemp = BitConverter.ToUInt16(status, 0);
                info.chamberGasFlow = BitConverter.ToUInt16(status, 0);
                if (CheckProcessInfo(info))
                {
                    ProcessInfoList.AddFirst(info);
                    //if (ProcessInfoList.Count > MAX_PROCESS_INFO)
                    //{
                    //    ProcessInfoList.RemoveLast();
                    //}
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

        private bool CheckProcessInfo(ProcessInfo newInfo)
        {
            // TODO
            return true;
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
                status = info.chamberVacuum + "," + info.heaterTemp + "," + info.chamberGasFlow;
            }

            return status;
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

        public override double GetChamberVacuum()
        {
            long id = SetCommand(READ_COMMAND, "1E" + COMMAND_MEMORY, null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetPolycoldTemp()
        {
            long id = SetCommand("Read", "2.220.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetHeaterTemp()
        {
            long id = SetCommand("Read", "2.223.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetRotateSpeed()
        {
            long id = SetCommand("Read", "2.221.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetChamberGasFlow()
        {
            long id = SetCommand("Read", "2.225.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetO2Flow()
        {
            long id = SetCommand("Read", "2.226.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetArFlow()
        {
            long id = SetCommand("Read", "2.227.1", null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id)) / 10.0;
        }

        public override double GetEGunEmiCurrent(int gun)
        {
            throw new NotImplementedException();
        }

        public override double GetGun1EmiCurrent()
        {
            long id = SetCommand("Read", "2.237.1", null, PRIORITY_NORMAL);
            return Convert.ToInt16(GetResponse(id), 16);
        }

        public override double GetGun2EmiCurrent()
        {
            long id = SetCommand("Read", "2.238.1", null, PRIORITY_NORMAL);
            return Convert.ToInt16(GetResponse(id), 16);
        }

        public override int GetPumpTime()
        {
            long id = SetCommand(READ_COMMAND, "2A" + COMMAND_MEMORY, null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id));
        }

        public override int GetCruciblePosition(int gun)
        {
            throw new NotImplementedException();
        }

        public override int GetCrucible1Position()
        {
            long id = SetCommand(READ_COMMAND, "39" + COMMAND_MEMORY, null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id));
        }

        public override int GetCrucible2Position()
        {
            long id = SetCommand(READ_COMMAND, "3F" + COMMAND_MEMORY, null, PRIORITY_NORMAL);
            return int.Parse(GetResponse(id));
        }
        public override double GetBiasVoltage() //20240411 temp added by chiao to skip the override error
        {
            throw new NotImplementedException();

        }
        public override double GetBiasCurrent() //20240411 temp added by chiao to skip the override error
        {
            throw new NotImplementedException();

        }
        public override double GetBiasPower() //20240411 temp added by chiao to skip the override error
        {
            throw new NotImplementedException();

        }
        public override void SetChamberGasFlow(double flow)
        {
            SetCommand("Write", "2.300.1", ((int)flow).ToString(), PRIORITY_HIGH);
        }

        //public void SetO2Flow(double flow)
        //{
        //    SetCommand("Write", "2.301.1", ((int)flow).ToString(), PRIORITY_HIGH);
        //}

        //public void SetArFlow(double flow)
        //{
        //    SetCommand("Write", "2.302.1", ((int)flow).ToString(), PRIORITY_HIGH);
        //}

        //public override void SetGunPower(int gun, double power)
        //{
        //    switch (gun)
        //    {
        //        case 0:
        //            break;
        //        case 1:
        //            SetGun1Power(power);
        //            break;
        //        case 2:
        //            SetGun2Power(power);
        //            break;
        //        case 3:
        //        case 4:
        //        case 5:
        //        case 6:
        //            SetBoatPower(power);
        //            break;
        //    }
        //}

        public override void SetBoatPower(double power)
        {
            power *= 800.0;
            SetCommand("Write", "4.404.1", ((int)-power).ToString(), PRIORITY_HIGH);
        }

        //20240411 temp added by chiao to skip the override error
        public override void SetBiasVoltage(double voltage)
        {
            throw new NotImplementedException();
        }
        //public override void SetBiasCurrent(double current)
        //{
        //    throw new NotImplementedException();
        //}
        //public override void SetBiasPower(double power)
        //{
        //    throw new NotImplementedException();
        //}
        public override void BiasOn()
        {
            throw new NotImplementedException();

        }
        public override void BiasOff()
        {
            throw new NotImplementedException();
        }
        //

        public override void SetEGunSweep(int gun, int sweep)
        {
            throw new NotImplementedException();
        }

        public override void SetGun1Sweep(int sweep)
        {
            SetCommand("Write", "4.401.1", ((int)sweep).ToString(), PRIORITY_HIGH);
        }

        public override void SetGun2Sweep(int sweep)
        {
            SetCommand("Write", "4.401.1", ((int)sweep).ToString(), PRIORITY_HIGH);
        }

        public override void SetGun1Power(double power)
        {
            power *= 800.0;
            SetCommand("Write", "2.304.1", ((int)-power).ToString(), PRIORITY_HIGH);
        }

        public override void SetGun2Power(double power)
        {
            power *= 800.0;
            SetCommand("Write", "4.380.1", ((int)-power).ToString(), PRIORITY_HIGH);
        }

        public override void SetCruciblePosition(int gun, int position)
        {
            throw new NotImplementedException();
        }

        public override void SetCrucible1Position(int position)
        {
            SetCommand("Write", "4.101.1", position.ToString(), PRIORITY_HIGH);
        }

        public override void SetCrucible2Position(int position)
        {
            SetCommand("Write", "4.102.1", position.ToString(), PRIORITY_HIGH);
        }
        public override void SetPlcAlarm(int code)
        {
            //
        }
        public override void SetConnChecktime(int sec)
        {
            //
        }
        public override void ProcOn()
        {
            //
        }

        public override void ProcOff()
        {
            //
        }
        public override void ConnSignalOn()
        {
            //
        }
        public override void ConnSignalOff()
        {
            //
        }
        public override void EGunPowerOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "18000000", PRIORITY_HIGH);
        }

        public override void EGunPowerOff()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "19000000", PRIORITY_HIGH);
        }

        public override void EGunACCOn(int gun)
        {
            throw new NotImplementedException();
        }

        public override void EGunFILOn(int gun)
        {
            throw new NotImplementedException();
        }

        public override void EGunOff(int gun)
        {
            throw new NotImplementedException();
        }

        public override void Gun1ACCOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "12000000", PRIORITY_HIGH);
        }

        public override void Gun1FILOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "13000000", PRIORITY_HIGH);
        }

        public override void Gun1Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "14000000", PRIORITY_HIGH);
        }

        public override void Gun2ACCOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "15000000", PRIORITY_HIGH);
        }

        public override void Gun2FILOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "16000000", PRIORITY_HIGH);
        }

        public override void Gun2Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "17000000", PRIORITY_HIGH);
        }

        public override void BoatS1On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "24000000", PRIORITY_HIGH);
        }

        public override void BoatS1Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "25000000", PRIORITY_HIGH);
        }

        public override void BoatS2On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "26000000", PRIORITY_HIGH);
        }

        public override void BoatS2Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "27000000", PRIORITY_HIGH);
        }

        public override void BoatS3On()
        {
            //SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "26000000", PRIORITY_HIGH);
        }

        public override void BoatS3Off()
        {
            //SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "27000000", PRIORITY_HIGH);
        }

        public override void BoatS4On()
        {
            //SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "26000000", PRIORITY_HIGH);
        }

        public override void BoatS4Off()
        {
            //SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "27000000", PRIORITY_HIGH);
        }

        public override void ShutterOpen(int shutter)
        {
            throw new NotImplementedException();
        }

        public override void ShutterClose(int shutter)
        {
            throw new NotImplementedException();
        }

        public override void Shutter1On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "06000000", PRIORITY_HIGH);
        }

        public override void Shutter1Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "07000000", PRIORITY_HIGH);
        }

        public override void Shutter2On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "08000000", PRIORITY_HIGH);
        }

        public override void Shutter2Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "09000000", PRIORITY_HIGH);
        }

        public override void Shutter3On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "28000000", PRIORITY_HIGH);
        }

        public override void Shutter3Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "29000000", PRIORITY_HIGH);
        }

        public override void Shutter4On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "04000000", PRIORITY_HIGH);
        }

        public override void Shutter4Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "05000000", PRIORITY_HIGH);
        }

        public override void ChamberGasOn(int channel)
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "10000000", PRIORITY_HIGH);
        }

        public override void ChamberGasOff(int channel)
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "11000000", PRIORITY_HIGH);
        }

        public override void IonSrcGasOn()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "02000000", PRIORITY_HIGH);
        }

        public override void IonSrcGasOff()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "03000000", PRIORITY_HIGH);
        }

        public override void Masker1On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "20000000", PRIORITY_HIGH);
        }

        public override void Masker1Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "21000000", PRIORITY_HIGH);
        }

        public override void Masker2On()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "22000000", PRIORITY_HIGH);
        }

        public override void Masker2Off()
        {
            SetCommand(WRITE_COMMAND, "20" + COMMAND_MEMORY, "23000000", PRIORITY_HIGH);
        }
    }
}
