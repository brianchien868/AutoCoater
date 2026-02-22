using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PLCLib
{
    public abstract class PLCContext : IPLC
    {
        public event EventHandler<PLCStateEventArgs> StateChange;

        protected Action<Enum, string> ErrorHandler;

        protected System.Diagnostics.Stopwatch PLCStopwatch;
        protected long PLCTimerID;
        
        protected PLCState CurrentState;
        protected PLCErrorCode ErrorCode;
        protected string ErrorMessage;

        //public int iEGun1State { get; protected set; }
        //public int iEGun2State { get; protected set; }
        //public int iShutter1State { get; protected set; }
        //public int iShutter2State { get; protected set; }
        //public int iShutter3State { get; protected set; }
        //public int iShutter4State { get; protected set; }
        //public int iMasker1State { get; protected set; }
        //public int iMasker2State { get; protected set; }
        //public int iChamberValveState { get; protected set; }
        //public int iIonSrcValveState { get; protected set; }

        public bool CrystalOK { get; protected set; }
        public int iCrystalNo { get; protected set; }
        public int iPLCAlarm { get; protected set; }
        public int iCrucible1Position { get; protected set; }
        public int iCrucible2Position { get; protected set; }
        public int iPumpTime { get; protected set; }
        public double dChamberVacuum { get; protected set; }
        public double dHeaterTemp { get; protected set; }
        public double dPolycoldTemp { get; protected set; }
        public double dRotateSpeed { get; protected set; }
        public double dGasFlow { get; protected set; }
        public double dO2Flow { get; protected set; }
        public double dArFlow { get; protected set; }
        public double dEGun1EmiCurrent { get; protected set; }
        public double dEGun2EmiCurrent { get; protected set; }
        public double dBiasVoltage { get; protected set; }
        public double dBiasCurrent { get; protected set; }
        public double dBiasPower { get; protected set; }

        public abstract bool IsPLCOpen { get; }
        
        public abstract void OpenPLC();
        
        public abstract void ClosePLC();
        
        public abstract void PLCPump(bool skip);
        
        public abstract void PLCVent();
        
        public abstract void StartPLC();
        
        public abstract void StopPLC();

        public abstract void SetupPLC(double[] parameters);

        public abstract int GetCruciblePosition(int gun);
        public abstract int GetCrucible1Position();
        public abstract int GetCrucible2Position();
        public abstract int GetPumpTime();
        public abstract double GetChamberVacuum();
        public abstract double GetPolycoldTemp();
        public abstract double GetRotateSpeed();
        public abstract double GetHeaterTemp();
        public abstract double GetChamberGasFlow();
        public abstract double GetO2Flow();
        public abstract double GetArFlow();
        public abstract double GetEGunEmiCurrent(int gun);
        public abstract double GetGun1EmiCurrent();
        public abstract double GetGun2EmiCurrent();
        public abstract double GetBiasVoltage();
        public abstract double GetBiasCurrent();
        public abstract double GetBiasPower();

        public abstract void SetCruciblePosition(int gun, int position);
        public abstract void SetCrucible1Position(int position);
        public abstract void SetCrucible2Position(int position);
        public abstract void SetChamberGasFlow(double flow);
        public abstract void SetEGunSweep(int gun, int sweep);
        public abstract void SetGun1Sweep(int sweep);
        public abstract void SetGun2Sweep(int sweep);
        public abstract void SetEGunPower(int gun, double power);
        public abstract void SetGun1Power(double power);
        public abstract void SetGun2Power(double power);
        public abstract void SetBoatPower(double power);
        public abstract void SetBiasVoltage(double voltage);
        //public abstract void SetBiasCurrent(double current);
        //public abstract void SetBiasPower(double power);
        public abstract void SetPlcAlarm(int code);

        public abstract void SetConnChecktime(int sec);

        public abstract void EGunPowerOn();
        public abstract void EGunPowerOff();
        public abstract void EGunACCOn(int gun);
        public abstract void EGunFILOn(int gun);
        public abstract void EGunOff(int gun);
        public abstract void Gun1ACCOn();
        public abstract void Gun1FILOn();
        public abstract void Gun1Off();
        public abstract void Gun2ACCOn();
        public abstract void Gun2FILOn();
        public abstract void Gun2Off();
        public abstract void BoatS1On();
        public abstract void BoatS1Off();
        public abstract void BoatS2On();
        public abstract void BoatS2Off();
        public abstract void BoatS3On();
        public abstract void BoatS3Off();
        public abstract void BoatS4On();
        public abstract void BoatS4Off();
        public abstract void ShutterOpen(int shutter);
        public abstract void ShutterClose(int shutter);
        public abstract void Shutter1On();
        public abstract void Shutter1Off();
        public abstract void Shutter2On();
        public abstract void Shutter2Off();
        public abstract void Shutter3On();
        public abstract void Shutter3Off();
        public abstract void Shutter4On();
        public abstract void Shutter4Off();
        public abstract void Masker1On();
        public abstract void Masker1Off();
        public abstract void Masker2On();
        public abstract void Masker2Off();
        public abstract void ChamberGasOn(int channel);
        public abstract void ChamberGasOff(int channel);
        public abstract void IonSrcGasOn();
        public abstract void IonSrcGasOff();
        public abstract void BiasOn();
        public abstract void BiasOff();
        public abstract void ProcOn();
        public abstract void ProcOff();
        public abstract void ConnSignalOn();
        public abstract void ConnSignalOff();

        /// <summary>
        /// Sets the command to be executed.
        /// </summary>
        /// <param name="command">The command name.</param>
        /// <param name="memory">The memory address associated with the command.</param>
        /// <param name="value">The value to be written (for write command).</param>
        /// <param name="priority">The priority for executing the command.</param>
        /// <returns>The positive ID number for this command, <b>-1</b> if an error has occurred.</returns>
        public abstract long SetCommand(string command, string memory, string value, int priority);

        /// <summary>
        /// Gets the Response message associated with id.
        /// </summary>
        /// <param name="id">The command id returned by SetCommand().</param>
        /// <returns>The response message, <b>null</b> if an error has occurred.</returns>
        public abstract string GetResponse(long id);

        /// <summary>
        /// Gets the status message.
        /// </summary>
        /// <returns>The status message, or an empty string if no information is available.</returns>
        public abstract string GetAllStatus();

        /// <summary>
        /// Gets the error code.
        /// </summary>
        /// <returns>The error code.</returns>
        public abstract PLCErrorCode GetErrorCode();

        /// <summary>
        /// Gets the error message.
        /// </summary>
        /// <returns>The error message.</returns>
        public abstract string GetErrorMessage();

        public virtual void SetErrorHandler(Action<Enum, string> handler)
        {
            ErrorHandler = handler;
        }

        //public abstract string GetEGunData(int index);

        public abstract void Open();

        public abstract void Close();

        public abstract void Pump();

        public abstract void Vent();

        //protected internal abstract void StartEGun(int gun);

        //protected internal abstract void StopEGun(int gun);

        public abstract void UpdatePLCParameters(double[] parameters);

        protected internal virtual void ChangeState(PLCState newState)
        {
            CurrentState = newState;
            OnStateChange(new PLCStateEventArgs(newState));
        }

        protected virtual void OnStateChange(PLCStateEventArgs e)
        {
            EventHandler<PLCStateEventArgs> handler = StateChange;

            if (handler != null)
            {
                handler(this, e);
            }
        }
    }
}
