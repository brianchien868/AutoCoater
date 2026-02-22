using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading;
using System.IO;

using CoaterLib;
using PLCLib;
using XtalLib;
using IonSrcLib;

namespace AutoCoater
{
    public static class ProcessStepExtension
    {
        public static string GetStepName(this ProcessStep step)
        {
            switch (step)
            {
                case ProcessStep.InitialStep:
                    return "Initialize Process";
                case ProcessStep.CheckPumpTime:
                    return "Check Pump Time";
                case ProcessStep.CheckVacuum:
                    return "Check Vacuum";
                case ProcessStep.OpenO2Valve:
                    return "Open O2 Valve";
                case ProcessStep.EGunPowerOn:
                    return "Power On EGun";
                case ProcessStep.ControlCrucible:
                    return "Control Crucible";
                case ProcessStep.ControlMasker:
                    return "Control Masker";
                case ProcessStep.ControlXtal:
                    return "Control Xtal";
                case ProcessStep.O2PreSend:
                    return "PreSend O2";
                case ProcessStep.CheckEnvironment:
                    return "Check Environment";
                case ProcessStep.ControlGas:
                    return "Control Gas";
                case ProcessStep.ControlIonSrc:
                    return "Control IonSrc";
                case ProcessStep.CheckCrucible:
                    return "Check Crucible";
                case ProcessStep.ControlEGun:
                    return "Control EGun";
                case ProcessStep.InitXtal:
                    return "Initialize Xtal";
                case ProcessStep.OpenShutter:
                    return "Open Shutter";
                case ProcessStep.PreDepositFinalStep:
                    return "Start Deposit";
                case ProcessStep.InDeposit:
                    return "In Deposit";
                case ProcessStep.CloseShutter:
                    return "Close Shutter";
                case ProcessStep.EGunZeroPower:
                    return "Zero EGun Power";
                case ProcessStep.O2ZeroFlow:
                    return "Zero O2 Flow";
                case ProcessStep.FinishLayer:
                    return "Finish Layer";
                case ProcessStep.FinishAllLayer:
                    return "Finish All Layer";
                case ProcessStep.CloseO2Valve:
                    return "Close O2 Valve";
                case ProcessStep.CloseIonSrc:
                    return "Close IonSrc";
                case ProcessStep.CloseEGun:
                    return "Close EGun";
                case ProcessStep.PostDepositFinalStep:
                    return "Process Finished";
                default:
                    return "Unknown Step";
            }
        }
    }

    public enum ProcessState
    {
        Initial,
        Pumping,
        Idle,
        PreDeposit,
        Deposit,
        PostDeposit,
        Venting,
        Paused
    }

    public enum ProcessStep
    {
        InitialStep,
        // PLC
        CheckPumpTime, CheckVacuum,
        OpenO2Valve, EGunPowerOn, ControlCrucible, ControlMasker,
        O2PreSend, CheckEnvironment,
        ControlGas, CheckCrucible,
        ControlEGun,
        // Xtal
        ControlXtal, InitXtal,
        // IonSrc
        ControlIonSrc,

        OpenShutter,

        PreDepositFinalStep,
        
        InDeposit,
        
        CloseShutter, EGunZeroPower, O2ZeroFlow,
        FinishLayer, FinishAllLayer,
        CloseO2Valve, CloseIonSrc, CloseEGun,

        PostDepositFinalStep
    }

    public class DeviceStateEventArgs : EventArgs
    {
        public DeviceStateEventArgs(PLCState plcState, XtalState xtalState, IonSrcState ionsrcState)
        {
            this.PLCState = plcState;
            this.XtalState = xtalState;
            this.IonSrcState = ionsrcState;
        }

        public PLCState PLCState { get; private set; }

        public XtalState XtalState { get; private set; }

        public IonSrcState IonSrcState { get; private set; }
    }

    public class ProcessStateEventArgs : EventArgs
    {
        public ProcessStateEventArgs(ProcessState state)
        {
            this.ProcessState = state;
        }

        public ProcessState ProcessState { get; private set; }
    }

    public class ProcessStepEventArgs : EventArgs
    {
        public ProcessStepEventArgs(ProcessStep step)
        {
            this.ProcessStep = step;
        }

        public ProcessStep ProcessStep { get; private set; }
    }

    public class MainProcess
    {
        public event EventHandler<DeviceStateEventArgs> DeviceStateChange;
        public event EventHandler<ProcessStateEventArgs> ProcessStateChange;
        public event EventHandler<ProcessStepEventArgs> ProcessStepChange;
        
        private static readonly string CONFIG_DELIMITER = "=";
        private static readonly string DATA_DELIMITER = " ";

        private const string PLC_CONFIG_FILE = "PLCConfig.txt";
        private const string XTAL_CONFIG_FILE = "XtalConfig.txt";
        private const string IONSRC_CONFIG_FILE = "IonSrcConfig.txt";
        private const string IONSRC_FILE = "IonSrc.txt";
        private const string EGUN_FILE = "EGun.txt";
        private const string PROCESS_CONFIG_FILE = "Config.txt";
        private const int PROCESS_TIMER_INTERVAL = 250;
        private const int STEP_TIMER_INTERVAL = 250;
        private const int WAIT_INTERVAL = 50;
        //private const int MAX_TRY_TIMES = 5;

