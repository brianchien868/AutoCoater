//#define SIM
//#define BIAS

using CoaterLib;
using IonSrcLib;
using PLCLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using XtalLib;
using static System.Net.WebRequestMethods;

namespace Auto
{
    public enum ProcessErrorCode
    {
        None,
        EGun,
        PLC,
        Xtal,
        IonSrc
    }

    public enum ProcessState
    {
        Initial,
        Ready,
        PreDeposit,
        Deposit,
        PostDeposit,
        Idle,
        Paused
    }

    public enum ProcessAction
    {
        Initial,
        CheckPumpTime,
        CheckVacuum,
        OpenO2Valve,
        EGunPowerOn,
        ControlCrucible,
        ControlMasker,
        O2PreSend,
        CheckEnvironment,
        ControlGas,
        CheckCrucible,
        ControlEGun,
        ControlXtal,
        ControlIonSrc,
        ControlBias, //20241009 added by Chiao
        OpenShutter,
        InDeposit,
        CloseShutter,
        EGunZeroPower,
        IonSrcBeamOff,
        O2ZeroFlow,
        FinishLayer,
        FinishAllLayer,
        CloseO2Valve,
        CloseIonSrc,
        CloseBias, //20241009 added by Chiao
        CloseEGun,
        Final
    }

    public static class ProcessActionExtension
    {
        public static string GetActionName(this ProcessAction action)
        {
            switch (action)
            {
                case ProcessAction.Initial:
                    return App.Current.FindResource("action_initial").ToString();
                case ProcessAction.CheckPumpTime:
                    return App.Current.FindResource("action_check_pump_time").ToString();
                case ProcessAction.CheckVacuum:
                    return App.Current.FindResource("action_check_vacuum").ToString();
                case ProcessAction.OpenO2Valve:
                    return App.Current.FindResource("action_open_o2_valve").ToString();
                case ProcessAction.EGunPowerOn:
                    return App.Current.FindResource("action_egun_power_on").ToString();
                case ProcessAction.ControlCrucible:
                    return App.Current.FindResource("action_control_crucible").ToString();
                case ProcessAction.ControlMasker:
                    return App.Current.FindResource("action_control_masker").ToString();
                case ProcessAction.O2PreSend:
                    return App.Current.FindResource("action_o2_presend").ToString();
                case ProcessAction.CheckEnvironment:
                    return App.Current.FindResource("action_check_environment").ToString();
                case ProcessAction.ControlGas:
                    return App.Current.FindResource("action_control_gas").ToString();
                case ProcessAction.CheckCrucible:
                    return App.Current.FindResource("action_check_crucible").ToString();
                case ProcessAction.ControlEGun:
                    return App.Current.FindResource("action_control_egun").ToString();
                case ProcessAction.ControlXtal:
                    return App.Current.FindResource("action_control_xtal").ToString();
                case ProcessAction.ControlIonSrc:
                    return App.Current.FindResource("action_control_ionsrc").ToString();
#if BIAS
                case ProcessAction.ControlBias: //20241009 added by Chiao
                    return App.Current.FindResource("action_control_bias").ToString();
#endif
                case ProcessAction.OpenShutter:
                    return App.Current.FindResource("action_open_shutter").ToString();
                case ProcessAction.InDeposit:
                    return App.Current.FindResource("action_in_deposit").ToString();
                case ProcessAction.CloseShutter:
                    return App.Current.FindResource("action_close_shutter").ToString();
                case ProcessAction.EGunZeroPower:
                    return App.Current.FindResource("action_egun_zero_power").ToString();
                case ProcessAction.IonSrcBeamOff:
                    return App.Current.FindResource("action_ionsrc_beam_off").ToString();
                case ProcessAction.O2ZeroFlow:
                    return App.Current.FindResource("action_o2_zero_flow").ToString();
                case ProcessAction.FinishLayer:
                    return App.Current.FindResource("action_finish_layer").ToString();
                case ProcessAction.FinishAllLayer:
                    return App.Current.FindResource("action_finish_all_layer").ToString();
                case ProcessAction.CloseO2Valve:
                    return App.Current.FindResource("action_close_o2_valve").ToString();
                case ProcessAction.CloseIonSrc:
                    return App.Current.FindResource("action_close_ionsrc").ToString();
                case ProcessAction.CloseBias: //20241009 added by Chiao
                    return App.Current.FindResource("action_close_bias").ToString();
                case ProcessAction.CloseEGun:
                    return App.Current.FindResource("action_close_egun").ToString();
                case ProcessAction.Final:
                    return App.Current.FindResource("action_final").ToString();
                default:
                    return string.Empty;
            }
        }
    }

    public class DeviceStateEventArgs : EventArgs
    {
        public DeviceStateEventArgs(XtalState xtal, PLCState plc, IonSrcState ionsrc)
        {
            this.Xtal = xtal;
            this.PLC = plc;
            this.IonSrc = ionsrc;
        }

        public PLCState PLC { get; private set; }

        public XtalState Xtal { get; private set; }

        public IonSrcState IonSrc { get; private set; }
    }

    public class ProcessStateEventArgs : EventArgs
    {
        public ProcessStateEventArgs(ProcessState state)
        {
            this.State = state;
        }

        public ProcessState State { get; private set; }
    }

    public class ProcessActionEventArgs : EventArgs
    {
        public ProcessActionEventArgs(ProcessAction action)
        {
            this.Action = action;
        }

        public ProcessAction Action { get; private set; }
    }

    public class DepositProcess
    {
        public event EventHandler<DeviceStateEventArgs> DeviceStateChange;
        public event EventHandler<ProcessStateEventArgs> ProcessStateChange;
        public event EventHandler<ProcessActionEventArgs> ProcessActionChange;

        private static readonly string CONFIG_DELIMITER = "=";
        private static readonly string DATA_DELIMITER = " ";

        private static readonly string PLC_CONFIG_FILE = Resource.CONFIG_DIR + "PLCConfig.txt";
        private static readonly string PLC_ADDRESS_FILE = Resource.CONFIG_DIR + "PLCAddress.txt";
        private static readonly string XTAL_CONFIG_FILE = Resource.CONFIG_DIR + "XtalConfig.txt";
        private static readonly string IONSRC_CONFIG_FILE = Resource.CONFIG_DIR + "IonSrcConfig.txt";
        private static readonly string IONSRC_FILE = Resource.CONFIG_DIR + "IonSrc.txt";
        private static readonly string EGUN_FILE = Resource.CONFIG_DIR + "EGun.txt";
        private static readonly string PROCESS_CONFIG_FILE = Resource.CONFIG_DIR + "Config.txt";
		private static readonly string SWEEP_FILE = Resource.CONFIG_DIR + "Sweep.txt";
		private const int MAX_LAYER = 100;
        private const int PROCESS_TIMER_INTERVAL = 500;
        private const int CHECK_TIMER_INTERVAL = 1000;
        //private const int ACTION_TIMER_INTERVAL = 250;
        private const int EGUN_TIMER_INTERVAL = 1000;
        private const int IONSRC_TIMER_INTERVAL = 1000;
        private const int WAIT_INTERVAL = 50;

        private Action[] PreDepositActionList;
        private Action[] DepositActionList;
        private Action[] PostDepositActionList;

        //private static readonly ProcessAction[] XTLActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlCrucible, ProcessAction.ControlMasker, ProcessAction.ControlXtal,
        //    ProcessAction.O2PreSend, ProcessAction.CheckEnvironment, ProcessAction.ControlGas,
        //    ProcessAction.ControlIonSrc, ProcessAction.CheckCrucible, ProcessAction.ControlEGun,
        //    ProcessAction.OpenShutter
        //};

        //private static readonly ProcessAction[] TIMEActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlCrucible, ProcessAction.ControlMasker, ProcessAction.ControlXtal,
        //    ProcessAction.O2PreSend, ProcessAction.CheckEnvironment, ProcessAction.ControlGas,
        //    ProcessAction.ControlIonSrc, ProcessAction.CheckCrucible, ProcessAction.ControlEGun,
        //    ProcessAction.OpenShutter
        //};

        //private static readonly ProcessAction[] S1BOATActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlCrucible, ProcessAction.ControlMasker, ProcessAction.ControlXtal,
        //    ProcessAction.O2PreSend, ProcessAction.CheckEnvironment, ProcessAction.ControlGas,
        //    ProcessAction.ControlIonSrc, ProcessAction.CheckCrucible, ProcessAction.ControlEGun,
        //    ProcessAction.OpenShutter
        //};

        //private static readonly ProcessAction[] S2BOATActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlCrucible, ProcessAction.ControlMasker, ProcessAction.ControlXtal,
        //    ProcessAction.O2PreSend, ProcessAction.CheckEnvironment, ProcessAction.ControlGas,
        //    ProcessAction.ControlIonSrc, ProcessAction.CheckCrucible, ProcessAction.ControlEGun,
        //    ProcessAction.OpenShutter
        //};

        //private static readonly ProcessAction[] SOAKActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlCrucible, ProcessAction.CheckCrucible, ProcessAction.ControlEGun,
        //};

        //private static readonly ProcessAction[] CLEANActions =
        //{
        //    ProcessAction.CheckPumpTime, ProcessAction.CheckVacuum, ProcessAction.OpenO2Valve, ProcessAction.EGunPowerOn,
        //    ProcessAction.ControlIonSrc
        //};

        //private ProcessAction[] PreDepositActions;
        //private ProcessAction[] PostDepositActions =
        //{
        //    ProcessAction.CloseShutter, ProcessAction.EGunZeroPower, ProcessAction.O2ZeroFlow,
        //    ProcessAction.FinishLayer, ProcessAction.FinishAllLayer, ProcessAction.CloseO2Valve,
        //    ProcessAction.CloseIonSrc, ProcessAction.CloseEGun, ProcessAction.Final
        //};

        private MainWindow DepositWindow;
        //private System.Timers.Timer ProcessTimer;
        private long ProcessTimerID;
        //private System.Timers.Timer CheckTimer;
        private long CheckTimerID;
        //private System.Timers.Timer IonSrcTimer;
        private long IonSrcTimerID;
        //private System.Timers.Timer EGunTimer;
        private long EGunTimerID;
        private System.Diagnostics.Stopwatch LayerDepositStopwatch;
        private System.Diagnostics.Stopwatch TotalDepositStopwatch;
        private System.Diagnostics.Stopwatch IonSrcStopwatch;
        private System.Diagnostics.Stopwatch EGunStopwatch;
        internal System.Diagnostics.Stopwatch ActionStopwatch;
		private long SweepTimerID; // 20250814 added by chiao
								   //private System.Diagnostics.Stopwatch CheckEnvironmenStopwatch;  //20250428 by Biran 
		private bool isRotateSpeedReached = false; //20250428 by Biran
        //private int iProcessSyncPoint;
        //private int iCheckSyncPoint;
        //private int iIonSrcSyncPoint;
        //private int iEGunSyncPoint;
        private Dictionary<string, string> ConfigMap;
        private Dictionary<string, string> ProcessMap;
        private Dictionary<string, string> EGunMap;
        private List<string> EGunData;
        private Dictionary<string, string> IonSrcMap;
        private List<string> IonSrcData;
        internal string ProcessFile = string.Empty;
        private string DataLogFile = string.Empty;
        private FileStream DataLogFS;
        internal StreamWriter DataLogSW;
		private Dictionary<string, string> SweepMap; // 20250814 added by chiao
		private List<string> SweepData; // 20250814 added by chiao
		protected Action<Enum, string> ErrorHandler;

        internal XTC3S Xtal;
        internal MicrexSX PLC;
        internal MarkII IonSrc;
		private string currentMeltingState = string.Empty; //20250820 added by chiao

		internal ProcessState ProcessLastState { get; private set; }
        internal ProcessState ProcessCurrentState { get; private set; }
        internal ProcessAction ProcessCurrentAction { get; private set; }
        internal PLCState PLCCurrentState { get; private set; }
        internal XtalState XtalCurrentState { get; private set; }
        internal IonSrcState IonSrcCurrentState { get; private set; }
        internal List<string> ActionList { get; private set; }

        internal double dRateFactor { get; private set; }

        // Process status.
        internal bool IsXtalLifeSkipped { get; set; }
        internal bool IsPumpTimeSkipped { get; set; }
        internal bool IsVacuumCheckSkipped { get; set; }
        internal bool IsHeaterTempMaxSkipped { get; set; }
        internal bool IsVacuumControlSkipped { get; set; }
        internal bool IsEGunSkipped { get; set; }
        internal bool IsIonSrcSkipped { get; set; }
        internal bool IsIonSrcDelaySkipped { get; set; }
        internal bool IsAutoVent { get; set; }
        internal bool IsManualControlled { get; set; }
        internal bool IsLayerSkipped { get; private set; }
        internal bool IsProcessStopped { get; private set; }
        internal bool IsDepositRestarted { get; private set; }
        internal bool IsLayerStarted { get; private set; }
        internal bool IsRateControlEnabled { get; set; }
        internal bool IsVacuumControlEnabled { get; private set; }
        internal bool IsProcessDataChanged { get; set; }
        internal bool IsConfigDataChanged { get; set; }
        internal bool IsEGunDataChanged { get; set; }
        internal bool IsIonSrcDataChanged { get; set; }
        internal bool IsXtalDataChanged { get; set; }
		internal bool IsSweepDataChanged { get; set; }
		internal int iFirstLayer { get; private set; }
        internal int iCurrentPumpTime { get; private set; }
        internal int iActionIndex { get; private set; }
        internal int iIonSrcStep { get; private set; }
        internal int iEGunPowerOnStep { get; private set; }
        //internal double dCurrentVacuum { get; private set; }
        internal double dEGunTimeElapsed { get; private set; }
        internal double dEGunPower { get; private set; }
        internal double dDepositTime { get; private set; }
        internal int iTotalDepositTime { get; private set; }
        internal double dIonSrcTimeElapsed { get; private set; }

		internal int timerInterval = 0;
		internal double dEGunPowerUpdate { get; private set; }
        internal double dO2Update { get; private set; }
        internal double dBoatPower { get; private set; }
        internal double dRateDev { get; private set; }
        internal int iRateDevCounter { get; private set; }
        internal double dVacuumDev { get; private set; }
        internal int iVacuumDevCounter { get; private set; }
        internal int iLogCounter { get; private set; }
        internal int iIonSrcAdjustCounter { get; private set; }
        internal int iXtalZeroCounter { get; private set; }
        internal int iGasAdjustCounter { get; private set; } //20240408 added by chiao
        //internal double dDepositThick { get; private set; }
        //internal double dDepositRate { get; private set; }
        //internal double dDepositVacuum { get; private set; }
        //internal double dDepositVacuum { get; private set; }
        //internal double dDepositGas { get; private set; }
        //internal double dDepositPower { get; private set; }
        //internal double dDepositTemp { get; private set; }

        // Process parameters.
        internal double dRemainThickness { get; private set; }
        internal int iPumpTimeSet { get; private set; }
        internal double dStartVacuum { get; private set; }
        internal int iVacuumIndex { get; private set; }
        internal int iXtalLife { get; private set; }
        internal double dPolycoldTemp { get; private set; }
        internal double dRotateSpeed { get; private set; }
        internal string VentMode { get; private set; }
        internal string VacuumUnit { get; private set; }
        internal double dTotalRatio { get; set; }
        internal double dHeaterTemp { get; private set; }
        internal double dHeaterTempMax { get; private set; }
        //internal int iIonSrcDelay { get; private set; }
        internal double dPreDepositThicknessMax { get; private set; }
        internal double dPreDepositThicknessMin { get; private set; }
        internal double dO2Coefficient { get; private set; }
        internal double dO2MaxFlow { get; private set; }
        internal int iSweep { get; private set; }
        internal string DepositSource { get; private set; }
        internal double dPowerSet { get; private set; }
        internal int iRateControlDelay { get; private set; }
        internal double dO2Increment { get; private set; }
        internal double dPowerIncrement { get; private set; }

        internal double dReflectCoefficient { get; set; }
        internal double dReflectMaxPower { get; set; }
        internal double dReflectMinPower { get; set; }

        internal double dEGunHighReflectCoefficient { get; set; }
        internal double dEGunHighReflectMaxPower { get; set; }
        internal double dEGunHighReflectMinPower { get; set; }
        internal double dEGunLowReflectCoefficient { get; set; }
        internal double dEGunLowReflectMaxPower { get; set; }
        internal double dEGunLowReflectMinPower { get; set; }

        internal double dBoatHighReflectCoefficient { get; set; }
        internal double dBoatHighReflectMaxPower { get; set; }
        internal double dBoatHighReflectMinPower { get; set; }
        internal double dBoatLowReflectCoefficient { get; set; }
        internal double dBoatLowReflectMaxPower { get; set; }
        internal double dBoatLowReflectMinPower { get; set; }
        internal bool bRatePIDControl { get; set; }  //20241008 Added by Chiao for Rate PID Control
        internal double dRateKp { get; set; } //20241008 Added by Chiao for Rate PID Control
        internal double dRateKi { get; set; } //20241008 Added by Chiao for Rate PID Control
        internal double dRateKd { get; set; } //20241008 Added by Chiao for Rate PID Control
        internal int iConnChecktime { get; set; } //20241119 added by chiao
        internal double iVacuumControlCounter { get; set; }

        // Layer parameters.
        internal List<string> LayerData { get; set; }
        internal int iTotalLayer { get; set; }
        internal int iCurrentLayer { get; set; }
        internal int iLastLayer { get; set; }
        internal string Material { get; set; }
        internal double dFinalThickness { get; set; }
        internal double dTooling { get; set; }
        internal string LayerMethod { get; set; }
        internal double dThicknessTolerance { get; set; }
        internal int iMonitorPosition { get; set; }
        internal int iCruciblePosition { get; set; }
        internal int iEGunNo { get; set; }
        internal int iO2Method { get; set; }
        internal double dVacuumSet { get; set; }
        internal double dVacuumWait { get; set; }
        internal int iMaxDepositTime { get; set; }
        internal int iIonSrcNo { get; set; }

        // EGun parameters.
        internal int iTR1 { get; set; }
        internal int iTR2 { get; set; }
        internal int iTR3 { get; set; }
        internal int iTS1 { get; set; }
        internal int iTS2 { get; set; }
        internal int iTS3 { get; set; }
        internal double dPW1 { get; set; }
        internal double dPW2 { get; set; }
        internal double dPW3 { get; set; }
        internal int iSW1 { get; set; }
        internal int iSW2 { get; set; }
        internal int iSW3 { get; set; }
        internal int iEGunShutterNo { get; set; }
        internal int iMasker { get; set; }
        internal double dRate { get; set; }
        internal double dDensity { get; set; }
        internal double dZFactor { get; set; }

        // IonSrc parameters.
        internal int iControlMode { get; set; }
        internal double dArFlow { get; set; }
        internal double dO2Flow { get; set; }
        //internal double dEmiCurrent { get; set; }
        internal double dNeutralizerCurrent { get; set; }
        internal double dAnodeVoltage { get; set; }
        internal double dAnodeCurrent { get; set; }
        internal int iAdjustTime { get; set; }
        internal int iMasterChannel { get; set; }
        internal int iOpenIonSrcShutter { get; set; }
		internal int iCloseIonSrcShutter { get; set; }
		internal int iBeamOff { get; set; }
        internal int iIonSrcAdvance { get; set; }
        internal int iIonSrcDelay { get; set; }