        private static readonly ProcessStep[] XTLSteps = {
            ProcessStep.ControlCrucible, ProcessStep.ControlMasker, ProcessStep.ControlXtal,
            ProcessStep.O2PreSend, ProcessStep.CheckEnvironment, ProcessStep.ControlGas,
            ProcessStep.ControlIonSrc, ProcessStep.CheckCrucible, ProcessStep.ControlEGun,
            ProcessStep.InitXtal, ProcessStep.OpenShutter, ProcessStep.PreDepositFinalStep
        };
        private static readonly ProcessStep[] TIMESteps = {
            ProcessStep.ControlCrucible, ProcessStep.ControlMasker, ProcessStep.ControlXtal,
            ProcessStep.O2PreSend, ProcessStep.CheckEnvironment, ProcessStep.ControlGas,
            ProcessStep.ControlIonSrc, ProcessStep.CheckCrucible, ProcessStep.ControlEGun,
            ProcessStep.InitXtal, ProcessStep.OpenShutter, ProcessStep.PreDepositFinalStep
        };
        private static readonly ProcessStep[] S1BOATSteps = {
            ProcessStep.ControlCrucible, ProcessStep.ControlMasker, ProcessStep.ControlXtal,
            ProcessStep.O2PreSend, ProcessStep.CheckEnvironment, ProcessStep.ControlGas,
            ProcessStep.ControlIonSrc, ProcessStep.CheckCrucible, ProcessStep.ControlEGun,
            ProcessStep.InitXtal, ProcessStep.OpenShutter, ProcessStep.PreDepositFinalStep
        };
        private static readonly ProcessStep[] S2BOATSteps = {
            ProcessStep.ControlCrucible, ProcessStep.ControlMasker, ProcessStep.ControlXtal,
            ProcessStep.O2PreSend, ProcessStep.CheckEnvironment, ProcessStep.ControlGas,
            ProcessStep.ControlIonSrc, ProcessStep.CheckCrucible, ProcessStep.ControlEGun,
            ProcessStep.InitXtal, ProcessStep.OpenShutter, ProcessStep.PreDepositFinalStep
        };
        private static readonly ProcessStep[] SOAKSteps = {
            ProcessStep.ControlCrucible, ProcessStep.CheckCrucible, ProcessStep.ControlEGun,
            ProcessStep.PreDepositFinalStep
        };
        private static readonly ProcessStep[] CLEANSteps = {
            ProcessStep.ControlIonSrc, ProcessStep.PreDepositFinalStep
        };
        private ProcessStep[] PreDepositSteps;
        private int StepIndex = 0;

        private MainForm UIForm;
        internal MicrexSX PLC;
        internal XTC3S Xtal;
        internal MarkII IonSrc;

        private System.Timers.Timer ProcessTimer;
        private System.Timers.Timer StepTimer;
        private System.Diagnostics.Stopwatch ProcessStopwatch;
        private System.Diagnostics.Stopwatch DepositStopwatch;
        private int iProcessSyncPoint = 0;
        private int iStepSyncPoint = 0;
        private Dictionary<string, string> ConfigMap;
        private Dictionary<string, string> ProcessMap;
        private string ProcessFile = string.Empty;
        private string DataLogFile = string.Empty;
        private FileStream DataLogFS;
        private StreamWriter DataLogSW;

        private ProcessState ProcessCurrentState = ProcessState.Initial;
        private ProcessStep ProcessCurrentStep = ProcessStep.InitialStep;
        public List<string> StepList { get; private set; }
        private PLCState PLCCurrentState = PLCState.Close;
        private XtalState XtalCurrentState = XtalState.Close;
        private IonSrcState IonSrcCurrentState = IonSrcState.Close;
        
        public int iCurrentPumpTime { get; private set; }
        public double dCurrentVacuum { get; private set; }
        public bool SkipPumpTime { get; set; }
        public bool SkipEGun { get; set; }
        public double dTimeElapsed { get; private set; }
        public double dCurrentPower { get; private set; }
        public double dDepositTime { get; private set; }

        // Process parameters.
        public int iPumpTimeSet { get; private set; }
        public double dStartVacuum { get; private set; }
        public int iXtalLife { get; private set; }
        public double dPolycoldTemp { get; private set; }
        public int iRotateSpeed { get; private set; }
        public int iIonSrcShutterDelay { get; private set; }
        public string VentMode { get; private set; }
        public string VacuumUnit { get; private set; }
        public double dTotalRatio { get; private set; }
        public double dChamberTemp { get; private set; }
        public int iIonSrcDelay { get; private set; }
        public double dO2Increment { get; private set; }

        // Layer parameters.
        public List<string> LayerData { get; private set; }
        public int iTotalLayer { get; private set; }
        public int iCurrentLayer { get; private set; }
        public string Material { get; private set; }
        public double dFinalThickness { get; private set; }
        public double dTooling { get; private set; }
        public string LayerMethod { get; private set; }
        public double dThicknessTolerance { get; private set; }
        public int iMonitorPosition { get; private set; }
        public int iCruciblePosition { get; private set; }
        public int iEGunNo { get; private set; }
        public int iO2Method { get; private set; }
        public double dVacuumSet { get; private set; }
        public double dVacuumWait { get; private set; }
        public int iMaxDepositTime { get; private set; }
        public int iIonSrcNo { get; private set; }