        // Xtc3 parameters. 20250409 added by chiao
        internal int iXtalNo { get; set; }
        internal int iXtRT1 { get; set; }
        internal double dXtSP1 { get; set; }
        internal int iXtST1 { get; set; }
        internal int iXtSW2 { get; set; }
        internal int iXtRT2 { get; set; }
        internal double dXtSP2 { get; set; }
        internal int iXtST2 { get; set; }
        internal int iXtSW1 { get; set; }
        internal double dXtRate { get; set; }
        //internal int iXtRWHold { get; set; }
        //internal int iXtRWAccuracy { get; set; }
        internal double dXtDensity { get; set; }
        internal double dXtZFactor { get; set; }
        internal double dXtControlGain { get; set; }
        internal double dXtControlTimeConst { get; set; }
        internal double dXtControlDeadTime { get; set; }
        internal double dXtTooling1 { get; set; }
        //internal double dXtTooling2 { get; set; }
        internal double dXtMaxPower { get; set; }
        //internal double dXtMinPower { get; set; }
        //internal int iXtControlDelay { get; set; }

        //Rate PID Control
        internal bool PIDControlIsEnabled = false;
        internal double kp = 0; //constant for proportional controller 增量
        internal double ki = 0; //constant for integral controller 積分 => 總量 
        internal double kd = 0; //constant for differential controller 微分 => 速度
        internal double dP = 0;
        internal double dI = 0;
        internal double dD = 0;
        internal double dPID = 0;
        internal double dPrevRate = 0;
        internal double dCurRate = 0;
        internal double dPrevError = 0;
        internal double dCurError = 0;

		// Sweep parameters. 20250814 added by chiao
		internal float fXP { get; set; }
		internal float fYP { get; set; }
		internal float fXS { get; set; }
		internal float fYS { get; set; }
		internal float fR { get; set; }
		internal float fT { get; set; }
		internal int iN { get; set; }
		internal int iCurrentPoint = 0;

		internal double dBiasVoltage { get; set; }
        internal double dBiasCurrent { get; set; }
        internal double dBiasPower { get; set; }

        private System.Diagnostics.Stopwatch CheckEnvironmentStopwatch;  //20250428 by Biran 