        // EGun parameters.
        public int iTR1 { get; private set; }
        public int iTR2 { get; private set; }
        public int iTR3 { get; private set; }
        public int iTS1 { get; private set; }
        public int iTS2 { get; private set; }
        public int iTS3 { get; private set; }
        public double dPW1 { get; private set; }
        public double dPW2 { get; private set; }
        public double dPW3 { get; private set; }
        public int iSC1 { get; private set; }
        public int iSC2 { get; private set; }
        public int iSC3 { get; private set; }
        public int iEGunShutterNo { get; private set; }
        public int iMasker { get; private set; }
        public double dRate { get; private set; }
        public double dDensity { get; private set; }
        public double dZFactor { get; private set; }

        // IonSrc parameters.
        public int iControlMode { get; private set; }
        public double dArFlow { get; private set; }
        public double dO2Flow { get; private set; }
        public double dEmiCurrent { get; private set; }
        public int iAnodeVoltage { get; private set; }
        public double dAnodeCurrent { get; private set; }
        public int iAdjustTime { get; private set; }
        public int iMasterChannel { get; private set; }
        public int iIonSrcShutterNo { get; private set; }
        public int iBeamOff { get; private set; }

        public MainProcess(MainForm form, string process)
        {
            UIForm = form;
            ProcessFile = process;
            PLC = new MicrexSX(PLC_CONFIG_FILE, EGUN_FILE, CONFIG_DELIMITER);
            PLC.StateChange += HandlePLCStateChange;
            PLC.SetErrorHandler(UIForm.HandleDeviceError);
            Xtal = new XTC3S(XTAL_CONFIG_FILE, CONFIG_DELIMITER);
            Xtal.StateChange += HandleXtalStateChange;
            Xtal.SetErrorHandler(UIForm.HandleDeviceError);
            IonSrc = new MarkII(IONSRC_CONFIG_FILE, CONFIG_DELIMITER);
            IonSrc.StateChange += HandleIonSrcStateChange;
            IonSrc.SetErrorHandler(UIForm.HandleDeviceError);
            ConfigMap = new Dictionary<string, string>();
            ProcessMap = new Dictionary<string, string>();
            StepList = new List<string>();

            ProcessStopwatch = new System.Diagnostics.Stopwatch();
            DepositStopwatch = new System.Diagnostics.Stopwatch();
            ProcessTimer = new System.Timers.Timer(PROCESS_TIMER_INTERVAL);
            ProcessTimer.Elapsed += ProcessTimerHandler;
            ProcessTimer.Start();
            
            ReadConfigFile();
            ReadProcessFile();
        }

        private void ProcessTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (Interlocked.CompareExchange(ref iProcessSyncPoint, 1, 0) != 0)
            {
                return;
            }

            DoProcess();

            if (ProcessCurrentState == ProcessState.Deposit)
            {
                LogData();
            }

            iProcessSyncPoint = 0;
        }

        private void LogData()
        {
            //dDepositTime = DepositStopwatch.ElapsedMilliseconds / 1000.0;
            //DataLogSW.WriteLine(dDepositTime + "\t" + Xtal.GetRate() + "," + Xtal.GetThickness()
            //    + "\t" + PLC.GetAllStatus() + "\t" + IonSrc.GetAllStatus());
            //DataLogSW.Flush();
        }

        // Shut off ProcessTimer.
        private void StopProcessTimer()
        {
            ProcessTimer.Stop();
            // Set iSyncPoint to -1 only if it is currently 0, which means no event handler running.
            while (Interlocked.CompareExchange(ref iProcessSyncPoint, -1, 0) != 0)
            {
                Thread.Sleep(WAIT_INTERVAL);
            }
            VCUtils.CloseLogFile(DeviceType.Data);
        }

        private void StopStepTimer()
        {
            StepTimer.Stop();
            while (Interlocked.CompareExchange(ref iStepSyncPoint, -1, 0) != 0)
            {
                Thread.Sleep(WAIT_INTERVAL);
            }
        }

        // Read process config file.
        private void ReadConfigFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(PROCESS_CONFIG_FILE, FileMode.Open);
                sr = new StreamReader(fs, Encoding.Default);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(CONFIG_DELIMITER.ToCharArray());
                    if (words.Length != 2 || words[0] == string.Empty || words[1] == string.Empty)
                    {
                        continue;
                    }
                    else
                    {
                        ConfigMap.Add(words[0], words[1]);
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MainProcess -> ReadConfigFile(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (sr != null)
                {
                    sr.Close();
                }
                if (fs != null)
                {
                    fs.Close();
                }
            }
        }

        // Read process file.
        private void ReadProcessFile()
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(ProcessFile, FileMode.Open);
                sr = new StreamReader(fs, Encoding.Default);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(CONFIG_DELIMITER.ToCharArray());
                    if (words.Length != 2 || words[0] == string.Empty || words[1] == string.Empty)
                    {
                        continue;
                    }
                    else
                    {
                        ProcessMap.Add(words[0], words[1]);
                    }
                }

                // Read layer data.
                string value = string.Empty;
                if (ProcessMap.TryGetValue("TotalLayers", out value))
                {
                    if (VCUtils.IsValidInteger(value, 0, 0))
                    {
                        iTotalLayer = int.Parse(value);
                    }
                    else
                    {
                        Alarm();
                    }

                    LayerData = new List<string>(iTotalLayer + 1);
                    for (int i = 0; i < iTotalLayer + 1; i++)
                    {
                        LayerData.Add(string.Empty);
                    }
                    foreach (KeyValuePair<string, string> pair in ProcessMap)
                    {
                        if (pair.Key.StartsWith("Layer"))
                        {
                            string[] tokens = pair.Value.Split(DATA_DELIMITER.ToCharArray());
                            LayerData[int.Parse(tokens[0])] = pair.Value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("MainProcess -> ReadProcessFile(): " + ex.ToString(), DeviceType.AutoCoater);
            }
            finally
            {
                if (sr != null)
                {
                    sr.Close();
                }
                if (fs != null)
                {
                    fs.Close();
                }
            }
        }

        public void StartProcess(int startLayer)
        {
            iCurrentLayer = startLayer;
            SetProcessParameters();
            StepList.Clear();
            DateTime now = DateTime.Now;
            string dir = "DataLog\\" + now.ToString("yyyyMMdd");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            DataLogFile = dir + "\\" + now.ToString("yyyyMMdd_HHmmss") + ".log";
            DataLogFS = new FileStream(DataLogFile, FileMode.Create);
            DataLogSW = new StreamWriter(DataLogFS);
            
            if (PLCCurrentState == PLCState.Close)
            {
                PLC.OpenPLC();
            }
            if (XtalCurrentState == XtalState.Close)
            {
                Xtal.OpenXtal();
            }
            if (IonSrcCurrentState == IonSrcState.Close)
            {
                IonSrc.OpenIonSrc();
            }

            //ChangeProcessState(ProcessState.Started);
            ChangeProcessStep(ProcessStep.InitialStep);
        }

        public void PauseProcess()
        {
            if (StepTimer != null && StepTimer.Enabled)
            {
                Thread t = new Thread(StopStepTimer);
                t.Start();
                t.Join();

                ProcessStopwatch.Stop();
            }

            if (ProcessTimer != null && ProcessTimer.Enabled)
            {
                // Shut off ProcessTimer.
                Thread t = new Thread(StopProcessTimer);
                t.Start();
                // Wait until the control thread is done.
                t.Join();
            }
        }

        public void ResumeProcess()
        {
            if (ProcessCurrentStep == ProcessStep.ControlEGun
                && StepTimer != null && StepTimer.Enabled == false)
            {
                ProcessStopwatch.Start();

                iStepSyncPoint = 0;
                StepTimer.Start();
            }

            if (ProcessTimer != null && ProcessTimer.Enabled == false)
            {
                iProcessSyncPoint = 0;
                ProcessTimer.Start();
            }
        }

        public void StopProcess()
        {
            PauseProcess();

            if (ProcessCurrentState == ProcessState.PreDeposit)
            {
                ChangeProcessState(ProcessState.PostDeposit);
                ProcessCurrentStep = ProcessStep.CloseShutter;
            }
            else if (ProcessCurrentState == ProcessState.Deposit)
            {
                Xtal.StopXtal();
                PLC.StopPLC();
                //IonSrc.StopIonSrc();
                ChangeProcessState(ProcessState.PostDeposit);
                ProcessCurrentStep = ProcessStep.CloseShutter;
            }
            iCurrentLayer = iTotalLayer;

            ResumeProcess();
        }

        private void DoProcess()
        {
            if (ProcessCurrentState == ProcessState.Initial)
            {
                ChangeProcessState(ProcessState.PreDeposit);
            }

            if (ProcessCurrentState == ProcessState.PreDeposit)
            {
                if (ProcessCurrentStep == ProcessStep.InDeposit)
                {
                    ChangeProcessState(ProcessState.Deposit);
                }
                else
                {
                    VCUtils.Log(string.Format("PLC:{0} Xtal:{1} IonSrc:{2} -> {3}", PLCCurrentState, XtalCurrentState, IonSrcCurrentState, ProcessCurrentStep.GetStepName()), DeviceType.AutoCoater);
                    DoPreDepositProcess();
                }
            }
            else if (ProcessCurrentState == ProcessState.Deposit)
            {
                if (PLCCurrentState == PLCState.Deposit && XtalCurrentState == XtalState.Deposit)
                {
                    VCUtils.Log(string.Format("PLC:{0} Xtal:{1} IonSrc:{2} -> {3}", PLCCurrentState, XtalCurrentState, IonSrcCurrentState, ProcessCurrentStep.GetStepName()), DeviceType.AutoCoater);
                    DoInDepositProcess();
                }
                else if (PLCCurrentState == PLCState.Deposit && XtalCurrentState == XtalState.Ready
                    && IonSrcCurrentState == IonSrcState.Ready)
                {
                    PLC.StopPLC();
                    ChangeProcessState(ProcessState.PostDeposit);
                    ChangeProcessStep(ProcessStep.CloseShutter);
                }
            }
            else if (ProcessCurrentState == ProcessState.PostDeposit)
            {
                if (PLCCurrentState == PLCState.Idle && XtalCurrentState == XtalState.Ready
                    && IonSrcCurrentState == IonSrcState.Ready)
                {
                    VCUtils.Log(string.Format("PLC:{0} Xtal:{1} IonSrc:{2} -> {3}", PLCCurrentState, XtalCurrentState, IonSrcCurrentState, ProcessCurrentStep.GetStepName()), DeviceType.AutoCoater);
                    DoPostDepositProcess();
                }
            }
        }

        private void DoPreDepositProcess()
        {
            switch (ProcessCurrentStep)
            {
                case ProcessStep.InitialStep:
                    InitProcess();
                    break;
                case ProcessStep.CheckPumpTime:
                    CheckPumpTime();
                    break;
                case ProcessStep.CheckVacuum:
                    CheckVacuum();
                    break;
                case ProcessStep.OpenO2Valve:
                    OpenO2Valve();
                    break;
                case ProcessStep.EGunPowerOn:
                    EGunPowerOn();
                    break;
                case ProcessStep.ControlCrucible:
                    ControlCrucible();
                    break;
                case ProcessStep.ControlMasker:
                    ControlMasker();
                    break;
                case ProcessStep.ControlXtal:
                    ControlXtal();
                    break;
                case ProcessStep.O2PreSend:
                    O2PreSend();
                    break;
                case ProcessStep.CheckEnvironment:
                    CheckEnvironment();
                    break;
                case ProcessStep.ControlGas:
                    ControlGas();
                    break;
                case ProcessStep.ControlIonSrc:
                    ControlIonSrc();
                    break;
                case ProcessStep.CheckCrucible:
                    CheckCrucible();
                    break;
                case ProcessStep.ControlEGun:
                    ControlEGun();
                    break;
                case ProcessStep.InitXtal:
                    InitXtal();
                    break;
                case ProcessStep.OpenShutter:
                    OpenShutter();
                    break;
                case ProcessStep.PreDepositFinalStep:
                    if (StepIndex == 0)
                    {
                        ProcessCurrentStep = ProcessStep.OpenO2Valve;
                    }
                    else
                    {
                        StepIndex = 0;
                        Xtal.StartXtal();
                        PLC.StartPLC();
                        ChangeProcessState(ProcessState.Deposit);
                        ChangeProcessStep(ProcessStep.InDeposit);
                    }
                    break;
            }
        }

        private void InitProcess()
        {
            if (iCurrentLayer <= 0)
            {
                iCurrentLayer = 1;
            }

            //SetProcessParameters();
            SetLayerParameters(iCurrentLayer);
            SetEGunParameters(iEGunNo);
            SetIonSrcParameters(iIonSrcNo);

            switch (LayerMethod)
            {
                case "XTL":
                    PreDepositSteps = XTLSteps;
                    break;
                case "SOAK":
                    PreDepositSteps = SOAKSteps;
                    break;
                case "TIME":
                    PreDepositSteps = TIMESteps;
                    break;
                case "S1BOAT":
                    PreDepositSteps = S1BOATSteps;
                    break;
                case "S2BOAT":
                    PreDepositSteps = S2BOATSteps;
                    break;
            }

            ChangeProcessStep(ProcessStep.CheckPumpTime);
        }

        private void CheckPumpTime()
        {
            if (PLCCurrentState == PLCState.Ready)
            {
                PLC.PLCPump(false);
            }
            else if (PLCCurrentState == PLCState.Pumping)
            {
                iCurrentPumpTime = PLC.GetPumpTime();
                dCurrentVacuum = PLC.GetChamberVacuum();

                if (SkipPumpTime)
                {
                    iPumpTimeSet = 0;
                    PLC.PLCPump(true);
                    ChangeProcessStep(ProcessStep.CheckVacuum);
                    return;
                }
                else
                {
                    PLC.PLCPump(false);
                }
            }

            iCurrentPumpTime = PLC.GetPumpTime();
            if (iCurrentPumpTime >= iPumpTimeSet)
            {
                ChangeProcessStep(ProcessStep.CheckVacuum);
            }
        }

        private void CheckVacuum()
        {
            dCurrentVacuum = PLC.GetChamberVacuum();
            if (dCurrentVacuum <= dStartVacuum)
            {
                ChangeProcessStep(ProcessStep.OpenO2Valve);
            }
        }

        private void OpenO2Valve()
        {
            PLC.ChamberGasOn();

            ChangeProcessStep(ProcessStep.EGunPowerOn);
        }

        private void EGunPowerOn()
        {
            PLC.EGunPowerOn();
            Thread.Sleep(3000);
            PLC.Gun2ACCOn();
            Thread.Sleep(3000);
            PLC.Gun2FILOn();

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlCrucible()
        {
            if (iEGunShutterNo == 0 || iEGunShutterNo == 2)
            {
                PLC.SetCrucible2Position(iCruciblePosition);
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlMasker()
        {
            if (iMasker == 1)
            {
                PLC.Masker1On();
                PLC.Masker2Off();
            }
            else if (iMasker == 2)
            {
                PLC.Masker1Off();
                PLC.Masker2On();
            }
            else if (iMasker == 3)
            {
                PLC.Masker1On();
                PLC.Masker2On();
            }
            else if (iMasker == 4)
            {
                PLC.Masker1Off();
                PLC.Masker2Off();
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlXtal()
        {
            Xtal.StopXtal();

            double[] parameters = new double[5];
            parameters[0] = dRate;
            parameters[1] = dDensity;
            parameters[2] = dZFactor;
            parameters[3] = dTooling;
            parameters[4] = dFinalThickness;
            Xtal.SetupXtal(1, parameters);

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void O2PreSend()
        {
            if (iO2Method == 2 || iO2Method == 4)
            {
                PLC.SetChamberGasFlow(dVacuumSet);
            }
            else if (iO2Method == 1)
            {
                // TODO
            }
            else if (iO2Method == 3)
            {
                // TODO
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void CheckEnvironment()
        {
            if (PLC.GetRotateSpeed() <= iRotateSpeed)
            {
                // TODO
            }
            else if (PLC.GetPolycoldTemp() > dPolycoldTemp)
            {
                // TODO
            }
            else if (PLC.GetHeaterTemp() < dChamberTemp - 2)
            {
                // TODO
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlGas()
        {
            if (iO2Method == 0 || iO2Method == 2 || iO2Method == 4)
            {
                // TODO
            }
            else if (iO2Method == 1 || iO2Method == 3)
            {
                // TODO
            }
            else
            {
                // TODO
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlIonSrc()
        {
            // TODO

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void CheckCrucible()
        {
            int check = 0;
            while (PLC.iCrucible2Position != iCruciblePosition)
            {
                check++;
                if (check > 10)
                {
                    // TODO
                    break;
                }
                Thread.Sleep(50);
            }

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void ControlEGun()
        {
            if (StepTimer == null)
            {
                StepTimer = new System.Timers.Timer();
                StepTimer.Interval = STEP_TIMER_INTERVAL;
                StepTimer.Elapsed += ControlEGunHandler;
                StepTimer.Start();
            }

            if (StepTimer.Enabled == false)
            {
                StepTimer = null;
                ChangeProcessStep(PreDepositSteps[StepIndex++]);
            }
        }

        private void ControlEGunHandler(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (Interlocked.CompareExchange(ref iStepSyncPoint, 1, 0) != 0)
            {
                return;
            }

            if (SkipEGun)
            {
                StepTimer.Enabled = false;
                ProcessStopwatch.Reset();
                iStepSyncPoint = 0;
                
                return;
            }
            if (!ProcessStopwatch.IsRunning)
            {
                ProcessStopwatch.Restart();
            }

            dTimeElapsed = Math.Round(ProcessStopwatch.ElapsedMilliseconds / 1000.0);
            if (dTimeElapsed < iTR1)
            {
                dCurrentPower = dPW1 * dTimeElapsed / iTR1;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else if (dTimeElapsed < iTR1 + iTS1)
            {
                dCurrentPower = dPW1;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else if (dTimeElapsed < iTR1 + iTS1 + iTR2)
            {
                dCurrentPower = dPW1 + (dPW2 - dPW1) * (dTimeElapsed - iTR1 - iTS1) / iTR2;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else if (dTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2)
            {
                dCurrentPower = dPW2;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else if (dTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3)
            {
                dCurrentPower = dPW2 + (dPW3 - dPW2) * (dTimeElapsed - iTR1 - iTS1 - iTR2 - iTS2) / iTR3;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else if (dTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3)
            {
                dCurrentPower = dPW3;
                PLC.SetGunPower(iEGunShutterNo, dCurrentPower);
            }
            else
            {
                StepTimer.Enabled = false;
                ProcessStopwatch.Reset();
            }

            iStepSyncPoint = 0;
        }

        private void InitXtal()
        {
            //Xtal.RemoteZeroThick();

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }

        private void OpenShutter()
        {
            if (iEGunShutterNo == 2)
            {
                PLC.Shutter2On();
            }
            else if (iEGunShutterNo == 3 || iEGunShutterNo == 4)
            {
                PLC.Shutter3On();
            }
            dDepositTime = 0.0;
            DepositStopwatch.Restart();

            ChangeProcessStep(PreDepositSteps[StepIndex++]);
        }
        
        private void DoInDepositProcess()
        {
            if (XtalCurrentState == XtalState.Deposit)
            {
                Xtal.InDeposit();
            }
        }

        private void DoPostDepositProcess()
        {
            switch (ProcessCurrentStep)
            {
                case ProcessStep.CloseShutter:
                    CloseShutter();
                    break;
                case ProcessStep.EGunZeroPower:
                    EGunZeroPower();
                    break;
                case ProcessStep.O2ZeroFlow:
                    O2ZeroFlow();
                    break;
                case ProcessStep.FinishLayer:
                    FinishLayer();
                    break;
                case ProcessStep.FinishAllLayer:
                    FinishAllLayer();
                    break;
                case ProcessStep.CloseO2Valve:
                    CloseO2Valve();
                    break;
                case ProcessStep.CloseIonSrc:
                    CloseIonSrc();
                    break;
                case ProcessStep.CloseEGun:
                    CloseEGun();
                    break;
                case ProcessStep.PostDepositFinalStep:
                    if (XtalCurrentState == XtalState.Idle)
                    {
                        Xtal.StopXtal();
                    }
                    if (PLCCurrentState == PLCState.Idle)
                    {
                        PLC.StopPLC();
                    }
                    PLC.ClosePLC();
                    Xtal.CloseXtal();
                    IonSrc.CloseIonSrc();
                    ChangeProcessState(ProcessState.Idle);
                    break;
            }
        }

        private void CloseShutter()
        {
            PLC.Shutter4Off();
            if (iEGunShutterNo == 2)
            {
                PLC.Shutter2Off();
            }
            else if (iEGunShutterNo == 3 || iEGunShutterNo == 4)
            {
                PLC.Shutter3Off();
            }
            dDepositTime = 0.0;
            DepositStopwatch.Reset();

            ChangeProcessStep(ProcessStep.EGunZeroPower);
        }

        private void EGunZeroPower()
        {
            PLC.SetGunPower(iEGunShutterNo, 0.0);

            ChangeProcessStep(ProcessStep.O2ZeroFlow);
        }

        private void O2ZeroFlow()
        {
            if (iO2Method == 1 || iO2Method == 2)
            {
                PLC.SetChamberGasFlow(0.0);
            }

            ChangeProcessStep(ProcessStep.FinishLayer);
        }

        private void FinishLayer()
        {
            SkipEGun = false;

            if (iCurrentLayer < iTotalLayer)
            {
                iCurrentLayer++;
                ChangeProcessState(ProcessState.PreDeposit);
                ChangeProcessStep(ProcessStep.InitialStep);
            }
            else
            {
                ChangeProcessStep(ProcessStep.FinishAllLayer);
            }
        }

        private void FinishAllLayer()
        {
            SkipPumpTime = false;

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

            ChangeProcessStep(ProcessStep.CloseO2Valve);
        }

        private void CloseO2Valve()
        {
            PLC.ChamberGasOff();

            ChangeProcessStep(ProcessStep.CloseIonSrc);
        }

        private void CloseIonSrc()
        {
            // TODO

            ChangeProcessStep(ProcessStep.CloseEGun);
        }

        private void CloseEGun()
        {
            PLC.SetGunPower(iEGunShutterNo, 0.0);
            Thread.Sleep(3000);
            PLC.Gun2Off();
            Thread.Sleep(3000);
            PLC.EGunPowerOff();

            ChangeProcessStep(ProcessStep.PostDepositFinalStep);
        }

        private void SetProcessParameters()
        {
            string pumpTime = string.Empty;
            string startVacuum = string.Empty;
            string xtalLife = string.Empty;
            string polycoldTemp = string.Empty;
            string rotateSpeed = string.Empty;
            string ionsrcShutterDelay = string.Empty;
            string totalRatio = string.Empty;
            string chamberTemp = string.Empty;
            string ionsrcDelay = string.Empty;
            string totalLayer = string.Empty;
            string o2Increment = string.Empty;

            int iValue;
            double dValue;
            string sValue;
            if (ConfigMap.TryGetValue("PumpTime", out pumpTime)
                && int.TryParse(pumpTime, out iValue))
            {
                iPumpTimeSet = iValue;
            }
            if (ConfigMap.TryGetValue("StartVacuum", out startVacuum)
                && double.TryParse(startVacuum, out dValue))
            {
                dStartVacuum = dValue;
            }
            if (ConfigMap.TryGetValue("XtalLife", out xtalLife)
                && int.TryParse(xtalLife, out iValue))
            {
                iXtalLife = iValue;
            }
            if (ConfigMap.TryGetValue("PolycoldTemp", out polycoldTemp)
                && double.TryParse(polycoldTemp, out dValue))
            {
                dPolycoldTemp = dValue;
            }
            if (ConfigMap.TryGetValue("RotateSpeed", out rotateSpeed)
                && int.TryParse(rotateSpeed, out iValue))
            {
                iRotateSpeed = iValue;
            }
            if (ConfigMap.TryGetValue("IonSrcShutterDelay", out ionsrcShutterDelay)
                && int.TryParse(ionsrcShutterDelay, out iValue))
            {
                iIonSrcShutterDelay = iValue;
            }
            if (ProcessMap.TryGetValue("TotalRatio", out totalRatio)
                && double.TryParse(totalRatio, out dValue))
            {
                dTotalRatio = dValue;
            }
            if (ProcessMap.TryGetValue("ChamberTemp", out chamberTemp)
                && double.TryParse(chamberTemp, out dValue))
            {
                dChamberTemp = dValue;
            }
            if (ProcessMap.TryGetValue("IonSrcDelay", out ionsrcDelay)
                && int.TryParse(ionsrcDelay, out iValue))
            {
                iIonSrcDelay =iValue;
            }
            if (ProcessMap.TryGetValue("TotalLayers", out totalLayer)
                && int.TryParse(totalLayer, out iValue))
            {
                iTotalLayer = iValue;
            }
            if (ConfigMap.TryGetValue("VentMode", out sValue))
            {
                VentMode = sValue;
            }
            if (ConfigMap.TryGetValue("VacuumUnit", out sValue))
            {
                VacuumUnit = sValue;
            }
            if (ConfigMap.TryGetValue("O2Increment", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dO2Increment = dValue;
            }
        }

        private void SetLayerParameters(int layer)
        {
            string[] data = LayerData[layer].Split(' ');

            int iValue;
            double dValue;
            if (double.TryParse(data[2], out dValue))
            {
                dFinalThickness = dValue;
            }
            if (double.TryParse(data[3], out dValue))
            {
                dTooling = dValue;
            }
            LayerMethod = data[4];
            if (double.TryParse(data[5], out dValue))
            {
                dThicknessTolerance = dValue;
            }
            if (int.TryParse(data[6], out iValue))
            {
                iMonitorPosition = iValue;
            }
            if (int.TryParse(data[7], out iValue))
            {
                iCruciblePosition = iValue;
            }
            if (int.TryParse(data[8], out iValue))
            {
                iEGunNo = iValue;
            }
            if (int.TryParse(data[9], out iValue))
            {
                iO2Method = iValue;
            }
            if (double.TryParse(data[10], out dValue))
            {
                dVacuumSet = dValue;
            }
            if (double.TryParse(data[11], out dValue))
            {
                dVacuumWait = dValue;
            }
            if (int.TryParse(data[12], out iValue))
            {
                iMaxDepositTime = iValue;
            }
            if (int.TryParse(data[13], out iValue))
            {
                iIonSrcNo = iValue;
            }
        }

        private void SetEGunParameters(int egun)
        {
            string[] data = PLC.GetEGunData(egun).Split(' ');

            int iValue;
            double dValue;
            if (int.TryParse(data[1], out iValue))
            {
                iTR1 = iValue;
            }
            if (int.TryParse(data[2], out iValue))
            {
                iTS1 = iValue;
            }
            if (int.TryParse(data[3], out iValue))
            {
                iTR2 = iValue;
            }
            if (int.TryParse(data[4], out iValue))
            {
                iTS2 = iValue;
            }
            if (int.TryParse(data[5], out iValue))
            {
                iTR3 = iValue;
            }
            if (int.TryParse(data[6], out iValue))
            {
                iTS3 = iValue;
            }
            if (double.TryParse(data[7], out dValue))
            {
                dPW1 = dValue;
            }
            if (double.TryParse(data[8], out dValue))
            {
                dPW2 = dValue;
            }
            if (double.TryParse(data[9], out dValue))
            {
                dPW3 = dValue;
            }
            if (int.TryParse(data[10], out iValue))
            {
                iSC1 = iValue;
            }
            if (int.TryParse(data[11], out iValue))
            {
                iSC2 = iValue;
            }
            if (int.TryParse(data[12], out iValue))
            {
                iSC3 = iValue;
            }
            if (int.TryParse(data[13], out iValue))
            {
                iEGunShutterNo = iValue;
            }
            if (int.TryParse(data[14], out iValue))
            {
                iMasker = iValue;
            }
            if (double.TryParse(data[15], out dValue))
            {
                dRate = dValue;
            }
            if (double.TryParse(data[16], out dValue))
            {
                dDensity = dValue;
            }
            if (double.TryParse(data[17], out dValue))
            {
                dZFactor = dValue;
            }
        }

        private void SetIonSrcParameters(int ionsrc)
        {
            if (ionsrc == 0)
            {
                return;
            }
            string[] data = IonSrc.GetIonSrcData(ionsrc).Split(' ');

            int iValue;
            double dValue;
            if (int.TryParse(data[1], out iValue))
            {
                iControlMode = iValue;
            }
            if (double.TryParse(data[2], out dValue))
            {
                dArFlow = dValue;
            }
            if (double.TryParse(data[3], out dValue))
            {
                dO2Flow = dValue;
            }
            if (double.TryParse(data[4], out dValue))
            {
                dEmiCurrent = dValue;
            }
            if (int.TryParse(data[5], out iValue))
            {
                iAnodeVoltage = iValue;
            }
            if (double.TryParse(data[6], out dValue))
            {
                dAnodeCurrent = dValue;
            }
            if (int.TryParse(data[7], out iValue))
            {
                iAdjustTime = iValue;
            }
            if (int.TryParse(data[8], out iValue))
            {
                iMasterChannel = iValue;
            }
            if (int.TryParse(data[9], out iValue))
            {
                iIonSrcShutterNo = iValue;
            }
            if (int.TryParse(data[10], out iValue))
            {
                iBeamOff = iValue;
            }
        }

        public ProcessState GetProcessCurrentState()
        {
            return ProcessCurrentState;
        }

        public ProcessStep GetProcessCurrentStep()
        {
            return ProcessCurrentStep;
        }

        public PLCState GetPLCCurrentState()
        {
            return PLCCurrentState;
        }

        public XtalState GetXtalCurrentState()
        {
            return XtalCurrentState;
        }

        public IonSrcState GetIonSrcCurrentState()
        {
            return IonSrcCurrentState;
        }

        private void Alarm()
        {
            // TODO
        }

        private void ChangeProcessState(ProcessState newState)
        {
            if (ProcessCurrentState != newState)
            {
                ProcessCurrentState = newState;
                OnProcessStateChange(new ProcessStateEventArgs(newState));
            }
        }

        private void ChangeProcessStep(ProcessStep newStep)
        {
            if (ProcessCurrentStep != newStep)
            {
                ProcessCurrentStep = newStep;
                OnProcessStepChange(new ProcessStepEventArgs(newStep));
            }
        }

        private void HandlePLCStateChange(object sender, PLCStateEventArgs e)
        {
            PLCCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(PLCCurrentState, XtalCurrentState, IonSrcCurrentState));
        }

        private void HandleXtalStateChange(object sender, XtalStateEventArgs e)
        {
            XtalCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(PLCCurrentState, XtalCurrentState, IonSrcCurrentState));
        }

        private void HandleIonSrcStateChange(object sender, IonSrcStateEventArgs e)
        {
            IonSrcCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(PLCCurrentState, XtalCurrentState, IonSrcCurrentState));
        }

        protected virtual void OnDeviceStateChange(DeviceStateEventArgs e)
        {
            EventHandler<DeviceStateEventArgs> handler = DeviceStateChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected virtual void OnProcessStateChange(ProcessStateEventArgs e)
        {
            EventHandler<ProcessStateEventArgs> handler = ProcessStateChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }

        protected virtual void OnProcessStepChange(ProcessStepEventArgs e)
        {
            EventHandler<ProcessStepEventArgs> handler = ProcessStepChange;

            if (StepList.Count == 0 || e.ProcessStep.ToString() != StepList[0])
            {
                StepList.Insert(0, e.ProcessStep.GetStepName());
                if (handler != null)
                {
                    handler(this, e);
                }
            }
        }
    }
}