        public DepositProcess(MainWindow window, string file)
        {
            DepositWindow = window;
            ProcessFile = file;
            dO2MaxFlow = 200;

            PLC = new MicrexSX(PLC_CONFIG_FILE, PLC_ADDRESS_FILE, EGUN_FILE, CONFIG_DELIMITER);
            //Device.SetPLC(PLC_CONFIG_FILE, PLC_ADDRESS_FILE, EGUN_FILE, CONFIG_DELIMITER);
            //PLC = Device.PLC;
            PLC.StateChange += HandlePLCStateChange;
            PLC.SetErrorHandler(DepositWindow.HandleDeviceError);

            Xtal = new XTC3S(XTAL_CONFIG_FILE, CONFIG_DELIMITER);
            //Device.SetXtal(XTAL_CONFIG_FILE, CONFIG_DELIMITER);
            //Xtal = Device.Xtal;
            Xtal.StateChange += HandleXtalStateChange;
            Xtal.SetErrorHandler(DepositWindow.HandleDeviceError);

            IonSrc = new MarkII(IONSRC_CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
            //Device.SetIonSrc(IONSRC_CONFIG_FILE, IONSRC_FILE, CONFIG_DELIMITER);
            //IonSrc = Device.IonSrc;
            IonSrc.StateChange += HandleIonSrcStateChange;
            IonSrc.SetErrorHandler(DepositWindow.HandleDeviceError);

            ProcessLastState = ProcessState.Initial;
            ProcessCurrentState = ProcessState.Initial;
            ProcessCurrentAction = ProcessAction.Initial;
            XtalCurrentState = XtalState.Close;
            PLCCurrentState = PLCState.Close;
            IonSrcCurrentState = IonSrcState.Close;

            ConfigMap = new Dictionary<string, string>();
            ProcessMap = new Dictionary<string, string>();
            EGunMap = new Dictionary<string, string>();
            IonSrcMap = new Dictionary<string, string>();
            ActionList = new List<string>();
            ReadConfigFile();
            ReadProcessFile();
            ReadEGunFile(EGUN_FILE, CONFIG_DELIMITER);
            ReadIonSrcFile(IONSRC_FILE, CONFIG_DELIMITER);
            InitPIDParameters(); //20241008 added by chiao
            InitActionList();


            LayerDepositStopwatch = new System.Diagnostics.Stopwatch();
            TotalDepositStopwatch = new System.Diagnostics.Stopwatch();
            IonSrcStopwatch = new System.Diagnostics.Stopwatch();
            EGunStopwatch = new System.Diagnostics.Stopwatch();
            ActionStopwatch = new System.Diagnostics.Stopwatch();
            CheckEnvironmentStopwatch = new System.Diagnostics.Stopwatch(); //20250428 by Biran
            //ProcessTimer = new System.Timers.Timer(PROCESS_TIMER_INTERVAL);
            //ProcessTimer.Elapsed += ProcessTimerHandler;
            ProcessTimerID = TimerManager.AddTimer("ProcessTimer", PROCESS_TIMER_INTERVAL, DoProcess);

            //CheckTimer = new System.Timers.Timer(CHECK_TIMER_INTERVAL);
            //CheckTimer.Elapsed += CheckTimerHandler;
            CheckTimerID = TimerManager.AddTimer("CheckTimer", CHECK_TIMER_INTERVAL, CheckTimerTask);
        }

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
                VCUtils.Log("DepositProcess -> ReadConfigFile(): " + ex.ToString(), DeviceType.AutoCoater);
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
                if (ProcessMap.TryGetValue("TotalLayers", out value) &&
                    VCUtils.IsValidInteger(value, 1, MAX_LAYER))
                {
                    iTotalLayer = int.Parse(value);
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
                            if (VCUtils.IsValidInteger(tokens[0], 1, MAX_LAYER))
                            {
                                LayerData[int.Parse(tokens[0])] = pair.Value;
                            }
                        }
                    }
                }
                else
                {
                    //DepositWindow.Alarm("Read process file error!");
                }
            }
            catch (Exception ex)
            {
                VCUtils.Log("DepositProcess -> ReadProcessFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void InitPIDParameters()
        {
            PIDControlIsEnabled = bRatePIDControl;
            kp = dRateKp;
            ki = dRateKi;
            kd = dRateKd;
        }
        private void InitActionList()
        {
            switch (LayerMethod)
            {
                case "SOAK":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, O2PreSend, ControlGas, CheckCrucible, ControlEGun, ControlGas //20240403Chiao:融藥結束,進入膜層前要再調整一次氣體(因為有些材料會吃氧))
                    };
                    break;
                case "CLEAN":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlIonSrc
                    };
                    break;
                case "XTL":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal, /*XtalZeroThickness,*/
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/ CheckCrucible, ControlEGun, ControlGas,//20240403Chiao added 'ControlGas'
                        XtalZeroThickness, OpenShutter //20240412 by chiao: change "XtalZeroThickness" procedure prior to "OpenShutter", 以下流程皆是
                    };
                    break;
                case "S1BOAT":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal,
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/  CheckCrucible, ControlEGun,
                        XtalZeroThickness,OpenShutter
                    };
                    break;
                case "S2BOAT":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal,
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/ CheckCrucible, ControlEGun,
                        XtalZeroThickness, OpenShutter
                    };
                    break;
                case "S3BOAT":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal,
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/ CheckCrucible, ControlEGun,
                        XtalZeroThickness, OpenShutter
                    };
                    break;
                case "S4BOAT":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal,
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/ CheckCrucible, ControlEGun,
                        XtalZeroThickness, OpenShutter
                    };
                    break;
                case "TIME":
                    PreDepositActionList = new Action[]
                    {
                        CheckPumpTime, CheckVacuum, OpenO2Valve, EGunPowerOn,
                        ControlCrucible, ControlMasker, ControlXtal,
                        O2PreSend, CheckEnvironment, ControlGas,
                        ControlIonSrc, /*ControlBias,*/ CheckCrucible, ControlEGun,
                        XtalZeroThickness, OpenShutter
                    };
                    break;
            }

            DepositActionList = new Action[] {
                InDeposit
            };

            PostDepositActionList = new Action[] {
                CloseShutter, EGunZeroPower, IonSrcBeamOff, O2ZeroFlow, FinishLayer,
                FinishAllLayer, CloseO2Valve,/*CloseBias,*/ CloseIonSrc, CloseEGun,
            };
        }

        public void StartProcess(bool restarted, int startLayer, double remainThickness)
        {
            IsPumpTimeSkipped = false;
            IsVacuumCheckSkipped = false;
            IsVacuumControlSkipped = false;
            IsEGunSkipped = false;
            IsIonSrcSkipped = false;
            IsDepositRestarted = restarted;
            IsLayerStarted = false;
            IsRateControlEnabled = true;
            IsProcessStopped = false;
            IsLayerSkipped = false;
            DepositWindow.ProcessSkipped = false;
            DepositWindow.ProcessStopped = false;

            iFirstLayer = iLastLayer = iCurrentLayer = startLayer;
            iCurrentPumpTime = 0;
            iActionIndex = 0;
            iIonSrcStep = 0;
            //dCurrentVacuum = 0;
            dEGunTimeElapsed = 0;
            dEGunPower = 0;
            dDepositTime = 0;
            iTotalDepositTime = 0;
            dIonSrcTimeElapsed = 0;
            dEGunPowerUpdate = 0;
            dO2Update = 0;
            dRemainThickness = remainThickness;

            EGunCounter = PowerEmiCounter = PowerErrorCounter = RateErrorCounter = ShutterCounter = 0;
            CheckCrucibleCounter = 0;

            ActionList.Clear();
            DateTime now = DateTime.Now;
            string dir = Resource.LOG_DIR + now.ToString("yyyyMMdd");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string[] tokens = ProcessFile.Split("\\.".ToCharArray());
            string file = tokens[tokens.Length - 2];
            DataLogFile = dir + "\\" + now.ToString("yyyyMMdd-HHmmss_") + file + ".log";
            DataLogFS = new FileStream(DataLogFile, FileMode.Create);
            DataLogSW = new StreamWriter(DataLogFS);

            PLC.OpenPLC();
            Xtal.OpenXtal();
            IonSrc.OpenIonSrc();

            SetProcessParameters();
            PLC.SetConnChecktime(iConnChecktime);  //20241119 added by chiao
            DataLogSW.WriteLine(App.Current.FindResource("log_process_file").ToString() + ProcessFile);
            DataLogSW.WriteLine(App.Current.FindResource("log_start_time").ToString() + DateTime.Now.ToString());
            DataLogSW.WriteLine(App.Current.FindResource("log_start_vacuum").ToString() + dStartVacuum);
            //DataLogSW.WriteLine(App.Current.FindResource("log_current_vacuum").ToString() + PLC.dChamberVacuum.ToString("0.0E+0"));
            DataLogSW.WriteLine(App.Current.FindResource("log_pump_time").ToString() + PLC.iPumpTime);
            DataLogSW.WriteLine(App.Current.FindResource("log_total_ratio").ToString() + dTotalRatio);
            DataLogSW.WriteLine(App.Current.FindResource("log_chamber_temp").ToString() + PLC.dHeaterTemp);
            //iProcessSyncPoint = iCheckSyncPoint = 0;
            //ProcessTimer.Start();
            TimerManager.StartTimer(ProcessTimerID);
#if !SIM
            //CheckTimer.Start();
            TimerManager.StartTimer(CheckTimerID);
#endif
            //TimerManager.StartTimer(ProcessTimerID);
        }

        public void PauseProcess()
        {
            //if (ProcessCurrentState == ProcessState.Paused)
            //{
            //    return;
            //}

            //ProcessLastState = ProcessCurrentState;
            //ChangeProcessState(ProcessState.Paused);

            ///20240805 added by chiao: check pump time skip
            if (MainWindow.WindowMap.ContainsKey("check_pump_time"))
            {
                ((CheckPumpTime)(MainWindow.WindowMap["check_pump_time"])).Skip();
            }
            ///

            if (MainWindow.WindowMap.ContainsKey("ionsrc_config"))
            {
                ((IonSrcDialog)(MainWindow.WindowMap["ionsrc_config"])).Skip();
            }
            //if (IonSrcTimer != null && IonSrcTimer.Enabled)
            //{
            //    Thread t = new Thread(StopIonSrcTimer);
            //    t.Start();
            //    t.Join();
            //}
            //if (IonSrcTimer != null)
            //{
            //    IonSrcTimer.Enabled = false;
            //    IonSrcTimer = null;
            //}
            TimerManager.RemoveTimer(IonSrcTimerID);
            IonSrcStopwatch.Reset();

            if (MainWindow.WindowMap.ContainsKey("egun_power"))
            {
                ((EGunPower)(MainWindow.WindowMap["egun_power"])).Skip();
            }
            //if (EGunTimer != null && EGunTimer.Enabled)
            //{
            //    Thread t = new Thread(StopEGunTimer);
            //    t.Start();
            //    t.Join();
            //}
            //if (EGunTimer != null)
            //{
            //    EGunTimer.Enabled = false;
            //    EGunTimer = null;
            //}
            TimerManager.RemoveTimer(EGunTimerID);
            EGunStopwatch.Reset();
            //DataLogSW.WriteLine("SOAK_END");

            //if (CheckTimer != null && CheckTimer.Enabled)
            //{
            //    Thread t = new Thread(StopCheckTimer);
            //    t.Start();
            //    t.Join();
            //}
            TimerManager.StopTimer(CheckTimerID);

            //if (ProcessTimer != null && ProcessTimer.Enabled)
            //{
            //    // Shut off ProcessTimer.
            //    Thread t = new Thread(StopProcessTimer);
            //    t.Start();
            //    // Wait until the control thread is done.
            //    t.Join();
            //}
            TimerManager.StopTimer(ProcessTimerID);

            ActionStopwatch.Reset();
        }

        public void ResumeProcess()
        {
            if (ProcessCurrentAction == ProcessAction.ControlIonSrc)
            //&& IonSrcTimer != null && IonSrcTimer.Enabled == false)
            {
                IonSrcStopwatch.Start();
                //iIonSrcSyncPoint = 0;
                //IonSrcTimer.Start();
                TimerManager.StartTimer(IonSrcTimerID);
            }

            if (ProcessCurrentAction == ProcessAction.ControlEGun)
            //&& EGunTimer != null && EGunTimer.Enabled == false)
            {
                EGunStopwatch.Start();
                //iEGunSyncPoint = 0;
                //EGunTimer.Start();
                TimerManager.StartTimer(EGunTimerID);
            }

            //if (ProcessTimer != null && ProcessTimer.Enabled == false)
            //{
            //    iProcessSyncPoint = 0;
            //    ProcessTimer.Start();
            //}
            TimerManager.StartTimer(ProcessTimerID);

            //if (ProcessCurrentAction == ProcessAction.OpenShutter)
            //&& CheckTimer != null && CheckTimer.Enabled == false)
            //{
            //    iCheckSyncPoint = 0;
            //}
#if !SIM
            //CheckTimer.Start();
            TimerManager.StartTimer(CheckTimerID);
#endif
        }

        public void StopProcess()
        {
            PauseProcess();

            if (ProcessCurrentState == ProcessState.Initial
                || ProcessCurrentState == ProcessState.Ready
                || ProcessCurrentState == ProcessState.PreDeposit
                || ProcessCurrentState == ProcessState.Deposit)
            {
                ChangeProcessState(ProcessState.PostDeposit);
                ProcessCurrentAction = ProcessAction.CloseShutter;
                iActionIndex = 0;
            }

            //if (ProcessCurrentState == ProcessState.PreDeposit)
            //{
            //    ChangeProcessState(ProcessState.PostDeposit);
            //    ProcessCurrentAction = ProcessAction.CloseShutter;
            //    iActionIndex = 0;
            //}
            //else if (ProcessCurrentState == ProcessState.Deposit)
            //{
            //    //Xtal.StopXtal();
            //    //PLC.StopPLC();
            //    //IonSrc.StopIonSrc();
            //    ChangeProcessState(ProcessState.PostDeposit);
            //    ProcessCurrentAction = ProcessAction.CloseShutter;
            //    iActionIndex = 0;
            //}
            ShutterCounter = 0;

            iCurrentLayer = iTotalLayer;
            IsProcessStopped = true;

            ResetLayerCounter();
            ResetLayerStopwatch();

            ResumeProcess();
        }

        public void SkipProcess()
        {
            PauseProcess();

            if (ProcessCurrentState == ProcessState.Initial
                || ProcessCurrentState == ProcessState.Ready
                || ProcessCurrentState == ProcessState.PreDeposit
                || ProcessCurrentState == ProcessState.Deposit)
            {
                ChangeProcessState(ProcessState.PostDeposit);
                ProcessCurrentAction = ProcessAction.CloseShutter;
                iActionIndex = 0;
            }

            //if (ProcessCurrentState == ProcessState.PreDeposit)
            //{
            //    ChangeProcessState(ProcessState.PostDeposit);
            //    ProcessCurrentAction = ProcessAction.CloseShutter;
            //    iActionIndex = 0;
            //}
            //else if (ProcessCurrentState == ProcessState.Deposit)
            //{
            //    //Xtal.StopXtal();
            //    //PLC.StopPLC();
            //    //IonSrc.StopIonSrc();
            //    ChangeProcessState(ProcessState.PostDeposit);
            //    ProcessCurrentAction = ProcessAction.CloseShutter;
            //    iActionIndex = 0;
            //}
            IsLayerSkipped = true;

            ResetLayerCounter();
            ResetLayerStopwatch();

            ResumeProcess();
        }

        //private void ProcessTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        //{
        //    if (Interlocked.CompareExchange(ref iProcessSyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    DoProcess();

        //    iProcessSyncPoint = 0;
        //}

        private int RateErrorCounter = 0;
        private int PowerErrorCounter = 0;
        private int PowerEmiCounter = 0;
        private bool bConnSignal = false;
        //private void CheckTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        //{
        //    if (Interlocked.CompareExchange(ref iCheckSyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    if (PLC.iPLCAlarm != 0)
        //    {
        //        Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_plc_alarm").ToString());
        //        return;
        //    }

        //    if (iMaxDepositTime > 0 && (dDepositTime / 60.0) >= iMaxDepositTime)
        //    {
        //        //if (ErrorHandler != null)
        //        //{
        //        //    ErrorHandler(ProcessErrorCode.PLC, App.Current.FindResource("error_exceed_max_deposit_time").ToString());
        //        //}
        //        //CheckTimer.Enabled = false;
        //        Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_exceed_max_deposit_time").ToString());
        //        return;
        //    }

        //    if (Xtal.CrystalFail)
        //    {
        //        //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
        //        //CheckTimer.Enabled = false;
        //        Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
        //        return;
        //    }

        //    if (ProcessCurrentState == ProcessState.Deposit && (LayerMethod == "XTL" || LayerMethod == "TIME")
        //        && dDepositTime >= 5)
        //    {
        //        double emission = 0;
        //        if (iEGunShutterNo == PLC.EGun1Shutter)
        //        {
        //            emission = PLC.dEGun1EmiCurrent;
        //        }
        //        else if (iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
        //        {
        //            emission = PLC.dEGun2EmiCurrent;
        //        }

        //        if (emission < 10)
        //        {
        //            PowerEmiCounter++;
        //        }
        //        else
        //        {
        //            PowerEmiCounter = 0;
        //        }
        //    }

        //    if ((ProcessCurrentAction == ProcessAction.ControlEGun
        //        && (iEGunShutterNo == 0 || iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter)
        //        && dEGunTimeElapsed >= 5))
        //    {
        //        double emission = 0;
        //        if (iEGunShutterNo == PLC.EGun1Shutter)
        //        {
        //            emission = PLC.dEGun1EmiCurrent;
        //        }
        //        else if (iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
        //        {
        //            emission = PLC.dEGun2EmiCurrent;
        //        }

        //        if (emission < 10)
        //        {
        //            PowerEmiCounter++;
        //        }
        //        else
        //        {
        //            PowerEmiCounter = 0;
        //        }
        //    }

        //    if (PowerEmiCounter >= 5)
        //    {
        //        Alarm(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_fail").ToString());
        //        return;
        //    }

        //    if (iIonSrcNo != 0)
        //    {
        //        if (dDepositTime > 3 && IonSrc.dEmissionCurrent <= 0)
        //        {
        //            //ErrorHandler(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
        //            Alarm(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
        //            return;
        //        }
        //    }

        //    if (ProcessCurrentAction == ProcessAction.ControlIonSrc)
        //    {
        //        if (LayerMethod == "CLEAN" && iIonSrcStep == 7 && dIonSrcTimeElapsed >= 3)
        //        {
        //            if (IonSrc.dEmissionCurrent <= 0)
        //            {
        //                Alarm(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
        //                return;
        //            }
        //        }
        //    }

        //    //if (ProcessCurrentState == ProcessState.Deposit && dDepositTime < 3)
        //    //{
        //    //    if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
        //    //    {
        //    //        if (LayerMethod == "XTL" && !PLC.PLCStatus[14])
        //    //        {
        //    //            PLC.Shutter2On();
        //    //        }
        //    //    }
        //    //    else if (iEGunShutterNo == 1)
        //    //    {
        //    //        if (LayerMethod == "S1BOAT" && !PLC.PLCStatus[13])
        //    //        {
        //    //            PLC.Shutter1On();
        //    //        }
        //    //        else if (LayerMethod == "S2BOAT" && PLC.PLCStatus[13])
        //    //        {
        //    //            PLC.Shutter1Off();
        //    //        }
        //    //    }
        //    //}

        //    if (ProcessCurrentState == ProcessState.Deposit && dDepositTime >= 3)
        //    {
        //        if ((PLC.dRotateSpeed < dRotateSpeed - 1 || PLC.dRotateSpeed > dRotateSpeed + 1))
        //        {
        //            Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_rotate_speed_abnormal").ToString());
        //            return;
        //        }

        //        if (PLC.dHeaterTemp < dHeaterTemp - 2)
        //        {
        //            Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_temp_abnormal").ToString());
        //            return;
        //        }

        //        if ((iO2Method == 2 || iO2Method == 4) && dVacuumSet > 1)
        //        {
        //            if (PLC.dGasFlow < dVacuumSet * 0.5)
        //            {
        //                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_gas_abnormal").ToString());
        //                return;
        //            }
        //        }

        //        //if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
        //        //{
        //        //    if (LayerMethod == "XTL" && !PLC.PLCStatus[14])
        //        //    {
        //        //        if (ErrorHandler != null)
        //        //        {
        //        //            ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_shutter_not_open").ToString());
        //        //            CheckTimer.Enabled = false;
        //        //            return;
        //        //        }
        //        //        //DepositWindow.Alarm("EGun Shutter");
        //        //    }
        //        //    else if (LayerMethod == "SOAK" && PLC.PLCStatus[14])
        //        //    {
        //        //        if (ErrorHandler != null)
        //        //        {
        //        //            ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_shutter_not_closed").ToString());
        //        //            CheckTimer.Enabled = false;
        //        //            return;
        //        //        }
        //        //        //DepositWindow.Alarm("EGun Shutter");
        //        //    }
        //        //}
        //        //else if (iEGunShutterNo == 1)
        //        //{
        //        //    if (LayerMethod == "S1BOAT" && !PLC.PLCStatus[13])
        //        //    {
        //        //        ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_boat_shutter_not_open").ToString());
        //        //        CheckTimer.Enabled = false;
        //        //        return;
        //        //    }
        //        //    else if (LayerMethod == "S2BOAT" && PLC.PLCStatus[13])
        //        //    {
        //        //        ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_boat_shutter_not_closed").ToString());
        //        //        CheckTimer.Enabled = false;
        //        //        return;
        //        //    }
        //        //}

        //        if (dRate > 0 && Xtal.dCurrentRate <= dRate * 0.1)
        //        {
        //            RateErrorCounter++;
        //        }
        //        else
        //        {
        //            RateErrorCounter = 0;
        //        }

        //        if (RateErrorCounter >= 10)
        //        {
        //            //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_deposit_rate_abnormal").ToString());
        //            //CheckTimer.Enabled = false;
        //            Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_deposit_rate_abnormal").ToString());
        //            return;
        //        }

        //        if (dEGunPower >= dReflectMaxPower)
        //        {
        //            PowerErrorCounter++;
        //        }
        //        else
        //        {
        //            PowerErrorCounter = 0;
        //        }
        //        if (PowerErrorCounter >= 10)
        //        {
        //            //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_exceed_max_power").ToString());
        //            //CheckTimer.Enabled = false;
        //            Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_exceed_max_power").ToString());
        //            return;
        //        }
        //    }

        //    iCheckSyncPoint = 0;
        //}

        private void CheckTimerTask()
        {
            if (PLC.iPLCAlarm != 0)
            {
                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_plc_alarm").ToString());
                return;
            }
            //switch signal for plc to check connection: 20241119 added by chiao
            if (bConnSignal)
            {
                PLC.ConnSignalOn();
            }
            else
            {
                PLC.ConnSignalOff();
            }
            bConnSignal = !bConnSignal;

            if (iMaxDepositTime > 0 && (dDepositTime / 60.0) >= iMaxDepositTime)
            {
                //if (ErrorHandler != null)
                //{
                //    ErrorHandler(ProcessErrorCode.PLC, App.Current.FindResource("error_exceed_max_deposit_time").ToString());
                //}
                //CheckTimer.Enabled = false;
                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_exceed_max_deposit_time").ToString());
                PLC.SetPlcAlarm(1);
                return;
            }

            if (Xtal.CrystalFail)
            {
                //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
                //CheckTimer.Enabled = false;
                Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
                PLC.SetPlcAlarm(1);
                return;
            }

            if (ProcessCurrentState == ProcessState.Deposit && (LayerMethod == "XTL" || LayerMethod == "TIME")
                && dDepositTime >= 5)
            {
                double emission = 0;
                if (iEGunShutterNo == PLC.EGun1Shutter)
                {
                    emission = PLC.dEGun1EmiCurrent;
                }
                else if (iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
                {
                    emission = PLC.dEGun2EmiCurrent;
                }

                if (emission < 10)
                {
                    PowerEmiCounter++;
                }
                else
                {
                    PowerEmiCounter = 0;
                }

            }

            if ((ProcessCurrentAction == ProcessAction.ControlEGun
                && (iEGunShutterNo == 0 || iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter)
                && dEGunTimeElapsed >= 5))
            {
                double emission = 0;
                if (iEGunShutterNo == PLC.EGun1Shutter)
                {
                    emission = PLC.dEGun1EmiCurrent;
                }
                else if (iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
                {
                    emission = PLC.dEGun2EmiCurrent;
                }

                if (emission < 10)
                {
                    PowerEmiCounter++;
                }
                else
                {
                    PowerEmiCounter = 0;
                }
            }

            if (PowerEmiCounter >= 10) // 20250703 revised by chiao: 放寬檢查次數 5->10，避免偶發警報
            {
                Alarm(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_fail").ToString() + "\r\n功率回授值:" + PLC.dEGun2EmiCurrent);
                PLC.SetPlcAlarm(1);
                return;
            }


            if (iIonSrcNo != 0)
            {
                if (dDepositTime > 3 && IonSrc.dEmissionCurrent <= 0)
                {
                    //ErrorHandler(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
                    Alarm(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
                    PLC.SetPlcAlarm(1);

                    return;
                }
            }

            if (ProcessCurrentAction == ProcessAction.ControlIonSrc)
            {
                if (LayerMethod == "CLEAN" && iIonSrcStep == 7 && dIonSrcTimeElapsed >= 3)
                {
                    if (IonSrc.dEmissionCurrent <= 0)
                    {
                        Alarm(ProcessErrorCode.IonSrc, App.Current.FindResource("error_ionsrc_fail").ToString());
                        PLC.SetPlcAlarm(1);
                        return;
                    }
                }
            }

            //if (ProcessCurrentState == ProcessState.Deposit && dDepositTime < 3)
            //{
            //    if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
            //    {
            //        if (LayerMethod == "XTL" && !PLC.PLCStatus[14])
            //        {
            //            PLC.Shutter2On();
            //        }
            //    }
            //    else if (iEGunShutterNo == 1)
            //    {
            //        if (LayerMethod == "S1BOAT" && !PLC.PLCStatus[13])
            //        {
            //            PLC.Shutter1On();
            //        }
            //        else if (LayerMethod == "S2BOAT" && PLC.PLCStatus[13])
            //        {
            //            PLC.Shutter1Off();
            //        }
            //    }
            //}

            if (ProcessCurrentState == ProcessState.Deposit && dDepositTime >= 3)
            {
                if ((PLC.dRotateSpeed < dRotateSpeed - 1 || PLC.dRotateSpeed > dRotateSpeed + 1))
                {
                    Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_rotate_speed_abnormal").ToString());
                    return;
                }

                if (PLC.dHeaterTemp < dHeaterTemp - 2)
                {
                    Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_temp_abnormal").ToString());
                    return;
                }

                if (dDepositTime > 10)  //20241219 added by chiao: 增加條件:十秒後才檢查氣體
                {

                    if ((iO2Method == 2 || iO2Method == 4) && dVacuumSet > 1) //20240805 revised by chiao: 因為定真空不檢查gas
                    {
                        if (PLC.dGasFlow < dVacuumSet * 0.5)
                        {
                            Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_gas_abnormal").ToString());
                            return;
                        }
                    }
                }


                //if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
                //{
                //    if (LayerMethod == "XTL" && !PLC.PLCStatus[14])
                //    {
                //        if (ErrorHandler != null)
                //        {
                //            ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_shutter_not_open").ToString());
                //            CheckTimer.Enabled = false;
                //            return;
                //        }
                //        //DepositWindow.Alarm("EGun Shutter");
                //    }
                //    else if (LayerMethod == "SOAK" && PLC.PLCStatus[14])
                //    {
                //        if (ErrorHandler != null)
                //        {
                //            ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_egun_shutter_not_closed").ToString());
                //            CheckTimer.Enabled = false;
                //            return;
                //        }
                //        //DepositWindow.Alarm("EGun Shutter");
                //    }
                //}
                //else if (iEGunShutterNo == 1)
                //{
                //    if (LayerMethod == "S1BOAT" && !PLC.PLCStatus[13])
                //    {
                //        ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_boat_shutter_not_open").ToString());
                //        CheckTimer.Enabled = false;
                //        return;
                //    }
                //    else if (LayerMethod == "S2BOAT" && PLC.PLCStatus[13])
                //    {
                //        ErrorHandler(ProcessErrorCode.EGun, App.Current.FindResource("error_boat_shutter_not_closed").ToString());
                //        CheckTimer.Enabled = false;
                //        return;
                //    }
                //}

                //if (dRate > 0 && Xtal.dCurrentRate <= dRate * 0.1)
                //{
                //    RateErrorCounter++;
                //}
                //else
                //{
                //    RateErrorCounter = 0;
                //}
                if (dRate > 0 && dDepositTime >= 20)
                {
                    if (dDensity > 3)
                    {
                        if (Xtal.dCurrentRate < dRate * 0.65 || Xtal.dCurrentRate > dRate * 1.35)
                        {
                            RateErrorCounter++;
                        }
                        else
                        {
                            RateErrorCounter = 0;
                        }
                    }
                    else
                    {
                        if (Xtal.dCurrentRate < dRate * 0.4 || Xtal.dCurrentRate > dRate * 1.6)
                        {
                            RateErrorCounter++;
                        }
                        else
                        {
                            RateErrorCounter = 0;
                        }
                    }
#if BIAS
                    if (iIonSrcNo != 0 && dBiasVoltage > 0) //20241009 added by chiao
                    {

                        if (PLC.dBiasVoltage == 0 || PLC.dBiasVoltage < dBiasVoltage * 0.5 || PLC.dBiasVoltage > dBiasVoltage * 1.5)
                        {
                            Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_bias_abnormal").ToString());
                            return;
                        }
                    }
#endif
                }

                if (RateErrorCounter >= 10)
                {
                    //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_deposit_rate_abnormal").ToString());
                    //CheckTimer.Enabled = false;
                    Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_deposit_rate_abnormal").ToString());
                    return;
                }

                if (dEGunPower >= dReflectMaxPower)
                {
                    PowerErrorCounter++;
                }
                else
                {
                    PowerErrorCounter = 0;
                }
                if (PowerErrorCounter >= 10)
                {
                    //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_exceed_max_power").ToString());
                    //CheckTimer.Enabled = false;
                    Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_exceed_max_power").ToString());
                    return;
                }
            }
        }

        //private void StopProcessTimer()
        //{
        //    if (ProcessTimer.Enabled)
        //    {
        //        ProcessTimer.Enabled = false;
        //        //ProcessTimer.Stop();
        //        while (Interlocked.CompareExchange(ref iProcessSyncPoint, -1, 0) != 0)
        //        {
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        //private void StopCheckTimer()
        //{
        //    if (CheckTimer.Enabled)
        //    {
        //        CheckTimer.Enabled = false;
        //        while (Interlocked.CompareExchange(ref iCheckSyncPoint, -1, 0) != 0)
        //        {
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        //private void StopEGunTimer()
        //{
        //    if (EGunTimer.Enabled)
        //    {
        //        EGunTimer.Enabled = false;
        //        while (Interlocked.CompareExchange(ref iEGunSyncPoint, -1, 0) != 0)
        //        {
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        //private void StopIonSrcTimer()
        //{
        //    if (IonSrcTimer.Enabled)
        //    {
        //        IonSrcTimer.Enabled = false;
        //        while (Interlocked.CompareExchange(ref iIonSrcSyncPoint, -1, 0) != 0)
        //        {
        //            Thread.Sleep(WAIT_INTERVAL);
        //        }
        //    }
        //}

        private void DoProcess()
        {
            //dCurrentVacuum = PLC.dChamberVacuum;
            iCurrentPumpTime = PLC.iPumpTime;

            if (ProcessCurrentState == ProcessState.Initial)
            {
                if (XtalCurrentState == XtalState.Ready && PLCCurrentState == PLCState.Ready
                    && IonSrcCurrentState == IonSrcState.Ready)
                {
                    ChangeProcessState(ProcessState.Ready);
                }
            }
            else if (ProcessCurrentState == ProcessState.Ready)
            {
                if (iCurrentLayer <= 0)
                {
                    iLastLayer = iCurrentLayer = 1;
                }

                SetProcessParameters();
                SetLayerParameters(iCurrentLayer);
                SetEGunParameters(iEGunNo);
                SetIonSrcParameters(iIonSrcNo);

                //switch (LayerMethod)
                //{
                //    case "XTL":
                //        PreDepositActions = XTLActions;
                //        break;
                //    case "SOAK":
                //        PreDepositActions = SOAKActions;
                //        break;
                //    case "CLEAN":
                //        PreDepositActions = CLEANActions;
                //        break;
                //    case "TIME":
                //        PreDepositActions = TIMEActions;
                //        break;
                //    case "S1BOAT":
                //        PreDepositActions = S1BOATActions;
                //        break;
                //    case "S2BOAT":
                //        PreDepositActions = S2BOATActions;
                //        break;
                //}
                InitActionList();

                ChangeProcessState(ProcessState.PreDeposit);
            }
            else if (ProcessCurrentState == ProcessState.PreDeposit)
            {
                if (PLCCurrentState == PLCState.Ready)
                {
                    PLC.PLCPump(true);
                }

                DoPreDepositProcess();
            }
            else if (ProcessCurrentState == ProcessState.Deposit)
            {
                if (LayerMethod == "XTL" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT"
                    || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT" || LayerMethod == "TIME")
                {
                    DoDepositProcess();
                }
                else
                {
                    ChangeProcessState(ProcessState.PostDeposit);
                }
            }
            else if (ProcessCurrentState == ProcessState.PostDeposit)
            {
                DoPostDepositProcess();
            }
            else if (ProcessCurrentState == ProcessState.Idle)
            {
            }
            else if (ProcessCurrentState == ProcessState.Paused)
            {
            }
        }

        private void SetProcessParameters()
        {
            if (IsConfigDataChanged)
            {
                ConfigMap.Clear();
                ProcessMap.Clear();
                LayerData.Clear();

                ReadConfigFile();
                ReadProcessFile();

                IsConfigDataChanged = false;
            }

            int iValue;
            double dValue;
            string sValue;
            if (ConfigMap.TryGetValue("PumpTime", out sValue) //使用Config.txt的預設值(如果製程檔沒有設定)
                && int.TryParse(sValue, out iValue))
            {
                iPumpTimeSet = iValue;
            }
            if (ConfigMap.TryGetValue("StartVacuum", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dStartVacuum = dValue;
            }
            if (ConfigMap.TryGetValue("XtalLife", out sValue)
                && int.TryParse(sValue, out iValue))
            {
                iXtalLife = iValue;
            }
            if (ConfigMap.TryGetValue("PolycoldTemp", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dPolycoldTemp = dValue;
            }
            if (ConfigMap.TryGetValue("HeaterTempMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dHeaterTempMax = dValue;
            }
            if (ConfigMap.TryGetValue("RotateSpeed", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dRotateSpeed = dValue;
            }
            //if (ConfigMap.TryGetValue("IonSrcShutterDelay", out sValue)
            //    && int.TryParse(sValue, out iValue))
            //{
            //    iIonSrcAdvance = iValue;
            //}
            if (ConfigMap.TryGetValue("PreDepositThicknessMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dPreDepositThicknessMax = dValue;
            }
            if (ConfigMap.TryGetValue("PreDepositThicknessMin", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dPreDepositThicknessMin = dValue;
            }
            if (ConfigMap.TryGetValue("RateControlDelay", out sValue)
                && int.TryParse(sValue, out iValue))
            {
                iRateControlDelay = iValue;
            }
            if (ProcessMap.TryGetValue("TotalRatio", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dTotalRatio = dValue;
            }
            if (ProcessMap.TryGetValue("PumpTime", out sValue) //使用Process.txt的設定值覆蓋Config.txt的預設值(以製程檔的設定為主)
                && int.TryParse(sValue, out iValue))
            {
                iPumpTimeSet = iValue;
            }
            if (ProcessMap.TryGetValue("ChamberTemp", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dHeaterTemp = dValue;
            }
            //if (ProcessMap.TryGetValue("IonSrcDelay", out sValue)
            //    && int.TryParse(sValue, out iValue))
            //{
            //    iIonSrcDelay = iValue;
            //}
            if (ProcessMap.TryGetValue("TotalLayers", out sValue)
                && int.TryParse(sValue, out iValue))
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
            if (ConfigMap.TryGetValue("PowerIncrement", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dPowerIncrement = dValue;
            }
            if (ConfigMap.TryGetValue("O2Factor", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dO2Coefficient = dValue;
            }
            if (ConfigMap.TryGetValue("EGunLowFactor", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunLowReflectCoefficient = dValue;
            }
            if (ConfigMap.TryGetValue("EGunHighFactor", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunHighReflectCoefficient = dValue;
            }
            if (ConfigMap.TryGetValue("EGunHighMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunHighReflectMaxPower = dValue;
            }
            if (ConfigMap.TryGetValue("EGunHighMin", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunHighReflectMinPower = dValue;
            }
            if (ConfigMap.TryGetValue("EGunLowMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunLowReflectMaxPower = dValue;
            }
            if (ConfigMap.TryGetValue("EGunLowMin", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dEGunLowReflectMinPower = dValue;
            }
            if (ConfigMap.TryGetValue("BoatLowFactor", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatLowReflectCoefficient = dValue;
            }
            if (ConfigMap.TryGetValue("BoatHighFactor", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatHighReflectCoefficient = dValue;
            }
            if (ConfigMap.TryGetValue("BoatHighMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatHighReflectMaxPower = dValue;
            }
            if (ConfigMap.TryGetValue("BoatHighMin", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatHighReflectMinPower = dValue;
            }
            if (ConfigMap.TryGetValue("BoatLowMax", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatLowReflectMaxPower = dValue;
            }
            if (ConfigMap.TryGetValue("BoatLowMin", out sValue)
                && double.TryParse(sValue, out dValue))
            {
                dBoatLowReflectMinPower = dValue;
            }
            if (ConfigMap.TryGetValue("ConnChecktime", out sValue)
                && int.TryParse(sValue, out iValue))
            {
                iConnChecktime = iValue;
            }
        }

        private void SetLayerParameters(int layer)
        {
            if (IsProcessDataChanged)
            {
                ProcessMap.Clear();
                LayerData.Clear();

                ReadProcessFile();

                IsProcessDataChanged = false;
            }

            string[] data = LayerData[layer].Split(' ');

            int iValue;
            double dValue;
            Material = data[1];
            if (double.TryParse(data[2], out dValue))
            {
                dFinalThickness = dValue;
            }
            if (double.TryParse(data[3], out dValue))
            {
                dTooling = dValue;
            }
            LayerMethod = data[4];
            if (LayerMethod == "XTL" || LayerMethod == "TIME")
            {
                DepositSource = "EGun";
            }
            else if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
            {
                DepositSource = LayerMethod;
            }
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

            //if (LayerMethod != "CLEAN" && LayerMethod != "SOAK")
            //{
            //    dFinalThickness *= (dTooling * dTotalRatio);
            //}
            if (LayerMethod == "XTL" || LayerMethod == "TIME")
            {
                dFinalThickness *= (dTooling * dTotalRatio);
            }
            else if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
            {
                dFinalThickness *= (dTooling);
            }
        }

		private void SetSweepParameters(int sweepNo)
		{
			VCUtils.Log($"執行SetSweepParameters: sweepNo={sweepNo}, SweepTimerExists={TimerManager.TimerExists(SweepTimerID)}", DeviceType.AutoCoater); // 20250916 added by Brian

			if (sweepNo == 0 || TimerManager.TimerExists(SweepTimerID))
			{
				VCUtils.Log($"SetSweepParameters: 提前返回 - sweepNo={sweepNo}, SweepTimerExists={TimerManager.TimerExists(SweepTimerID)}", DeviceType.AutoCoater); // 20250916 added by Brian
				return;
			}

			// 20250916 簡化邏輯：需要參數時檢查資料是否有效，無效就重新載入 by Brian
			bool shouldReload = (SweepData == null || SweepData.Count == 0 || sweepNo >= SweepData.Count || IsSweepDataChanged);

			//VCUtils.Log($"SetSweepParameters: shouldReload={shouldReload}, SweepData.Count={SweepData?.Count ?? -1}, sweepNo={sweepNo}", DeviceType.AutoCoater); // 20250916 added by Brian
			//VCUtils.Log($"SetSweepParameters: IsSweepDataChanged={IsSweepDataChanged}, ProcessState={ProcessCurrentState}", DeviceType.AutoCoater); // 20250916 added by Brian

			if (shouldReload)
			{
				VCUtils.Log("SetSweepParameters: 開始重新載入掃描檔案", DeviceType.AutoCoater); // 20250916 added by Brian
				SweepData.Clear();
				SweepMap.Clear();

				ReadSweepFile(SWEEP_FILE, CONFIG_DELIMITER); // 20250916 修正：應該讀取SWEEP_FILE而非IONSRC_FILE by Brian

				IsSweepDataChanged = false;
				VCUtils.Log($"SetSweepParameters: 檔案載入完成，SweepData.Count={SweepData?.Count ?? -1}", DeviceType.AutoCoater); // 20250916 added by Brian
			}

			if (SweepData == null || sweepNo >= SweepData.Count)
			{
				VCUtils.Log($"SetSweepParameters: 錯誤 - SweepData為空或索引超範圍，sweepNo={sweepNo}, Count={SweepData?.Count ?? -1}", DeviceType.AutoCoater); // 20250916 added by Brian
				return;
			}

			string[] data = SweepData[sweepNo].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			VCUtils.Log($"SetSweepParameters: 讀取Sweep{sweepNo}資料: {SweepData[sweepNo]}", DeviceType.AutoCoater); // 20250916 added by Brian

			if (data.Length < 2)
				return;

			int iValue;
			float fValue;
			double dValue;
			// data[0]=序號，判斷是否有材料名稱欄位
			int d = 1; // 預設無材料名稱
			if (data.Length > 1 && !double.TryParse(data[1], out dValue))
			{
				d = 2; // data[1] 不是數字，視為材料名稱
			}

			if (data.Length > d && float.TryParse(data[d], out fValue))
				fXP = fValue;
			if (data.Length > d + 1 && float.TryParse(data[d + 1], out fValue))
				fXS = fValue;
			if (data.Length > d + 2 && float.TryParse(data[d + 2], out fValue))
				fYP = fValue;
			if (data.Length > d + 3 && float.TryParse(data[d + 3], out fValue))
				fYS = fValue;
			if (data.Length > d + 4 && float.TryParse(data[d + 4], out fValue))
				fR = fValue;
			if (data.Length > d + 5 && float.TryParse(data[d + 5], out fValue))
				fT = fValue;
			if (data.Length > d + 6 && int.TryParse(data[d + 6], out iValue))
				iN = iValue;

			VCUtils.Log($"SetSweepParameters: 參數設定完成 - XP={fXP}, YP={fYP}, XS={fXS}, YS={fYS}, R={fR}, T={fT}, N={iN}", DeviceType.AutoCoater); // 20250916 added by Brian
		}
		private void SetEGunParameters(int egun)
        {
            if (egun == 0)
            {
                return;
            }

            if (IsEGunDataChanged)
            {
                EGunMap.Clear();
                EGunData.Clear();

                ReadEGunFile(EGUN_FILE, CONFIG_DELIMITER);

                IsEGunDataChanged = false;
            }

            string[] data = EGunData[egun].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (data.Length < 2)
                return;

            int iValue;
            double dValue;
            // data[0]=序號，判斷是否有材料名稱欄位
            int d = 1; // 預設無材料名稱
            if (data.Length > 1 && !double.TryParse(data[1], out dValue))
            {
                d = 2; // data[1] 不是數字，視為材料名稱
            }

            if (data.Length > d && int.TryParse(data[d], out iValue))
                iTR1 = iValue;
            if (data.Length > d + 1 && int.TryParse(data[d + 1], out iValue))
                iTS1 = iValue;
            if (data.Length > d + 2 && int.TryParse(data[d + 2], out iValue))
                iTR2 = iValue;
            if (data.Length > d + 3 && int.TryParse(data[d + 3], out iValue))
                iTS2 = iValue;
            if (data.Length > d + 4 && int.TryParse(data[d + 4], out iValue))
                iTR3 = iValue;
            if (data.Length > d + 5 && int.TryParse(data[d + 5], out iValue))
                iTS3 = iValue;
            if (data.Length > d + 6 && double.TryParse(data[d + 6], out dValue))
                dPW1 = dValue;
            if (data.Length > d + 7 && double.TryParse(data[d + 7], out dValue))
                dPW2 = dValue;
            if (data.Length > d + 8 && double.TryParse(data[d + 8], out dValue))
                dPW3 = dValue;
            if (data.Length > d + 9 && int.TryParse(data[d + 9], out iValue))
                iSW1 = iValue;
            if (data.Length > d + 10 && int.TryParse(data[d + 10], out iValue))
                iSW2 = iValue;
            if (data.Length > d + 11 && int.TryParse(data[d + 11], out iValue))
                iSW3 = iValue;
            if (data.Length > d + 12 && int.TryParse(data[d + 12], out iValue))
                iEGunShutterNo = iValue;
            if (data.Length > d + 13 && int.TryParse(data[d + 13], out iValue))
                iMasker = iValue;
            if (data.Length > d + 14 && double.TryParse(data[d + 14], out dValue))
                dRate = dValue;
            if (data.Length > d + 15 && double.TryParse(data[d + 15], out dValue))
                dDensity = dValue;
            if (data.Length > d + 16 && double.TryParse(data[d + 16], out dValue))
                dZFactor = dValue;
        }
		private void ReadSweepFile(string sweepFile, string delimiter)
		{
			FileStream fs = null;
			StreamReader sr = null;
			try
			{
				fs = new FileStream(sweepFile, FileMode.Open);
				sr = new StreamReader(fs);
				string line;
				string[] words;
				while ((line = sr.ReadLine()) != null)
				{
					words = line.Split(delimiter.ToCharArray());
					if (words.Length == 2)
					{
						SweepMap.Add(words[0], words[1]);
					}
				}

				// Read Sweep data.
				//  index:      0     1    2  3  4  5  6  7  8
				// column: DataNo Name XP  XS YP YS  R  T  N
				string value = string.Empty;
				int total = 0;
				if (SweepMap.TryGetValue("TotalSweep", out value) && int.TryParse(value, out total))
				{
					SweepData = new List<string>(total + 1);
					for (int i = 0; i < total + 1; i++)
					{
						SweepData.Add(string.Empty);
					}
					foreach (KeyValuePair<string, string> pair in SweepMap)
					{
						if (pair.Key.StartsWith("Sweep"))
						{
							string[] tokens = pair.Value.Split(' ');
							int index = 0;
							if (int.TryParse(tokens[0], out index))
							{
								SweepData[index] = pair.Value;
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				VCUtils.Log("DepositProcess -> ReadSweepFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

		private void ReadEGunFile(string egunFile, string delimiter)
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(egunFile, FileMode.Open);
                sr = new StreamReader(fs);
                string line;
                string[] words;
                while ((line = sr.ReadLine()) != null)
                {
                    words = line.Split(delimiter.ToCharArray());
                    if (words.Length == 2)
                    {
                        EGunMap.Add(words[0], words[1]);
                    }
                }

                // Read EGun data.
                //  index:      0   1   2   3   4   5   6   7   8   9  10  11  12        13     14   15      16      17
                // column: DataNo TR1 TS1 TR2 TS2 TR3 TS3 PW1 PW2 PW3 SC1 SC2 SC3 ShutterNo Masker Rate Density ZFactor
                string value = string.Empty;
                int total = 0;
                if (EGunMap.TryGetValue("TotalEGun", out value) && int.TryParse(value, out total))
                {
                    EGunData = new List<string>(total + 1);
                    for (int i = 0; i < total + 1; i++)
                    {
                        EGunData.Add(string.Empty);
                    }
                    foreach (KeyValuePair<string, string> pair in EGunMap)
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
                VCUtils.Log("DepositProcess -> ReadEGunFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void SetIonSrcParameters(int ionsrc)
        {
            if (ionsrc == 0)
            {
                return;
            }

            if (IsIonSrcDataChanged)
            {
                IonSrcData.Clear();
                IonSrcMap.Clear();

                ReadIonSrcFile(IONSRC_FILE, CONFIG_DELIMITER);

                IsIonSrcDataChanged = false;
            }

            string[] data = IonSrcData[ionsrc].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (data.Length < 2)
            {
                VCUtils.Log("SetIonSrcParameters: data length insufficient (" + data.Length + ")", DeviceType.AutoCoater);
                return;
            }

            int iValue;
            double dValue;
            // data[0]=序號，判斷是否有材料名稱欄位
            int d = 1; // 預設無材料名稱
            if (data.Length > 1 && !double.TryParse(data[1], out dValue))
            {
                d = 2; // data[1] 不是數字，視為材料名稱
            }

            if (data.Length > d && double.TryParse(data[d], out dValue)) //讀取Ar流量
                dArFlow = dValue;
            if (data.Length > d + 1 && double.TryParse(data[d + 1], out dValue)) //讀取O2流量
                dO2Flow = dValue;
            if (data.Length > d + 2 && double.TryParse(data[d + 2], out dValue)) //讀取中和器電流
                dNeutralizerCurrent = dValue;
            if (data.Length > d + 3 && double.TryParse(data[d + 3], out dValue)) //讀取陽極電壓
                dAnodeVoltage = dValue;
            if (data.Length > d + 4 && double.TryParse(data[d + 4], out dValue)) //讀取陽極電流
                dAnodeCurrent = dValue;
            if (data.Length > d + 5 && int.TryParse(data[d + 5], out iValue)) //讀取調整時間
                iAdjustTime = iValue;
            if (data.Length > d + 6 && int.TryParse(data[d + 6], out iValue)) //讀取主通道
                iMasterChannel = iValue;
            if (data.Length > d + 7 && int.TryParse(data[d + 7], out iValue)) //讀取開遮板
                iOpenIonSrcShutter = iValue;
            if (data.Length > d + 8 && int.TryParse(data[d + 8], out iValue)) //讀取關遮板
                iCloseIonSrcShutter = iValue;
            if (data.Length > d + 9 && int.TryParse(data[d + 9], out iValue)) //讀取關離子源
                iBeamOff = iValue;
            if (data.Length > d + 10 && int.TryParse(data[d + 10], out iValue)) //讀取鍍前延遲
                iIonSrcAdvance = iValue;
            if (data.Length > d + 11 && int.TryParse(data[d + 11], out iValue)) //讀取鍍後延遲
                iIonSrcDelay = iValue;
#if BIAS
            if (data.Length > d + 12 && int.TryParse(data[d + 12], out iValue)) //20241009 added by chiao
                dBiasVoltage = iValue;
            if (data.Length > d + 13 && int.TryParse(data[d + 13], out iValue)) //20241120 added by chiao
                dBiasCurrent = iValue;
            if (data.Length > d + 14 && int.TryParse(data[d + 14], out iValue)) //20241120 added by chiao
                dBiasPower = iValue;
#endif
        }

        private void ReadIonSrcFile(string ionsrcFile, string delimiter)
        {
            FileStream fs = null;
            StreamReader sr = null;
            try
            {
                fs = new FileStream(ionsrcFile, FileMode.Open);
                sr = new StreamReader(fs);
                string line;
                string[] words;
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
                VCUtils.Log("DepositProcess -> ReadIonSrcFile(): " + ex.ToString(), DeviceType.AutoCoater);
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

        private void DoPreDepositProcess()
        {
            //if (iActionIndex >= PreDepositActions.Length)
            if (iActionIndex >= PreDepositActionList.Length)
            {
                iActionIndex = 0;

                ChangeProcessState(ProcessState.Deposit);
                ChangeProcessAction(ProcessAction.InDeposit);

                if (!TotalDepositStopwatch.IsRunning)
                {
                    TotalDepositStopwatch.Restart();
                }
                return;
            }

            if (!IsLayerStarted)
            {
                //dDepositRate = Xtal.dCurrentRate;
                //dDepositVacuum = PLC.dChamberVacuum;
                iRateDevCounter = iVacuumDevCounter = 0;
                dRateDev = dVacuumDev = 0;

                SetProcessParameters();
                SetLayerParameters(iCurrentLayer);
                SetEGunParameters(iEGunNo);
                SetIonSrcParameters(iIonSrcNo);
                if (dRate <= 0)
                {
                    IsRateControlEnabled = false;
                    //DepositWindow.btnRateControl.Content = App.Current.FindResource("button_manual").ToString();
                }
                else
                {
                    IsRateControlEnabled = true;
                    //DepositWindow.btnRateControl.Content = App.Current.FindResource("button_auto").ToString();
                }

                if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    if (dDensity > 3)
                    {
                        dReflectCoefficient = dBoatHighReflectCoefficient;
                        dReflectMaxPower = dBoatHighReflectMaxPower;
                        dReflectMinPower = dBoatHighReflectMinPower;
                    }
                    else
                    {
                        dReflectCoefficient = dBoatLowReflectCoefficient;
                        dReflectMaxPower = dBoatLowReflectMaxPower;
                        dReflectMinPower = dBoatLowReflectMinPower;
                    }
                }
                else if (LayerMethod == "XTL" || LayerMethod == "TIME")
                {
                    if (dDensity > 3)
                    {
                        dReflectCoefficient = dEGunHighReflectCoefficient;
                        dReflectMaxPower = dEGunHighReflectMaxPower;
                        dReflectMinPower = dEGunHighReflectMinPower;
                    }
                    else
                    {
                        dReflectCoefficient = dEGunLowReflectCoefficient;
                        dReflectMaxPower = dEGunLowReflectMaxPower;
                        dReflectMinPower = dEGunLowReflectMinPower;
                    }
                }

                //switch (LayerMethod)
                //{
                //    case "XTL":
                //        PreDepositActions = XTLActions;
                //        break;
                //    case "SOAK":
                //        PreDepositActions = SOAKActions;
                //        break;
                //    case "CLEAN":
                //        PreDepositActions = CLEANActions;
                //        break;
                //    case "TIME":
                //        PreDepositActions = TIMEActions;
                //        break;
                //    case "S1BOAT":
                //        PreDepositActions = S1BOATActions;
                //        break;
                //    case "S2BOAT":
                //        PreDepositActions = S2BOATActions;
                //        break;
                //}
                InitActionList();
                IsLayerStarted = true;
                PLC.ProcOn();
            }

            if (IsVacuumControlEnabled)
            {
                VacuumControl();
            }

            PreDepositActionList[iActionIndex]();
            //switch (PreDepositActions[iActionIndex])
            //{
            //    case ProcessAction.CheckPumpTime:
            //        ChangeProcessAction(ProcessAction.CheckPumpTime);
            //        CheckPumpTime();
            //        break;
            //    case ProcessAction.CheckVacuum:
            //        ChangeProcessAction(ProcessAction.CheckVacuum);
            //        CheckVacuum();
            //        break;
            //    case ProcessAction.OpenO2Valve:
            //        ChangeProcessAction(ProcessAction.OpenO2Valve);
            //        OpenO2Valve();
            //        break;
            //    case ProcessAction.EGunPowerOn:
            //        ChangeProcessAction(ProcessAction.EGunPowerOn);
            //        EGunPowerOn();
            //        break;
            //    case ProcessAction.ControlCrucible:
            //        ChangeProcessAction(ProcessAction.ControlCrucible);
            //        ControlCrucible();
            //        break;
            //    case ProcessAction.ControlMasker:
            //        ChangeProcessAction(ProcessAction.ControlMasker);
            //        ControlMasker();
            //        break;
            //    case ProcessAction.ControlXtal:
            //        ChangeProcessAction(ProcessAction.ControlXtal);
            //        ControlXtal();
            //        break;
            //    case ProcessAction.O2PreSend:
            //        ChangeProcessAction(ProcessAction.O2PreSend);
            //        O2PreSend();
            //        break;
            //    case ProcessAction.CheckEnvironment:
            //        ChangeProcessAction(ProcessAction.CheckEnvironment);
            //        CheckEnvironment();
            //        break;
            //    case ProcessAction.ControlGas:
            //        ChangeProcessAction(ProcessAction.ControlGas);
            //        ControlGas();
            //        break;
            //    case ProcessAction.ControlIonSrc:
            //        ChangeProcessAction(ProcessAction.ControlIonSrc);
            //        ControlIonSrc();
            //        break;
            //    case ProcessAction.CheckCrucible:
            //        ChangeProcessAction(ProcessAction.CheckCrucible);
            //        CheckCrucible();
            //        break;
            //    case ProcessAction.ControlEGun:
            //        ChangeProcessAction(ProcessAction.ControlEGun);
            //        ControlEGun();
            //        break;
            //    case ProcessAction.OpenShutter:
            //        ChangeProcessAction(ProcessAction.OpenShutter);
            //        OpenShutter();
            //        break;
            //    default:
            //        break;
            //}
        }

        private void DoDepositProcess()
        {
            dDepositTime = LayerDepositStopwatch.ElapsedMilliseconds / 1000.0;
            //dTotalDepositTime = TotalDepositStopwatch.ElapsedMilliseconds / 1000.0;

            // Filter
            //if (dDepositTime < 5)
            //{
            //    dDepositRate = Xtal.dCurrentRate;
            //}
            //else
            //{
            //    dRateDev = Xtal.dCurrentRate - dDepositRate;
            //    if (Math.Abs(dRateDev) <= dRate * 0.2 || Math.Abs(dRateDev) <= 1)
            //    {
            //        dDepositRate += dRateDev;
            //        iRateDevCounter = 0;
            //    }
            //    else if (iRateDevCounter <= 2)
            //    {
            //        iRateDevCounter++;
            //    }
            //    else
            //    {
            //        dDepositRate += dRateDev;
            //        iRateDevCounter++;
            //    }
            //}

            //dVacuumDev = PLC.dChamberVacuum - dDepositVacuum;
            //if (Math.Abs(dVacuumDev) <= dDepositVacuum * 0.1)
            //{
            //    dDepositVacuum += dVacuumDev;
            //    iVacuumDevCounter = 0;
            //}
            //else if (iVacuumDevCounter <= 5)
            //{
            //    iVacuumDevCounter++;
            //}
            //else
            //{
            //    dDepositVacuum += dVacuumDev;
            //    iVacuumDevCounter++;
            //}
            // Filter

            if (XtalCurrentState == XtalState.Ready)
            {
                Xtal.StartXtal();
            }
            else if (XtalCurrentState == XtalState.Deposit)
            {
                if (!IsManualControlled)
                {
                    if (LayerMethod != "TIME")
                    {
                        Xtal.InDeposit();
                        if (Xtal.dCurrentThickness >= dFinalThickness)
                        {
                            DepositStop();
                        }
                    }
                    else if (dDepositTime >= dFinalThickness)
                    {
                        ChangeProcessState(ProcessState.PostDeposit);
                    }
                }
            }
            else if (XtalCurrentState == XtalState.Idle)
            {
                //Thread t = new Thread(StopCheckTimer);
                //t.Start();
                //t.Join();
                ChangeProcessState(ProcessState.PostDeposit);
            }

            if (IsRateControlEnabled)
            {
                RateControl();
            }
            //if (IsVacuumControlEnabled)
            if (iO2Method == 1 || iO2Method == 3)
            {
                //IsVacuumControlEnabled = true;
                VacuumControl();
            }

            WriteDataLog(dDepositTime);
        }

        private void DepositStop()
        {
            if (iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
            {
                PLC.ShutterClose(iEGunShutterNo);
                PLC.SetEGunPower(iEGunShutterNo, 0);
            }
            else if (iEGunShutterNo == PLC.BoatShutter && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT"))
            {
                PLC.ShutterClose(PLC.BoatShutter);
                PLC.SetBoatPower(0);
                if (LayerMethod == "S1BOAT")
                {
                    PLC.BoatS1Off();
                }
                else if (LayerMethod == "S2BOAT")
                {
                    PLC.BoatS2Off();
                }
                else if (LayerMethod == "S3BOAT")
                {
                    PLC.BoatS3Off();
                }
                else if (LayerMethod == "S4BOAT")
                {
                    PLC.BoatS4Off();
                }
            }
        }

        private void RateControl()
        {
            if (dRate == 0)
            {
                return;
            }

            if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
            {
                if (dDensity > 3)
                {
                    dReflectCoefficient = dBoatHighReflectCoefficient;
                    dReflectMaxPower = dBoatHighReflectMaxPower;
                    dReflectMinPower = dBoatHighReflectMinPower;
                }
                else
                {
                    dReflectCoefficient = dBoatLowReflectCoefficient;
                    dReflectMaxPower = dBoatLowReflectMaxPower;
                    dReflectMinPower = dBoatLowReflectMinPower;
                }
            }
            else if (LayerMethod == "XTL" || LayerMethod == "TIME")
            {
                if (dDensity > 3)
                {
                    dReflectCoefficient = dEGunHighReflectCoefficient;
                    dReflectMaxPower = dEGunHighReflectMaxPower;
                    dReflectMinPower = dEGunHighReflectMinPower;
                }
                else
                {
                    dReflectCoefficient = dEGunLowReflectCoefficient;
                    dReflectMaxPower = dEGunLowReflectMaxPower;
                    dReflectMinPower = dEGunLowReflectMinPower;
                }
            }

            if (PIDControlIsEnabled) //20241008 added by chiao: test PID
            {
                GetPID();
                if (dDensity > 3)
                {
                    //HighReflectRateControl();
                    HighReflectRatePIDControl(); //20241008 added by chiao: test PID
                }
                else
                {
                    //LowReflectRateControl();
                    LowReflectRatePIDControl(); //20241008 added by chiao: test PID
                }
            }
            else
            {
                if (dDensity > 3)
                {
                    HighReflectRateControl();
                }
                else
                {
                    LowReflectRateControl();
                }
            }

            //if (dDensity > 3)
            //{
            //    //HighReflectRateControl();
            //    HighReflectRatePIDControl(); //20241008 added by chiao: test PID
            //}
            //else
            //{
            //    //LowReflectRateControl();
            //    LowReflectRatePIDControl(); //20241008 added by chiao: test PID
            //}
        }
        private void GetPID()
        {
            dCurRate = Xtal.dCurrentRate;
            dCurError = dCurRate - dPrevRate;

            dP = kp * dCurError;
            dI = dI + ki * dDepositTime * ((dCurError + dPrevError) / 2);
            dD = kd * (dCurError - dPrevError) / dDepositTime;
            dPID = dP + dI + dD;

            dPrevRate = dCurRate;
            dPrevError = dCurError;
        }
        private void HighReflectRatePIDControl()
        {
            if (dDepositTime <= iRateControlDelay)
            {
                return;
            }

            double powerUpdate = 0;
            double dev = Xtal.dCurrentRate - dRate;
            if (dev > dRate * 0.1)
            {
                powerUpdate = dEGunPowerUpdate - 0.25 * dPID;
            }
            else if (dev > 0)
            {
                powerUpdate = dEGunPowerUpdate - 0.05 * dPID;
            }
            else if (dev < dRate * -0.1)
            {
                powerUpdate = dEGunPowerUpdate + 0.25 * dPID;
            }
            else if (dev < 0)
            {
                powerUpdate = dEGunPowerUpdate + 0.05 * dPID;
            }

            if (powerUpdate > dReflectMaxPower)
            {
                powerUpdate = dReflectMaxPower;
            }
            else if (powerUpdate < dReflectMinPower)
            {
                powerUpdate = dReflectMinPower;
            }

            if (powerUpdate > 0)
            {
                dEGunPower = dEGunPowerUpdate = powerUpdate;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPowerUpdate);
            }
        }
        private void LowReflectRatePIDControl()
        {
            if (dDepositTime <= iRateControlDelay)
            {
                return;
            }

            double powerUpdate = 0;
            double dev = Xtal.dCurrentRate - dRate;
            if (dev > dRate * 0.2)
            {
                powerUpdate = dEGunPowerUpdate - 0.4 * dPID;
            }
            else if (dev > dRate * 0.1)
            {
                powerUpdate = dEGunPowerUpdate - 0.15 * dPID;
            }
            else if (dev > 0)
            {
                powerUpdate = dEGunPowerUpdate - 0.05 * dPID;
            }
            else if (dev < dRate * -0.2)
            {
                powerUpdate = dEGunPowerUpdate + 0.4 * dPID;
            }
            else if (dev < dRate * -0.1)
            {
                powerUpdate = dEGunPowerUpdate + 0.15 * dPID;
            }
            else if (dev < 0)
            {
                powerUpdate = dEGunPowerUpdate + 0.15 * dPID;
            }

            if (powerUpdate > dReflectMaxPower)
            {
                powerUpdate = dReflectMaxPower;
            }
            else if (powerUpdate < dReflectMinPower)
            {
                powerUpdate = dReflectMinPower;
            }

            if (powerUpdate > 0)
            {
                dEGunPower = dEGunPowerUpdate = powerUpdate;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPowerUpdate);
            }
        }
        private void HighReflectRateControl()
        {
            if (dDepositTime <= iRateControlDelay)
            {
                return;
            }

            double powerUpdate = 0;
            double dev = Xtal.dCurrentRate - dRate;
            if (dev > dRate * 0.1)
            {
                powerUpdate = dEGunPowerUpdate - 0.25 * (Xtal.dCurrentRate - dRate) * dReflectCoefficient;
            }
            else if (dev > 0)
            {
                powerUpdate = dEGunPowerUpdate - 0.05 * (Xtal.dCurrentRate - dRate) * dReflectCoefficient;
            }
            else if (dev < dRate * -0.1)
            {
                powerUpdate = dEGunPowerUpdate + 0.25 * (dRate - Xtal.dCurrentRate) * dReflectCoefficient;
            }
            else if (dev < 0)
            {
                powerUpdate = dEGunPowerUpdate + 0.05 * (dRate - Xtal.dCurrentRate) * dReflectCoefficient;
            }

            if (powerUpdate > dReflectMaxPower)
            {
                powerUpdate = dReflectMaxPower;
            }
            else if (powerUpdate < dReflectMinPower)
            {
                powerUpdate = dReflectMinPower;
            }

            if (powerUpdate > 0)
            {
                dEGunPower = dEGunPowerUpdate = powerUpdate;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPowerUpdate);
            }
        }

        private void LowReflectRateControl()
        {
            if (dDepositTime <= iRateControlDelay)
            {
                return;
            }

            double powerUpdate = 0;
            double dev = Xtal.dCurrentRate - dRate;
            if (dev > dRate * 0.2)
            {
                powerUpdate = dEGunPowerUpdate - 0.4 * (Xtal.dCurrentRate - dRate) * dReflectCoefficient;
            }
            else if (dev > dRate * 0.1)
            {
                powerUpdate = dEGunPowerUpdate - 0.15 * (Xtal.dCurrentRate - dRate) * dReflectCoefficient;
            }
            else if (dev > 0)
            {
                powerUpdate = dEGunPowerUpdate - 0.05 * (Xtal.dCurrentRate - dRate) * dReflectCoefficient;
            }
            else if (dev < dRate * -0.2)
            {
                powerUpdate = dEGunPowerUpdate + 0.4 * (dRate - Xtal.dCurrentRate) * dReflectCoefficient;
            }
            else if (dev < dRate * -0.1)
            {
                powerUpdate = dEGunPowerUpdate + 0.15 * (dRate - Xtal.dCurrentRate) * dReflectCoefficient;
            }
            else if (dev < 0)
            {
                powerUpdate = dEGunPowerUpdate + 0.05 * (dRate - Xtal.dCurrentRate) * dReflectCoefficient;
            }



            if (powerUpdate > dReflectMaxPower)
            {
                powerUpdate = dReflectMaxPower;
            }
            else if (powerUpdate < dReflectMinPower)
            {
                powerUpdate = dReflectMinPower;
            }

            if (powerUpdate > 0)
            {
                dEGunPower = dEGunPowerUpdate = powerUpdate;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPowerUpdate);
            }
        }

        private void VacuumControl()
        {
            if (iVacuumControlCounter == 0)
            {
                iVacuumControlCounter++;
            }
            else
            {
                double o2Update = dO2Update; // 20240403 Chiao revised
                double vacuumBase = PLC.dChamberVacuum * Math.Pow(10, 5);
                if (vacuumBase > dVacuumSet)
                {
                    o2Update = dO2Update - 5 * (vacuumBase - dVacuumSet) * dO2Coefficient;
                }
                else if (vacuumBase < dVacuumSet)
                {
                    o2Update = dO2Update + 5 * (dVacuumSet - vacuumBase) * dO2Coefficient;
                }

                if (o2Update > dO2MaxFlow)
                {
                    o2Update = dO2MaxFlow;
                }
                else if (o2Update < 0)
                {
                    o2Update = 0;
                }

                if (o2Update >= 0)
                {
                    dO2Update = o2Update;
                    PLC.SetChamberGasFlow(dO2Update);
                    iGasAdjustCounter++;
                    //20240403 Chiao added
                    if (vacuumBase >= dVacuumSet * Math.Pow(10, 5) * 0.99) //20240805 revised by chiao
                    {
                        IsVacuumControlEnabled = false;
                        iGasAdjustCounter = 0;
                    }
                    //
                }

                //20240408 added by chiao //20240805 removed by chiao: 定真空不檢查gas調整
                //if (iO2Method != 0 && iGasAdjustCounter> 50)
                //{
                //    Alarm(ProcessErrorCode.PLC, "Chamber gas tuning time too long.");
                //    PLC.SetPlcAlarm(1);
                //    return;
                //}
                //

                iVacuumControlCounter = 0;
            }
        }

        private void DoPostDepositProcess()
        {
            //if (iActionIndex >= PostDepositActions.Length)
            //{
            //    iActionIndex = 0;
            //    ChangeProcessState(ProcessState.Idle);
            //    return;
            //}

            if (iActionIndex >= PostDepositActionList.Length)
            {
                if (iCurrentLayer == iTotalLayer && IsAutoVent && !IsProcessStopped)
                {
                    PLC.PLCVent();
                    Thread.Sleep(2000);
                    IsAutoVent = false;
                    return;
                }

                Xtal.StopXtal();
                Xtal.CloseXtal();
                //IonSrc.StopIonSrc();
                //IonSrc.CloseIonSrc();
                PLC.StopPLC();
                PLC.ClosePLC();
                iActionIndex = 0;
                ChangeProcessState(ProcessState.Idle);
                //Thread t = new Thread(StopCheckTimer);
                //t.Start();
                //t.Join();
                TimerManager.RemoveTimer(CheckTimerID);
                //ProcessTimer.Enabled = false;
                TimerManager.RemoveTimer(ProcessTimerID);
                //FinishDialog dialog = new FinishDialog(dTotalDepositTime);
                //dialog.ShowDialog();
                return;
            }

            PostDepositActionList[iActionIndex]();

            //switch (PostDepositActions[iActionIndex])
            //{
            //    case ProcessAction.CloseShutter:
            //        ChangeProcessAction(ProcessAction.CloseShutter);
            //        CloseShutter();
            //        break;
            //    case ProcessAction.EGunZeroPower:
            //        ChangeProcessAction(ProcessAction.EGunZeroPower);
            //        EGunZeroPower();
            //        break;
            //    case ProcessAction.O2ZeroFlow:
            //        ChangeProcessAction(ProcessAction.O2ZeroFlow);
            //        O2ZeroFlow();
            //        break;
            //    case ProcessAction.FinishLayer:
            //        ChangeProcessAction(ProcessAction.FinishLayer);
            //        FinishLayer();
            //        break;
            //    case ProcessAction.FinishAllLayer:
            //        ChangeProcessAction(ProcessAction.FinishAllLayer);
            //        FinishAllLayer();
            //        break;
            //    case ProcessAction.CloseO2Valve:
            //        ChangeProcessAction(ProcessAction.CloseO2Valve);
            //        CloseO2Valve();
            //        break;
            //    case ProcessAction.CloseIonSrc:
            //        ChangeProcessAction(ProcessAction.CloseIonSrc);
            //        CloseIonSrc();
            //        break;
            //    case ProcessAction.CloseEGun:
            //        ChangeProcessAction(ProcessAction.CloseEGun);
            //        CloseEGun();
            //        break;
            //    case ProcessAction.Final:
            //        Xtal.StopXtal();
            //        Xtal.CloseXtal();
            //        //IonSrc.StopIonSrc();
            //        //IonSrc.CloseIonSrc();
            //        PLC.StopPLC();
            //        PLC.ClosePLC();
            //        iActionIndex = 0;
            //        ChangeProcessState(ProcessState.Idle);
            //        Thread t = new Thread(StopCheckTimer);
            //        t.Start();
            //        t.Join();
            //        ProcessTimer.Enabled = false;
            //        //Thread t = new Thread(StopProcessTimer);
            //        //t.Start();
            //        //t.Join();
            //        break;
            //}
        }

        private void CheckPumpTime()
        {
            ChangeProcessAction(ProcessAction.CheckPumpTime);

            if (IsPumpTimeSkipped || iCurrentLayer != iFirstLayer)
            {
                iActionIndex++;
            }
            else if (PLCCurrentState == PLCState.Ready)
            {
                if (PLC.iPumpTime >= iPumpTimeSet)
                {
                    iActionIndex++;
                }
            }
        }
        private void CheckVacuum()
        {
            ChangeProcessAction(ProcessAction.CheckVacuum);

            if (IsVacuumCheckSkipped)
            {
                iActionIndex++;
                return;
            }

            if (PLC.dChamberVacuum < Math.Pow(10, -8))
            {
                return;
            }

            if (iCurrentLayer == iFirstLayer)
            {
                if (dVacuumWait == 0)
                {
                    if (PLC.dChamberVacuum <= dStartVacuum * Math.Pow(10, -5))
                    {
                        iActionIndex++;

                    }
                }
                else
                {
                    if (PLC.dChamberVacuum <= dVacuumWait * Math.Pow(10, -5))
                    {
                        iActionIndex++;
                    }
                }
            }
            else
            {
                if (dVacuumWait == 0)
                {
                    iActionIndex++;
                }
                else if (PLC.dChamberVacuum <= dVacuumWait * Math.Pow(10, -5))
                {
                    iActionIndex++;
                }
            }
        }

        private void OpenO2Valve()
        {
            ChangeProcessAction(ProcessAction.OpenO2Valve);

            DataLogSW.WriteLine("====================");
            DataLogSW.WriteLine(App.Current.FindResource("log_layer_number").ToString() + iLastLayer);
            DataLogSW.WriteLine("====================");
            DataLogSW.WriteLine(App.Current.FindResource("log_current_vacuum").ToString() + PLC.dChamberVacuum.ToString("0.0E+0"));
            DataLogSW.WriteLine(App.Current.FindResource("log_pump_time").ToString() + PLC.iPumpTime);
            DataLogSW.WriteLine(App.Current.FindResource("log_method").ToString() + LayerMethod);
            DataLogSW.WriteLine(App.Current.FindResource("log_tooling").ToString() + dTooling);
            DataLogSW.WriteLine(App.Current.FindResource("log_thickness_tolerance").ToString() + dThicknessTolerance);
            DataLogSW.WriteLine(App.Current.FindResource("log_thickness_setpoint").ToString() + dFinalThickness.ToString("0.000"));
            DataLogSW.WriteLine(App.Current.FindResource("log_rate_setpoint").ToString() + dRate.ToString("0.0"));
            DataLogSW.WriteLine(App.Current.FindResource("log_power_setpoint").ToString() + dPW3.ToString("0.00"));
            DataLogSW.WriteLine(App.Current.FindResource("log_crucible_position").ToString() + iCruciblePosition);
            DataLogSW.WriteLine(App.Current.FindResource("log_chamber_temp").ToString() + PLC.dHeaterTemp);
            DataLogSW.WriteLine(App.Current.FindResource("log_rotate_speed").ToString() + dRotateSpeed);
            DataLogSW.WriteLine(App.Current.FindResource("log_xtal_life").ToString() + Xtal.dCurrentLife.ToString("0.0"));
            DataLogSW.WriteLine(App.Current.FindResource("log_polycold_temp").ToString() + PLC.dPolycoldTemp);
            string[] names = (string[])App.Current.FindResource("list_log_column");
            for (int i = 0; i < names.Length; i++)
            {
                DataLogSW.Write("--------");
            }
            DataLogSW.WriteLine();
            foreach (string s in names)
            {
                DataLogSW.Write(s + "\t");
            }
            DataLogSW.WriteLine();
            for (int i = 0; i < names.Length; i++)
            {
                DataLogSW.Write("--------");
            }
            DataLogSW.WriteLine();

            if (iCurrentLayer == iFirstLayer)
            {
                PLC.ChamberGasOn(1);
            }

            iActionIndex++;
        }

        private void EGunPowerOn()
        {
            ChangeProcessAction(ProcessAction.EGunPowerOn);

            if (iCurrentLayer == iFirstLayer && iEGunPowerOnStep <= 2)
            {
                //PLC.EGunPowerOn();
                //Thread.Sleep(8000);
                //PLC.EGunACCOn(iEGunShutterNo);
                //Thread.Sleep(3000);
                //PLC.EGunFILOn(iEGunShutterNo);
                if (iEGunPowerOnStep == 0)
                {
                    PLC.EGunPowerOn();
                    EGunStopwatch.Restart();
                    iEGunPowerOnStep++;
                }
                else if (iEGunPowerOnStep == 1)
                {
                    if (EGunStopwatch.ElapsedMilliseconds >= 8000)
                    {
                        PLC.EGunACCOn(iEGunShutterNo);
                        EGunStopwatch.Restart();
                        iEGunPowerOnStep++;
                    }
                }
                else if (iEGunPowerOnStep == 2)
                {
                    if (EGunStopwatch.ElapsedMilliseconds >= 3000)
                    {
                         PLC.EGunFILOn(iEGunShutterNo);
                        EGunStopwatch.Reset();
                        iEGunPowerOnStep++;
                    }
                }

                return;
            }

            //動作復歸
            PLC.BoatS1Off();
            PLC.BoatS2Off();
            PLC.BoatS3Off();
            PLC.BoatS4Off();

            if (iEGunShutterNo == PLC.BoatShutter && LayerMethod == "S1BOAT")
            {
                PLC.BoatS1On();
            }
            else if (iEGunShutterNo == PLC.BoatShutter && LayerMethod == "S2BOAT")
            {
                PLC.BoatS2On();
            }
            else if (iEGunShutterNo == PLC.BoatShutter && LayerMethod == "S3BOAT")
            {
                PLC.BoatS3On();
            }
            else if (iEGunShutterNo == PLC.BoatShutter && LayerMethod == "S4BOAT")
            {
                PLC.BoatS4On();
            }

            iActionIndex++;
        }

        private void ControlCrucible()
        {
            ChangeProcessAction(ProcessAction.ControlCrucible);

            //if (iEGunShutterNo == 0 || iEGunShutterNo == 1 || iEGunShutterNo == 2)
            //{
            //    PLC.SetCrucible2Position(iCruciblePosition);
            //}

            PLC.SetCruciblePosition(iEGunShutterNo, iCruciblePosition);

            iActionIndex++;
        }

        private void ControlMasker()
        {
            ChangeProcessAction(ProcessAction.ControlMasker);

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

            iActionIndex++;
        }

        private void O2PreSend()
        {
            ChangeProcessAction(ProcessAction.O2PreSend);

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

            iActionIndex++;
        }

        private void CheckEnvironment()
        {
            ChangeProcessAction(ProcessAction.CheckEnvironment);

#if SIM
            iActionIndex++;

                

#else
            if (!CheckEnvironmentStopwatch.IsRunning)
            {
                CheckEnvironmentStopwatch.Start();
            }
            //20250428 by Brian
            //if (!isRotateSpeedReached && PLC.dRotateSpeed >= dRotateSpeed - 1 && PLC.dRotateSpeed <= dRotateSpeed + 1)
            //{
            //    double ReachTime = CheckEnvironmentStopwatch.ElapsedMilliseconds / 1000.0;
            //    System.Windows.MessageBox.Show($"到達設定轉速{dRotateSpeed}，用時{ReachTime}秒");
            //    isRotateSpeedReached = true;
            //     實際測試大約3.58秒
            //}
            if (CheckEnvironmentStopwatch.ElapsedMilliseconds < 4000) // 4秒內未到達設定轉速
            {           
                return; // 未到達設定轉速，直接返回
            }
            
            if (iCurrentLayer > iFirstLayer && (PLC.dRotateSpeed < dRotateSpeed - 1 || PLC.dRotateSpeed > dRotateSpeed + 1))
            {
                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_rotate_speed_abnormal").ToString());
                PLC.SetPlcAlarm(1);
            }
            else
            if (PLC.dPolycoldTemp > dPolycoldTemp)
            {
                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_polycold_temp_abnormal").ToString());
                //PLC.SetPlcAlarm(1);

            }
            //else if (iCurrentLayer == iFirstLayer && PLC.dHeaterTemp > dHeaterTempMax)
            //{
            //    Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_temp_abnormal").ToString());
            //}
            else if (PLC.dHeaterTemp < dHeaterTemp - 2)
            {
                Alarm(ProcessErrorCode.PLC, App.Current.FindResource("error_chamber_temp_abnormal").ToString());
                //PLC.SetPlcAlarm(1);
            }
            else
            {
                iActionIndex++;
            }
            //20250428 by Biran
            if (iActionIndex != (int)ProcessAction.CheckEnvironment)
            {
                CheckEnvironmentStopwatch.Reset();
                //isRotateSpeedReached = false;
            }
#endif
        }

        private void ControlGas()
        {
            ChangeProcessAction(ProcessAction.ControlGas);
            double dBase = PLC.dChamberVacuum * Math.Pow(10, 5);

            if (iO2Method == 0 || iO2Method == 2 || iO2Method == 4)
            {
                iActionIndex++;
                return;
            }
            else if (iO2Method == 1 || iO2Method == 3)
            {
                IsVacuumControlEnabled = true;
            }

            if (IsVacuumControlSkipped)
            {
                iActionIndex++;

                return;
            }

            //if (PLC.dChamberVacuum >= dVacuumSet) 
            if (dBase >= dVacuumSet * 0.99)
            
            {
                iActionIndex++;
            }

        }

        private int CheckCrucibleCounter = 0;
        private void CheckCrucible()
        {
            ChangeProcessAction(ProcessAction.CheckCrucible);

            int crucible = 0;
            if (iEGunShutterNo == PLC.EGun1Shutter)
            {
                crucible = PLC.iCrucible1Position;
            }
            else if (iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
            {
                crucible = PLC.iCrucible2Position;
            }
            else
            {
                iActionIndex++;
                return;
            }

            if (!ActionStopwatch.IsRunning)
            {
                ActionStopwatch.Restart();
            }
            else if (ActionStopwatch.ElapsedMilliseconds > 60000)
            {
                ActionStopwatch.Reset();
                Alarm(ProcessErrorCode.PLC, App.Current.TryFindResource("error_crucible_position").ToString());
                PLC.SetPlcAlarm(1);
                return;
            }

            if (crucible == iCruciblePosition)
            {
                if (CheckCrucibleCounter < 0)
                {
                    CheckCrucibleCounter = 0;
                }
                else
                {
                    CheckCrucibleCounter++;
                }
            }
            else
            {
                if (CheckCrucibleCounter > 0)
                {
                    CheckCrucibleCounter = 0;
                }
                else
                {
                    CheckCrucibleCounter--;
                }
            }

            if (CheckCrucibleCounter <= -20)
            {
                PLC.SetCruciblePosition(iEGunShutterNo, iCruciblePosition);
                CheckCrucibleCounter = 0;
            }
            else if (CheckCrucibleCounter >= 10)
            {
                CheckCrucibleCounter = 0;
                ActionStopwatch.Reset();
                iActionIndex++;
            }
        }
        // 20170930
        private void ControlEGun()
        {
            ChangeProcessAction(ProcessAction.ControlEGun);

            if (!TimerManager.TimerExists(EGunTimerID))
            {
                if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" )
                {
                    PLC.ShutterClose(PLC.BoatShutter);
                }
                else if (LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    PLC.ShutterOpen(PLC.BoatShutter);  // 對於S3BOAT、S4BOAT來說ShutterOpen 是關閉遮版 20250613 by Brian
                }

                if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK")
                {
                    if (iEGunShutterNo == PLC.EGun1Shutter)
                    {
                        PLC.ShutterClose(PLC.EGun1Shutter);
                    }
                    else if (iEGunShutterNo == PLC.EGun2Shutter)
                    {
                        PLC.ShutterClose(PLC.EGun2Shutter);
                    }
                }

                if (dRemainThickness == 0)
                {
                    Xtal.ZeroThickness();
                }
            }

            //if (EGunTimer == null)
            //{
            //    EGunStopwatch.Reset();
            //    dEGunTimeElapsed = 0;
            //    EGunTimer = new System.Timers.Timer();
            //    EGunTimer.Interval = EGUN_TIMER_INTERVAL;
            //    EGunTimer.Elapsed += EGunTimerHandler;
            //    EGunTimer.Start();
            //    DataLogSW.WriteLine("SOAK_START");
            //}
            if (!TimerManager.TimerExists(EGunTimerID))
            {
                EGunStopwatch.Reset();
                dEGunTimeElapsed = 0;
                EGunTimerID = TimerManager.AddTimer("EGunTimer", EGUN_TIMER_INTERVAL, EGunTimerTask);
                TimerManager.StartTimer(EGunTimerID);
                DataLogSW.WriteLine("SOAK_START");
            }
            //else if (!EGunTimer.Enabled)
            //{
            //    EGunTimer = null;
            //    EGunStopwatch.Reset();
            //    DataLogSW.WriteLine("SOAK_END");
            //    iActionIndex++;
            //}
            else if (TimerManager.GetTimerState(EGunTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.RemoveTimer(EGunTimerID);
                EGunStopwatch.Reset();
                DataLogSW.WriteLine("SOAK_END");
                
                // 添加膜厚歸零 by Brian 20250422
                if (dRemainThickness == 0)
                {
                    Xtal.ZeroThickness();
                }
                
                iActionIndex++;
            }

            if (IsEGunSkipped)
            {
                TimerManager.StopTimer(EGunTimerID);
                EGunStopwatch.Reset();
                dEGunPowerUpdate = dEGunPower;
                IsEGunSkipped = false;

                if (iIonSrcNo != 0)
                {
                    PLC.ShutterOpen(PLC.IonSrcShutter);
                    iIonSrcAdvance = 0;
                }
            }

            if (dEGunTimeElapsed >= iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3)
            {
                TimerManager.StopTimer(EGunTimerID);
                dEGunPowerUpdate = dEGunPower;
            }
        }

        //private void EGunTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
        //{
        //    if (Interlocked.CompareExchange(ref iEGunSyncPoint, 1, 0) != 0)
        //    {
        //        return;
        //    }

        //    if (IsEGunSkipped)
        //    {
        //        EGunTimer.Enabled = false;
        //        EGunStopwatch.Reset();
        //        iEGunSyncPoint = 0;
        //        dEGunPowerUpdate = dEGunPower;
        //        IsEGunSkipped = false;

        //        if (iIonSrcNo != 0)
        //        {
        //            PLC.ShutterOpen(PLC.IonSrcShutter);
        //            iIonSrcShutterDelay = 0;
        //        }

        //        return;
        //    }

        //    if (!EGunStopwatch.IsRunning)
        //    {
        //        EGunStopwatch.Restart();
        //    }
        //    dEGunTimeElapsed = Math.Round(EGunStopwatch.ElapsedMilliseconds / 1000.0);
        //    if (dEGunTimeElapsed < iTR1)
        //    {
        //        dPowerSet = dPW1;
        //        if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
        //        {
        //            PLC.SetGun2Sweep(iSC1);
        //            iSweep = iSC1;
        //        }
        //        dEGunPower = dPW1 * dEGunTimeElapsed / iTR1;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else if (dEGunTimeElapsed < iTR1 + iTS1)
        //    {
        //        dEGunPower = dPW1;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2)
        //    {
        //        dPowerSet = dPW2;
        //        if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
        //        {
        //            PLC.SetGun2Sweep(iSC2);
        //            iSweep = iSC2;
        //        }
        //        dEGunPower = dPW1 + (dPW2 - dPW1) * (dEGunTimeElapsed - iTR1 - iTS1) / iTR2;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2)
        //    {
        //        dEGunPower = dPW2;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3)
        //    {
        //        dPowerSet = dPW3;
        //        if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
        //        {
        //            PLC.SetGun2Sweep(iSC3);
        //            iSweep = iSC3;
        //        }
        //        dEGunPower = dPW2 + (dPW3 - dPW2) * (dEGunTimeElapsed - iTR1 - iTS1 - iTR2 - iTS2) / iTR3;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3)
        //    {
        //        if (iIonSrcNo != 0 && Math.Abs(iIonSrcShutterDelay) > 0
        //            && dEGunTimeElapsed >= iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3 - Math.Abs(iIonSrcShutterDelay))
        //        {
        //            PLC.ShutterOpen(PLC.IonSrcShutter);
        //            iIonSrcShutterDelay = 0;
        //        }
        //        dEGunPower = dPW3;
        //        PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
        //    }
        //    else
        //    {
        //        EGunTimer.Enabled = false;
        //        dEGunPowerUpdate = dEGunPower;
        //    }
        //    WriteDataLog(dEGunTimeElapsed);

        //    iEGunSyncPoint = 0;
        //}

        private void EGunTimerTask()
        {
            if (IsEGunSkipped)
            {
                //EGunTimer.Enabled = false;
                //EGunStopwatch.Reset();
                //iEGunSyncPoint = 0;
                //dEGunPowerUpdate = dEGunPower;
                //IsEGunSkipped = false;

                //if (iIonSrcNo != 0)
                //{
                //    PLC.ShutterOpen(PLC.IonSrcShutter);
                //    iIonSrcShutterDelay = 0;
                //}

                return;
            }

            if (!EGunStopwatch.IsRunning)
            {
                EGunStopwatch.Restart();
            }
            dEGunTimeElapsed = Math.Round(EGunStopwatch.ElapsedMilliseconds / 1000.0);
            if (dEGunTimeElapsed < iTR1)
            {
				TimerManager.RemoveTimer(SweepTimerID);

				dPowerSet = dPW1;
                if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    PLC.SetGun2Sweep(iSW1);
                    iSweep = iSW1;

					SetSweepParameters(iSweep);
					SetSweepTimer("Melting_State1");
				}
                dEGunPower = dPW1 * dEGunTimeElapsed / iTR1;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else if (dEGunTimeElapsed < iTR1 + iTS1)
            {
                dEGunPower = dPW1;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2)
            {
				TimerManager.RemoveTimer(SweepTimerID);

				dPowerSet = dPW2;
                if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    PLC.SetGun2Sweep(iSW2);
                    iSweep = iSW2;

					SetSweepParameters(iSweep);
					SetSweepTimer("Melting_State2");
				}
                dEGunPower = dPW1 + (dPW2 - dPW1) * (dEGunTimeElapsed - iTR1 - iTS1) / iTR2;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2)
            {
                dEGunPower = dPW2;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3)
            {
				TimerManager.RemoveTimer(SweepTimerID);

				dPowerSet = dPW3;
                if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "SOAK" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    PLC.SetGun2Sweep(iSW3);
                    iSweep = iSW3;

					SetSweepParameters(iSweep);
					SetSweepTimer("Melting_State3");
				}
                dEGunPower = dPW2 + (dPW3 - dPW2) * (dEGunTimeElapsed - iTR1 - iTS1 - iTR2 - iTS2) / iTR3;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else if (dEGunTimeElapsed < iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3)
            {
                if (iIonSrcNo != 0 && Math.Abs(iIonSrcAdvance) > 0
                    && dEGunTimeElapsed >= iTR1 + iTS1 + iTR2 + iTS2 + iTR3 + iTS3 - Math.Abs(iIonSrcAdvance))
                {
                    PLC.ShutterOpen(PLC.IonSrcShutter);
                    iIonSrcAdvance = 0;
                }
                dEGunPower = dPW3;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
            else
            {
                //EGunTimer.Enabled = false;
                //dEGunPowerUpdate = dEGunPower;
            }
            WriteDataLog(dEGunTimeElapsed);
        }

        private void WriteDataLog(double time)
        {
            if (iLogCounter == 0)
            {
                DataLogSW.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}",
                    ((int)time).ToString(),
                    Xtal.dCurrentThickness.ToString("0.000"),
                    Xtal.dCurrentRate.ToString("0.0"),
                    PLC.dChamberVacuum.ToString("0.0E+0"),
                    PLC.dGasFlow.ToString("0.0"),
                    ((PLC.dEGun2EmiCurrent) / 100).ToString("0.00"),
                    PLC.dHeaterTemp.ToString("0.0"),
                    IonSrc.dGas1Flow.ToString("0.0"),
                    IonSrc.dGas2Flow.ToString("0.0"),
                    IonSrc.dAnodeVoltage.ToString("0.0"),
                    IonSrc.dAnodeCurrent.ToString("0.0"),
                    IonSrc.dCathodeCurrent.ToString("0.0"),
                    //IonSrc.dEmissionCurrent.ToString("0.0"),
                    IonSrc.dNeutralizerCurrent.ToString("0.0"),
                    Xtal.dCurrentLife.ToString("0.0")
#if BIAS
                    ,PLC.dBiasVoltage.ToString("0.0"),
                    PLC.dBiasCurrent.ToString("0.0"),
                    PLC.dBiasPower.ToString("0.0")
#endif
                    );

                DataLogSW.Flush();
                iLogCounter = 1;
            }
            else
            {
                iLogCounter = 0;
            }
        }

        private void ControlXtal()
        {
            ChangeProcessAction(ProcessAction.ControlXtal);

            if (Xtal.CrystalFail)
            {
                //ErrorHandler(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
                //CheckTimer.Enabled = false;
                Alarm(ProcessErrorCode.Xtal, App.Current.FindResource("error_crystal_fail").ToString());
                PLC.SetPlcAlarm(1);
                return;
            }

            if (Xtal.dCurrentLife >= iXtalLife || IsXtalLifeSkipped)
            {
                Xtal.StopXtal();

                double[] parameters = new double[5];
                parameters[0] = dRate;
                parameters[1] = dDensity;
                parameters[2] = dZFactor;
                parameters[3] = dTooling * 100;
                if (dRemainThickness != 0)
                {
                    if (dRemainThickness == -1)
                    {
                        dRemainThickness = dFinalThickness - Xtal.dCurrentThickness;
                    }
                    else
                    {
                        dFinalThickness = dRemainThickness;
                        dRemainThickness = 0;
                    }
                    //dFinalThickness = Xtal.dCurrentThickness + dRemainThickness;
                }
                parameters[4] = dFinalThickness - dThicknessTolerance;
                Xtal.SetupXtal(1, parameters);

                //if (dRemainThickness == 0)
                //{
                //    do
                //    {
                //        Xtal.ZeroThickness();
                //        Thread.Sleep(500);
                //    }
                //    while (Xtal.dCurrentThickness > 0.01);
                //}

                iActionIndex++;
            }
        }

        private void XtalZeroThickness()
        {
            //if (dRemainThickness == 0)
            //{
            //    Xtal.ZeroThickness();

            //    if (Math.Abs(Xtal.dCurrentThickness) <= 0.01)
            //    {
            //        iActionIndex++;
            //    }
            //}
            //else
            //{
            //    iActionIndex++;
            //}

            // 20180108 檢查膜厚負值
            //if (Xtal.dCurrentThickness < -0.05)
            //{
            //    Alarm(ProcessErrorCode.Xtal, App.Current.TryFindResource("error_deposit_thick_abnormal").ToString());
            //    return;
            //}

            // 20180108 增加歸零次數上限
            if (dRemainThickness == 0)
            {
                if (iXtalZeroCounter > 0 && Math.Abs(Xtal.dCurrentThickness) <= 0.02)
                {
                    iXtalZeroCounter = 0;
                    iActionIndex++;
                    return;
                }

                if (iXtalZeroCounter < 5)
                {
                    Xtal.ZeroThickness();
                    iXtalZeroCounter++;
                }
                else
                {
                    Alarm(ProcessErrorCode.Xtal, App.Current.TryFindResource("error_deposit_thick_zero").ToString());
                    PLC.SetPlcAlarm(1);
                    return;
                }
            }
            else
            {
                iActionIndex++;
            }
        }

        private void ControlIonSrc()
        {
            ChangeProcessAction(ProcessAction.ControlIonSrc);

            //if (PLC.PLCStatus[15])
            //{
            //    PLC.Shutter3Off();
            //}

            if (iIonSrcNo == 0)
            {
                IonSrc.SetOutput(0);
                PLC.SetIonSrcFilLifeOff();
                iActionIndex++;
                return;
            }
            else if (IonSrcCurrentState == IonSrcState.Ready)
            {
                //if (IonSrcTimer == null)
                //{
                //    if (IsDepositRestarted && iCurrentLayer == iFirstLayer)
                //    {
                //        iAdjustTime += 10;
                //    }

                //    IonSrcTimer = new System.Timers.Timer();
                //    IonSrcTimer.Interval = IONSRC_TIMER_INTERVAL;
                //    IonSrcTimer.Elapsed += IonSrcTimerHandler;
                //    iIonSrcSyncPoint = 0;
                //    iIonSrcStep = 0;
                //    IonSrcTimer.Start();
                //    return;
                //}
                if (!TimerManager.TimerExists(IonSrcTimerID))
                {
                    if (IsDepositRestarted && iCurrentLayer == iFirstLayer)
                    {
                        iAdjustTime += 10;
                    }
                    iIonSrcStep = 0;
                    IonSrcTimerID = TimerManager.AddTimer("IonSrcTimer", IONSRC_TIMER_INTERVAL, IonSrcTimerTask);
                    TimerManager.StartTimer(IonSrcTimerID);
                    return;
                }
            }

            //if (!IonSrcTimer.Enabled)
            //{
            //    IonSrcTimer = null;
            //    iIonSrcSyncPoint = -1;
            //    iActionIndex++;
            //}
            if (IsIonSrcSkipped)
            {
                IonSrcStopwatch.Reset();
                TimerManager.StopTimer(IonSrcTimerID);
                IsIonSrcSkipped = false;
            }
            if (iIonSrcStep == -1)
            {
                IonSrcStopwatch.Reset();
                TimerManager.StopTimer(IonSrcTimerID);
                iIonSrcStep = 0;
            }
            if (TimerManager.GetTimerState(IonSrcTimerID) == TimerManager.STATE_CREATED)
            {
                TimerManager.RemoveTimer(IonSrcTimerID);
                iActionIndex++;
            }
        }
        private void ControlBias()
        {
            ChangeProcessAction(ProcessAction.ControlBias);

            if (iIonSrcNo == 0 || dBiasVoltage == 0)
            {
                iActionIndex++;
                return;
            }
            else if (dBiasVoltage != 0)
            {
                PLC.BiasOn();

                iActionIndex++;
            }
        }
		//private void IonSrcTimerHandler(object sender, System.Timers.ElapsedEventArgs e)
		//{
		//    if (Interlocked.CompareExchange(ref iIonSrcSyncPoint, 1, 0) != 0)
		//    {
		//        return;
		//    }

		//    if (IsIonSrcSkipped)
		//    {
		//        IonSrcTimer.Enabled = false;
		//        IonSrcStopwatch.Reset();
		//        iIonSrcSyncPoint = 0;
		//        IsIonSrcSkipped = false;

		//        return;
		//    }

		//    switch (iIonSrcStep)
		//    {
		//        case 0:
		//            PLC.IonSrcGasOn();
		//            iIonSrcStep++;
		//            break;
		//        case 1:
		//            IonSrc.SetGas1Flow(dArFlow.ToString());
		//            IonSrc.SetGas2Flow(dO2Flow.ToString());
		//            iIonSrcStep++;
		//            break;
		//        case 2:
		//            IonSrc.SetDischargeCurrent(dDischargeCurrent.ToString());
		//            IonSrc.SetDischargeVoltage(dDischargeVoltage.ToString());
		//            iIonSrcStep++;
		//            break;
		//        case 3:
		//            IonSrc.SetEmissionCurrent(dEmiCurrent.ToString());
		//            iIonSrcStep++;
		//            break;
		//        case 4:
		//            IonSrc.SetOutput("1");
		//            PLC.SetIonSrcFilLifeOn();
		//            IonSrcStopwatch.Reset();
		//            dIonSrcTimeElapsed = 0;
		//            iIonSrcStep++;
		//            break;
		//        case 5:
		//            if (!IonSrcStopwatch.IsRunning)
		//            {
		//                IonSrcStopwatch.Restart();
		//            }

		//            dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
		//            if (dIonSrcTimeElapsed >= iAdjustTime)
		//            {
		//                if (IonSrc.dDischargeVoltage >= dDischargeVoltage - 10 && IonSrc.dDischargeVoltage <= dDischargeVoltage + 10
		//                    && IonSrc.dDischargeCurrent >= dDischargeCurrent * 0.98 && IonSrc.dDischargeCurrent <= dDischargeCurrent * 1.02)
		//                {
		//                    IonSrcStopwatch.Reset();
		//                    if (LayerMethod == "CLEAN")
		//                    {
		//                        DataLogSW.WriteLine("CLEAN_START");
		//                        PLC.Shutter3On();
		//                        iIonSrcStep++;
		//                    }
		//                    else
		//                    {
		//                        iIonSrcStep++;
		//                    }
		//                }
		//                else
		//                {
		//                    dIonSrcTimeElapsed = 0;
		//                    IonSrcStopwatch.Reset();
		//                    iIonSrcAdjustCounter++;
		//                    if (iIonSrcAdjustCounter >= 3)
		//                    {
		//                        IonSrcTimer.Enabled = false;
		//                        IonSrcStopwatch.Stop();
		//                        iIonSrcStep = 0;
		//                        Alarm(ProcessErrorCode.IonSrc, App.Current.TryFindResource("error_ionsrc_adjust_time").ToString());
		//                    }
		//                }
		//            }
		//            break;
		//        case 6:
		//            dIonSrcTimeElapsed = 0;
		//            if (LayerMethod == "CLEAN")
		//            {
		//                iIonSrcStep++;
		//            }
		//            else
		//            {
		//                iIonSrcStep += 3;
		//            }
		//            break;
		//        case 7:
		//            if (!IonSrcStopwatch.IsRunning)
		//            {
		//                IonSrcStopwatch.Restart();
		//            }

		//            dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
		//            WriteDataLog(dIonSrcTimeElapsed);
		//            if (dIonSrcTimeElapsed >= dFinalThickness)
		//            {
		//                IonSrcStopwatch.Reset();
		//                PLC.Shutter3Off();
		//                DataLogSW.WriteLine("CLEAN_END");
		//                iIonSrcStep++;
		//            }
		//            break;
		//        case 8:
		//            //IonSrc.SetOutput("0");
		//            //PLC.SetIonSrcFilLifeOff();
		//            iIonSrcStep++;
		//            break;
		//        case 9:
		//            if (!IonSrcStopwatch.IsRunning)
		//            {
		//                IonSrcStopwatch.Restart();
		//            }

		//            dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
		//            if (dIonSrcTimeElapsed >= iIonSrcDelay)
		//            {
		//                if (LayerMethod == "CLEAN")
		//                {
		//                    IonSrc.SetOutput("0");
		//                    PLC.SetIonSrcFilLifeOff();
		//                }

		//                PLC.Shutter3Off();
		//                IonSrcTimer.Enabled = false;
		//                IonSrcStopwatch.Stop();
		//                iIonSrcStep = 0;
		//            }
		//            break;
		//    }

		//    iIonSrcSyncPoint = 0;
		//}
           private float GetNewAngle(int n, int point)
        {
            return ((2 * (float)Math.PI) / n) * point;
        }

        private float GetNewXP(float xp, float r, float angle)
        {
            return xp + r * (float)Math.Cos(angle);
        }

        private float GetNewYP(float yp, float r, float angle)
        {
            return yp + r * (float)Math.Sin(angle);
        }
		private void SweepTimerTask()
		{
			iCurrentPoint++;
			if (iCurrentPoint > iN)
			{
				iCurrentPoint = 0;
			}

			if (iEGunShutterNo == 1)
			{
				float angle = GetNewAngle(iN, iCurrentPoint);
				float newXP = GetNewXP(fXP, fR, angle);
				float newYP = GetNewYP(fYP, fR, angle);
				Debug.WriteLine("GUN1: " + newXP.ToString() + "/" + newYP.ToString());

				PLC.SetGun1XP(newXP);
				PLC.SetGun1YP(newYP);
				PLC.SetGun1XS(fXS);
				PLC.SetGun1YS(fYS);
			}
			else if (iEGunShutterNo == 2)
			{
				float angle = GetNewAngle(iN, iCurrentPoint);
				float newXP = GetNewXP(fXP, fR, angle);
				float newYP = GetNewYP(fYP, fR, angle);
				Debug.WriteLine("GUN2: " + newXP.ToString() + "/" + newYP.ToString());

				PLC.SetGun2XP(newXP);
				PLC.SetGun2YP(newYP);
				PLC.SetGun2XS(fXS);
				PLC.SetGun2YS(fYS);
			}

		}

		private void SetSweepTimer(string meltingState)
		{
			// 確保每次切換到新狀態時才更新一次參數
			if (currentMeltingState != meltingState)
			{
				currentMeltingState = meltingState;
				SetEGunSweep(); // ← 一定只在狀態切換時執行
			}

			if (!TimerManager.TimerExists(SweepTimerID))
			{
				if (meltingState == "Melting_State1")
				{
					SweepTimerID = TimerManager.AddTimer("Melting_State1", timerInterval, SweepTimerTask);
					TimerManager.StartTimer(SweepTimerID);

				}
				else if (meltingState == "Melting_State2")
				{
					SweepTimerID = TimerManager.AddTimer("Melting_State2", timerInterval, SweepTimerTask);
					TimerManager.StartTimer(SweepTimerID);
				}
				else if (meltingState == "Melting_State3")
				{
					SweepTimerID = TimerManager.AddTimer("Melting_State3", timerInterval, SweepTimerTask);
					TimerManager.StartTimer(SweepTimerID);
				}
			}
		}
		private void SetEGunSweep()
		{
			VCUtils.Log($"SetEGunSweep: 開始設定掃描參數 - iEGunShutterNo={iEGunShutterNo}", DeviceType.AutoCoater); // 20250916 added by Brian
			VCUtils.Log($"SetEGunSweep: 掃描參數 - fXP={fXP}, fYP={fYP}, fXS={fXS}, fYS={fYS}, fR={fR}, fT={fT}, iN={iN}", DeviceType.AutoCoater); // 20250916 added by Brian

			if (TimerManager.TimerExists(SweepTimerID))
			{
				VCUtils.Log("SetEGunSweep: SweepTimer已存在，跳過設定", DeviceType.AutoCoater); // 20250916 added by Brian
				return;
			}

			if (iN <= 1)
			{
				iN = 1;
			}
			if (fT <= 1)
			{
				fT = 1;
			}
			timerInterval = (int)((fT / iN) * 1000);
			VCUtils.Log($"SetEGunSweep: 計算timerInterval={timerInterval}ms", DeviceType.AutoCoater); // 20250916 added by Brian

			if (iEGunShutterNo == 1)
			{
				VCUtils.Log($"SetEGunSweep: 設定Gun1參數 - XP={fXP}, YP={fYP}, XS={fXS}, YS={fYS}", DeviceType.AutoCoater); // 20250916 added by Brian
				PLC.SetGun1XP(fXP);
				PLC.SetGun1YP(fYP);
				PLC.SetGun1XS(fXS);
				PLC.SetGun1YS(fYS);
			}
			else if (iEGunShutterNo == 2)
			{
				VCUtils.Log($"SetEGunSweep: 設定Gun2參數 - XP={fXP}, YP={fYP}, XS={fXS}, YS={fYS}", DeviceType.AutoCoater); // 20250916 added by Brian
				PLC.SetGun2XP(fXP);
				PLC.SetGun2YP(fYP);
				PLC.SetGun2XS(fXS);
				PLC.SetGun2YS(fYS);
			}
			else
			{
				VCUtils.Log($"SetEGunSweep: 警告 - 未知的iEGunShutterNo={iEGunShutterNo}", DeviceType.AutoCoater); // 20250916 added by Brian
			}
		}
		private void IonSrcTimerTask()
        {
            if (IsIonSrcSkipped)
            {
                //IonSrcStopwatch.Reset();
                //IonSrcTimer.Enabled = false;
                //iIonSrcSyncPoint = 0;
                //IsIonSrcSkipped = false;

                return;
            }

            switch (iIonSrcStep)
            {
                case 0:
                    PLC.IonSrcGasOn();
                    if (iMasterChannel == 1)
                    {
                        IonSrc.SetGas1Master();
                    }
                    else if (iMasterChannel == 2)
                    {
                        IonSrc.SetGas2Master();
                    }
                       // ← 新增：等待 Mas5terChannel 切换完成
                    Thread.Sleep(500);  // 等待 0.5 秒
                    iIonSrcStep++;
                    break;
                case 1:
                    if (iMasterChannel == 1)
                    {
                        IonSrc.SetGas1StartFlow(dArFlow);
                        if (VCUtils.IsValidInteger(dO2Flow.ToString(), 1, int.MaxValue))
                        {
                            IonSrc.SetGas2Proportion((int)dO2Flow);
                        }
                        else
                        {
                            IonSrc.SetGas2StartFlow(0);
                        }
                    }
                    else if (iMasterChannel == 2)
                    {
                        IonSrc.SetGas2StartFlow(dO2Flow);
                        if (VCUtils.IsValidInteger(dArFlow.ToString(), 1, int.MaxValue))
                        {
                            IonSrc.SetGas1Proportion((int)dArFlow);
                        }
                        else
                        {
                            IonSrc.SetGas1StartFlow(0);
                        }
                    }
                    iIonSrcStep++;
                    break;
                case 2:
                    IonSrc.SetAnodeCurrent(dAnodeCurrent);
                    IonSrc.SetAnodeVoltage((int)dAnodeVoltage);
#if BIAS
                    PLC.SetBiasVoltage(dBiasVoltage);
#endif
                    iIonSrcStep++;
                    break;
                case 3:
                    IonSrc.SetNeutralizerCurrent(dNeutralizerCurrent);
                    iIonSrcStep++;
                    break;
                case 4:
                    IonSrc.SetOutput(1);
                    PLC.SetIonSrcFilLifeOn();
                    IonSrcStopwatch.Reset();
                    dIonSrcTimeElapsed = 0;
                    iIonSrcStep++;
                    break;
                case 5:
                    if (!IonSrcStopwatch.IsRunning)
                    {
                        IonSrcStopwatch.Restart();
                    }
                    dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
                    if (dIonSrcTimeElapsed >= iAdjustTime)
                    {
                        if (IonSrc.dAnodeVoltage >= dAnodeVoltage * 0.9 && IonSrc.dAnodeVoltage <= dAnodeVoltage * 1.1
                            && IonSrc.dAnodeCurrent >= dAnodeCurrent * 0.9 && IonSrc.dAnodeCurrent <= dAnodeCurrent * 1.1)
                        {
                            IonSrcStopwatch.Reset();
                            if (LayerMethod == "CLEAN")
                            {
                                DataLogSW.WriteLine("CLEAN_START");
                                if(iOpenIonSrcShutter==1)   //20251106 增加判斷是否開IonSrc遮板 by Brian
                                {
                                PLC.ShutterOpen(PLC.IonSrcShutter);
                                }
                                iIonSrcStep++;
                            }
                            else
                            {
                                iIonSrcStep++;
                            }
                        }
                        else
                        {
                            if (iIonSrcAdjustCounter < 3)
                                iAdjustTime += 10;  //20241128 added by chiao
                            dIonSrcTimeElapsed = 0;
                            IonSrcStopwatch.Reset();
                            iIonSrcAdjustCounter++;

                            if (iIonSrcAdjustCounter >= 3)
                            {
                                //IonSrcTimer.Enabled = false;
                                IonSrcStopwatch.Stop();
                                iIonSrcStep = -1;
                                Alarm(ProcessErrorCode.IonSrc, App.Current.TryFindResource("error_ionsrc_adjust_time").ToString());
                                PLC.SetPlcAlarm(1);
                            }
                        }
                    }
                    break;
                case 6:
                    dIonSrcTimeElapsed = 0;
                    if (LayerMethod == "CLEAN")
                    {
                        iIonSrcStep++;
                    }
                    else
                    {
                        iIonSrcStep += 3;
                    }
                    break;
                case 7:
                    if (!IonSrcStopwatch.IsRunning)
                    {
                        IonSrcStopwatch.Restart();
                    }

                    dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
                    WriteDataLog(dIonSrcTimeElapsed);
                    if (dIonSrcTimeElapsed >= dFinalThickness)
                    {
                        IonSrcStopwatch.Reset();
                        if(iCloseIonSrcShutter==1)   //20251106 增加判斷是否關IonSrc遮板 by Brian
                        {
                            PLC.ShutterClose(PLC.IonSrcShutter);
                        }
#if BIAS                
                        PLC.SetBiasVoltage(0); //20241216 added by chiao
                        PLC.BiasOff(); //20241216 added by chiao
#endif
                        DataLogSW.WriteLine("CLEAN_END");
                        iIonSrcStep++;
                    }
                    break;
                case 8:
                    //IonSrc.SetOutput("0");
                    //PLC.SetIonSrcFilLifeOff();
                    iIonSrcStep++;
                    break;
                case 9:
                    if (!IonSrcStopwatch.IsRunning)
                    {
                        IonSrcStopwatch.Restart();
                    }

                    dIonSrcTimeElapsed = Math.Round(IonSrcStopwatch.ElapsedMilliseconds / 1000.0);
                    if (dIonSrcTimeElapsed >= iIonSrcAdvance)
                    {
                        //if (LayerMethod == "CLEAN")
                        //{
                        //    IonSrc.SetOutput(0);
                        //    PLC.SetIonSrcFilLifeOff();
                        //}
                        if(iCloseIonSrcShutter==1)   //20251106 增加判斷是否關IonSrc遮板 by Brian
                        {
                            PLC.ShutterClose(PLC.IonSrcShutter);
                        }
                        //IonSrcTimer.Enabled = false;
                        IonSrcStopwatch.Stop();
                        iIonSrcStep = -1;
                    }
                    break;
            }
        }

        private int ShutterCounter = 0;

        private void OpenShutter()
        {
            ChangeProcessAction(ProcessAction.OpenShutter);

            if (ShutterCounter == 0)
            {
                PowerErrorCounter = 0;
                //ActionStopwatch.Reset();

                //if (dRemainThickness == 0 && Xtal.dCurrentThickness > 0.01)
                //{
                //    Xtal.ZeroThickness();
                //    return;
                //}

                if (iEGunNo != 0)
                {
                    PLC.SetGun2Sweep(iSW3);
                    iSweep = iSW3;
                    dPowerSet = dPW3;
                }
                ShutterCounter++;
            }
            else if (ShutterCounter == 1)
            {
                if (iIonSrcNo == 0)
                {
                    ShutterCounter++;
                }
                else
                {
                    PLC.ShutterOpen(PLC.IonSrcShutter);
                    //ActionStopwatch.Restart();
                    ShutterCounter++;
                }

                iXtalZeroCounter = 0;
            }
            else if (ShutterCounter == 2)
            {
                //if (!ActionStopwatch.IsRunning || (ActionStopwatch.ElapsedMilliseconds / 1000.0) >= Math.Abs(iIonSrcShutterDelay))
                //{
                //    ActionStopwatch.Reset();

                //    if (iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
                //    {
                //        PLC.ShutterOpen(iEGunShutterNo);
                //    }
                //    else if (iEGunShutterNo == PLC.BoatShutter && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT"))
                //    {
                //        PLC.ShutterOpen(iEGunShutterNo);
                //    }

                //    ShutterCounter++;
                //}
                if (dRemainThickness == 0)
                {
                    Xtal.ZeroThickness();
                    if ((Xtal.dCurrentThickness < dPreDepositThicknessMin || Xtal.dCurrentThickness > dPreDepositThicknessMax))
                    {
                        if (iXtalZeroCounter < 5)
                        {
                            iXtalZeroCounter++;
                            return;
                        }
                        else
                        {
                            Alarm(ProcessErrorCode.Xtal, App.Current.TryFindResource("error_predeposit_thick_abnormal").ToString());
                            PLC.SetPlcAlarm(1);
                            return;
                        }
                    }
                    else
                    {
                        iXtalZeroCounter = 0;
                    }
                }
                else
                {
                    iXtalZeroCounter = 0;
                }

                if (iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
                {
                    PLC.ShutterOpen(iEGunShutterNo);
                }
                else if (iEGunShutterNo == PLC.BoatShutter && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT"))
                {
                    //PLC.ShutterOpen(iEGunShutterNo); 獨立遮板控制

                    if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT")
                    {
                        PLC.ShutterOpen(iEGunShutterNo);

                    }
                    else if (LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT") //共用1支遮板時才需要用到這個if...else判斷式
                    {
                        PLC.ShutterClose(iEGunShutterNo);
                    }

                }

                ShutterCounter++;
            }
            //else if (ShutterCounter == 1)
            //{
            //    if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
            //    {
            //        PLC.Shutter2On();
            //    }
            //    else if (iEGunShutterNo == 1 && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT"))
            //    {
            //        PLC.Shutter1On();
            //    }
            //    else if (iEGunShutterNo == 1 && (LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT"))
            //    {
            //        PLC.Shutter1Off();
            //    }
            //    ShutterCounter++;
            //}
            //else if (ShutterCounter == 2)
            //{
            //    if (iIonSrcNo != 0)
            //    {
            //        PLC.Shutter3On();
            //    }
            //    ShutterCounter++;
            //}

            else if (ShutterCounter == 3)
            {
                dDepositTime = 0.0;
                LayerDepositStopwatch.Restart();
                ShutterCounter = 0;

                DataLogSW.WriteLine("START");

                iActionIndex++;
            }
            //if (CheckTimer != null && CheckTimer.Enabled == false)
            //{
            //    CheckTimer.Start();
            //}
        }

        private void InDeposit()
        {
            ChangeProcessAction(ProcessAction.InDeposit);
        }

        private void CloseShutter()
        {
            ChangeProcessAction(ProcessAction.CloseShutter);

            if (ShutterCounter == 0)
            {
                ActionStopwatch.Reset();

                if (iEGunShutterNo == PLC.EGun1Shutter || iEGunShutterNo == PLC.EGun2Shutter || iEGunShutterNo == 0)
                {
                    PLC.ShutterClose(iEGunShutterNo);
                    PLC.SetEGunPower(iEGunShutterNo, 0);
                }
                else if (iEGunShutterNo == PLC.BoatShutter && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT" || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT"))
                {
                    //PLC.ShutterClose(PLC.BoatShutter);  //獨立遮板控制
                    if (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT")
                    {
                        PLC.ShutterClose(PLC.BoatShutter);

                    }
                    else if (LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT") //共用1支遮板時才需要用到這個if...else判斷式
                    {
                        PLC.ShutterOpen(PLC.BoatShutter);
                        
                    }
                    PLC.SetBoatPower(0);
                    if (LayerMethod == "S1BOAT")
                    {
                        PLC.BoatS1Off();
                    }
                    else if (LayerMethod == "S2BOAT")
                    {
                        PLC.BoatS2Off();
                    }
                    else if (LayerMethod == "S3BOAT")
                    {
                        PLC.BoatS3Off();
                    }
                    else if (LayerMethod == "S4BOAT")
                    {
                        PLC.BoatS4Off();
                    }
                }
                dEGunPower = dEGunPowerUpdate = 0;

                if (LayerMethod != "CLEAN" && iIonSrcNo != 0 && !IsProcessStopped && iIonSrcDelay != 0)
                {
                    DepositWindow.OpenIonSrcDelay = true;
                }

                ShutterCounter++;
            }
            else if (ShutterCounter == 1)
            {
                /*if (iIonSrcShutterNo == 1 && !IsProcessStopped)
                {
                    ShutterCounter++;
                }
                else*/
                if (LayerMethod != "CLEAN" && iIonSrcNo != 0 && !IsProcessStopped && iIonSrcDelay != 0)
                {
                    if (!ActionStopwatch.IsRunning)
                    {
                        ActionStopwatch.Restart();
                    }
                    else if ((ActionStopwatch.ElapsedMilliseconds / 1000.0) >= Math.Abs(iIonSrcDelay)
                        || IsIonSrcDelaySkipped)
                    {
                        ActionStopwatch.Reset();
                        PLC.ShutterClose(PLC.IonSrcShutter);
                        ShutterCounter++;
                    }
                }
                else
                {
                    PLC.ShutterClose(PLC.IonSrcShutter);
                    ShutterCounter++;
                }
            }
            else if (ShutterCounter == 2)
            {
                ShutterCounter = 0;
                dDepositTime = 0.0;
                LayerDepositStopwatch.Reset();

                if (LayerMethod == "XTL" || LayerMethod == "TIME" || LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT"
                    || LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT")
                {
                    DataLogSW.WriteLine("(Final Thickness／Set Thickness): " + Xtal.dCurrentThickness.ToString("0.000") + " / " + Xtal.dFinalThickness.ToString("0.000"));
                }
                DataLogSW.WriteLine("END");

                iActionIndex++;
            }

            //if (iIonSrcNo != 0)
            //{
            //    PLC.Shutter3Off();
            //}
            //if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
            //{
            //    PLC.Shutter2Off();
            //}
            //else if (iEGunShutterNo == 1 && (LayerMethod == "S1BOAT" || LayerMethod == "S2BOAT"))
            //{
            //    PLC.Shutter1Off();
            //}
            //else if (iEGunShutterNo == 1 && (LayerMethod == "S3BOAT" || LayerMethod == "S4BOAT"))
            //{
            //    PLC.Shutter1On();
            //}
            //dDepositTime = 0.0;
            //LayerDepositStopwatch.Reset();

            //DataLogSW.WriteLine("END");

            //iActionIndex++;
        }

        private int EGunZeroPowerCounter = 0;
        private void EGunZeroPower()
        {
            ChangeProcessAction(ProcessAction.EGunZeroPower);

            //PLC.SetEGunPower(iEGunShutterNo, 0);
            //PLC.SetBoatPower(0);
            //if (LayerMethod == "S1BOAT")
            //{
            //    PLC.BoatS1Off();
            //}
            //else if (LayerMethod == "S2BOAT")
            //{
            //    PLC.BoatS2Off();
            //}
            //else if (LayerMethod == "S3BOAT")
            //{
            //    PLC.BoatS3Off();
            //}
            //else if (LayerMethod == "S4BOAT")
            //{
            //    PLC.BoatS4Off();
            //}
            //dEGunPower = dEGunPowerUpdate = 0;

            //iActionIndex++;

            if (EGunZeroPowerCounter == 0)
            {
                PLC.SetEGunPower(iEGunShutterNo, 0);
                PLC.SetBoatPower(0);
                EGunZeroPowerCounter++;
            }
            else if (EGunZeroPowerCounter == 1)
            {
                if ((iEGunShutterNo == PLC.EGun1Shutter && PLC.dEGun1EmiCurrent >= 5)
                    || (iEGunShutterNo == PLC.EGun2Shutter && PLC.dEGun2EmiCurrent >= 5))
                {
                    if (PowerEmiCounter < 5)
                    {
                        PLC.SetEGunPower(iEGunShutterNo, 0);
                        PowerEmiCounter++;
                    }
                    else
                    {
                        if (PLC.iPLCAlarm == 0) //20240123 added by chiao
                        {
                            Alarm(ProcessErrorCode.PLC, App.Current.TryFindResource("error_egun_power_zero").ToString());
                            PLC.SetPlcAlarm(1);
                            return;
                        }

                    }
                }
                else
                {
                    PowerEmiCounter = 0;
                    EGunZeroPowerCounter++;
                }
            }
            else if (EGunZeroPowerCounter == 2)
            {
                if (LayerMethod == "S1BOAT")
                {
                    PLC.BoatS1Off();
                }
                else if (LayerMethod == "S2BOAT")
                {
                    PLC.BoatS2Off();
                }
                else if (LayerMethod == "S3BOAT")
                {
                    PLC.BoatS3Off();
                }
                else if (LayerMethod == "S4BOAT")
                {
                    PLC.BoatS4Off();
                }
                dEGunPower = dEGunPowerUpdate = 0;
                EGunZeroPowerCounter = 0;

                iActionIndex++;
            }
        }

        private void IonSrcBeamOff()
        {
            ChangeProcessAction(ProcessAction.IonSrcBeamOff);

            if (iBeamOff == 1)
            {
                IonSrc.SetOutput(0);
                PLC.SetIonSrcFilLifeOff();
            }
            iActionIndex++;
        }

        private void O2ZeroFlow()
        {
            ChangeProcessAction(ProcessAction.O2ZeroFlow);

            if (iO2Method == 1 || iO2Method == 2)
            {
                PLC.SetChamberGasFlow(0);
                dO2Update = 0;
            }

            iActionIndex++;
        }
        private void ResetPID()
        {
            kp = 0;
            ki = 0;
            kd = 0;
            dP = 0;
            dI = 0;
            dD = 0;
            dPID = 0;
            dPrevRate = 0;
            dCurRate = 0;
            dPrevError = 0;
            dCurError = 0;
        }
        private void FinishLayer()
        {
            ChangeProcessAction(ProcessAction.FinishLayer);

            IsVacuumCheckSkipped = false;
            IsVacuumControlSkipped = false;
            IsXtalLifeSkipped = false;
            IsEGunSkipped = false;
            IsIonSrcSkipped = false;
            IsIonSrcDelaySkipped = false;
            IsLayerStarted = false;
            IsDepositRestarted = false;
            IsVacuumControlEnabled = false;
            dRemainThickness = 0;
            ResetPID();

            //iTotalDepositTime = (TotalDepositStopwatch.ElapsedMilliseconds / 1000.0);
            iTotalDepositTime = PLC.iPumpTime; //20240110 REVISED BY CHIAO

            if (IsLayerSkipped)
            {
                DataLogSW.WriteLine(App.Current.FindResource("log_manual_change_layer").ToString());
            }
            IsLayerSkipped = false;
            DepositWindow.ProcessSkipped = false;

            if (iBeamOff == 1)
            {
                IonSrc.SetOutput(0);
                PLC.SetIonSrcFilLifeOff();
            }

            if (iCurrentLayer < iTotalLayer)
            {
                iCurrentLayer++;
                iLastLayer++;
                ChangeProcessState(ProcessState.PreDeposit);
                iActionIndex = 0;
            }
            else
            {
                iActionIndex++;
            }
        }

        private void FinishAllLayer()
        {
            ChangeProcessAction(ProcessAction.FinishAllLayer);

            IsPumpTimeSkipped = false;

            //iTotalDepositTime = (TotalDepositStopwatch.ElapsedMilliseconds / 1000.0);
            TotalDepositStopwatch.Stop();
            //int time = (int)dTotalDepositTime;
            //int time = PLC.GetPumpTime();
            //int hour = time / 60;
            //int min = time % 60;
            //iTotalDepositTime = time;
            int time = PLC.iPumpTime; //20240115 REVISED BY CHIAO
            int hour = time / 60;
            int min = time - (hour * 60);
            iTotalDepositTime = time;


            if (IsProcessStopped)
            {
                DataLogSW.WriteLine("--------------------");
                DataLogSW.WriteLine(App.Current.FindResource("log_deposit_stopped").ToString());
                DataLogSW.WriteLine(App.Current.FindResource("log_deposit_stopped_time").ToString() + hour.ToString("00") + ":" + min.ToString("00"));
                DataLogSW.WriteLine(App.Current.FindResource("log_end_time").ToString() + DateTime.Now.ToString());
            }
            else
            {
                DataLogSW.WriteLine("--------------------");
                DataLogSW.WriteLine(App.Current.FindResource("log_deposit_finished").ToString());
                DataLogSW.WriteLine(App.Current.FindResource("log_deposit_total_time").ToString() + hour.ToString("00") + ":" + min.ToString("00"));
                DataLogSW.WriteLine(App.Current.FindResource("log_end_time").ToString() + DateTime.Now.ToString());
            }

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
            PLC.ProcOff();

            iActionIndex++;
        }

        private void CloseO2Valve()
        {
            ChangeProcessAction(ProcessAction.CloseO2Valve);

            PLC.ChamberGasOff(1);

            iActionIndex++;
        }
        private void CloseBias()
        {
            ChangeProcessAction(ProcessAction.CloseBias);
            PLC.SetBiasVoltage(0);
            PLC.BiasOff();
            iActionIndex++;
        }
        private void CloseIonSrc()
        {
            ChangeProcessAction(ProcessAction.CloseIonSrc);

            IonSrc.SetOutput(0);
            PLC.SetIonSrcFilLifeOff();
            Thread.Sleep(1000);
            IonSrc.StopIonSrc();
            IonSrc.CloseIonSrc();
            PLC.IonSrcGasOff();

            iActionIndex++;
        }

        private int EGunCounter = 0;
        private void CloseEGun()
        {
            ChangeProcessAction(ProcessAction.CloseEGun);

            //if (iEGunShutterNo == 2 || iEGunShutterNo == 0)
            //{
            //    if (EGunCounter == 0)
            //    {
            //        PLC.Gun2Off();
            //        EGunCounter++;
            //        return;
            //    }
            //    //Thread.Sleep(5000);
            //    else if (EGunCounter >= 10)
            //    {
            //        PLC.EGunPowerOff();
            //        EGunCounter = 0;
            //        iActionIndex++;
            //    }

            //    EGunCounter++;
            //    return;
            //}
            //else if (iEGunShutterNo == 1 && LayerMethod == "S1BOAT")
            //{
            //    PLC.BoatS1Off();
            //}
            //else if (iEGunShutterNo == 1 && LayerMethod == "S2BOAT")
            //{
            //    PLC.BoatS2Off();
            //}
            //else if (iEGunShutterNo == 1 && LayerMethod == "S3BOAT")
            //{
            //    PLC.BoatS3Off();
            //}
            //else if (iEGunShutterNo == 1 && LayerMethod == "S4BOAT")
            //{
            //    PLC.BoatS4Off();
            //}

            if (EGunCounter == 0)
            {
                PLC.Gun2Off();
                EGunStopwatch.Restart();
                EGunCounter++;
            }
            else if (EGunCounter == 1)
            {
                if (EGunStopwatch.ElapsedMilliseconds >= 5000)
                {
                    PLC.EGunPowerOff();
                    EGunStopwatch.Restart();
                    EGunCounter++;
                }
            }
            else if (EGunCounter == 2)
            {
                if (EGunStopwatch.ElapsedMilliseconds >= 5000)
                {
                    EGunCounter = 0;
                    iActionIndex++;
                }
            }
        }

        private void HandleXtalStateChange(object sender, XtalStateEventArgs e)
        {
            XtalCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(XtalCurrentState, PLCCurrentState, IonSrcCurrentState));
        }

        private void HandlePLCStateChange(object sender, PLCStateEventArgs e)
        {
            PLCCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(XtalCurrentState, PLCCurrentState, IonSrcCurrentState));
        }

        private void HandleIonSrcStateChange(object sender, IonSrcStateEventArgs e)
        {
            IonSrcCurrentState = e.State;
            OnDeviceStateChange(new DeviceStateEventArgs(XtalCurrentState, PLCCurrentState, IonSrcCurrentState));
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

        protected virtual void OnProcessActionChange(ProcessActionEventArgs e)
        {
            EventHandler<ProcessActionEventArgs> handler = ProcessActionChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }

        private void ChangeProcessState(ProcessState newState)
        {
            if (ProcessCurrentState != newState)
            {
                ProcessCurrentState = newState;
                if (newState == ProcessState.PreDeposit)
                {
                    ActionList.Add("=== Layer " + iLastLayer + " ===");
                }
                OnProcessStateChange(new ProcessStateEventArgs(newState));
            }
        }

        private void ChangeProcessAction(ProcessAction newAction)
        {
            if (ProcessCurrentAction != newAction)
            {
                ProcessCurrentAction = newAction;
                ActionList.Add(newAction.GetActionName());
                OnProcessActionChange(new ProcessActionEventArgs(newAction));
            }
        }

        public void SetErrorHandler(Action<Enum, string> handler)
        {
            ErrorHandler = handler;
        }

        internal void Alarm(Enum code, string message)
        {
            if (ErrorHandler != null)
            {
                ErrorHandler(code, message);
            }

            //if (CheckTimer != null)
            //{
            //    CheckTimer.Enabled = false;
            //}
            TimerManager.RemoveTimer(CheckTimerID);
        }

        internal void IncreasePower()
        {
            if (!IsRateControlEnabled || dRate == 0)
            {
                dEGunPower += (dPowerIncrement / 100.0);
                dEGunPowerUpdate = dEGunPower;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
        }

        internal void DecreasePower()
        {
            if (!IsRateControlEnabled || dRate == 0)
            {
                dEGunPower -= (dPowerIncrement / 100.0);
                dEGunPowerUpdate = dEGunPower;
                PLC.SetEGunPower(iEGunShutterNo, dEGunPower);
            }
        }

        internal void IncreaseO2()
        {
            dO2Update = PLC.dGasFlow + dO2Increment;
            PLC.SetChamberGasFlow(dO2Update);
        }

        internal void DecreaseO2()
        {
            dO2Update = PLC.dGasFlow - dO2Increment;
            PLC.SetChamberGasFlow(dO2Update);
        }

        private void ResetLayerCounter()
        {
            CheckCrucibleCounter = 0;
            EGunCounter = 0;
            iIonSrcAdjustCounter = 0;
            iGasAdjustCounter = 0; //20240408 added by chiao
            //iKRIControlCounter
            iLogCounter = 0;
            iRateDevCounter = 0;
            iVacuumControlCounter = 0;
            iVacuumDevCounter = 0;
            PowerEmiCounter = 0;
            PowerErrorCounter = 0;
            RateErrorCounter = 0;
            ShutterCounter = 0;
            iXtalZeroCounter = 0;
            EGunZeroPowerCounter = 0;
            iEGunPowerOnStep = 0; //20241227 added by chiao
        }

        private void ResetLayerStopwatch()
        {
            ActionStopwatch.Reset();
            EGunStopwatch.Reset();
            IonSrcStopwatch.Reset();
        }
    }
}

